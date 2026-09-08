using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Genomics;

namespace Genomics.IO.Fasta;

/// <summary>
/// Streaming FASTA reader. Enumerates records asynchronously, one at a time,
/// from a plain or gzip-compressed stream. Sequence text is accumulated
/// incrementally so chromosome-scale records do not cause O(n²) concatenation.
/// </summary>
public static class FastaReader
{
    /// <summary>
    /// Reads FASTA records from the given stream as an asynchronous sequence.
    /// Gzip-compressed streams (gzip magic bytes at the start) are decompressed
    /// transparently.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When the input is malformed: no header at the start, an empty header id, or control characters.</exception>
    public static IAsyncEnumerable<FastaRecord> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        return ReadCore(stream, cancellationToken);
    }

    private static async IAsyncEnumerable<FastaRecord> ReadCore(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var textReader = new StreamReader(
            Compression.MaybeDecompress(stream),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1 << 16,
            leaveOpen: true);

        string? pendingId = null;
        var pendingDescription = string.Empty;
        StringBuilder? sequence = null;
        long lineNumber = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = await textReader.ReadLineAsync().ConfigureAwait(false);
            if (line is null)
            {
                break;
            }

            lineNumber++;

            foreach (var c in line)
            {
                if (c < ' ' && c != '\t')
                {
                    throw new GenomicsFormatException($"FASTA file contains an invalid control character on line {lineNumber}.");
                }
            }

            if (line.Length == 0 || string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (line[0] == '>')
            {
                if (pendingId is not null)
                {
                    yield return new FastaRecord(new FastaHeader(pendingId, pendingDescription), sequence!.ToString());
                }

                (pendingId, pendingDescription) = ParseHeader(line, lineNumber);
                sequence = new StringBuilder();
            }
            else
            {
                if (pendingId is null)
                {
                    throw new GenomicsFormatException($"FASTA file must begin with a header line starting with '>' (line {lineNumber}).");
                }

                sequence!.Append(StripWhitespace(line));
            }
        }

        if (pendingId is not null)
        {
            yield return new FastaRecord(new FastaHeader(pendingId, pendingDescription), sequence!.ToString());
        }
    }

    private static (string Id, string Description) ParseHeader(string line, long lineNumber)
    {
        var rest = line.Substring(1).TrimStart(' ', '\t');
        var separator = rest.IndexOfAny(new[] { ' ', '\t' });
        string id;
        string description;
        if (separator < 0)
        {
            id = rest;
            description = string.Empty;
        }
        else
        {
            id = rest.Substring(0, separator);
            description = rest.Substring(separator + 1).Trim(' ', '\t');
        }

        if (id.Length == 0)
        {
            throw new GenomicsFormatException($"FASTA header on line {lineNumber} has an empty id.");
        }

        return (id, description);
    }

    private static string StripWhitespace(string line)
    {
        if (line.IndexOf(' ') < 0 && line.IndexOf('\t') < 0)
        {
            return line;
        }

        var buffer = new char[line.Length];
        var count = 0;
        foreach (var c in line)
        {
            if (c != ' ' && c != '\t')
            {
                buffer[count++] = c;
            }
        }

        return new string(buffer, 0, count);
    }
}