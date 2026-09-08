using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics;

namespace Genomics.IO.Fastq;

/// <summary>
/// Strict streaming FASTQ reader. Enumerates records asynchronously, one at a
/// time, from a plain or gzip-compressed stream. The strict profile accepts
/// exactly four lines per record (header, sequence, '+', quality) with no
/// wrapping or blank lines, and rejects anything else with a
/// <see cref="GenomicsFormatException"/> carrying the offending line number.
/// </summary>
public static class FastqReader
{
    /// <summary>
    /// Reads FASTQ records from the given stream as an asynchronous sequence.
    /// Gzip-compressed streams (gzip magic bytes at the start) are decompressed
    /// transparently.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When the input does not match the strict four-line FASTQ profile.</exception>
    public static IAsyncEnumerable<FastqRecord> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        return ReadCore(stream, cancellationToken);
    }

    /// <summary>
    /// Reads FASTQ records from the file at the given path as an asynchronous
    /// sequence. The file is opened with sequential-read hints and disposed
    /// when enumeration completes or the returned enumerable is abandoned.
    /// </summary>
    /// <param name="path">The path of the FASTQ file, plain or gzip-compressed.</param>
    /// <param name="cancellationToken">A token to observe while opening and reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When the file does not match the strict four-line FASTQ profile.</exception>
    public static IAsyncEnumerable<FastqRecord> OpenAsync(string path, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        return OpenCore(path, cancellationToken);
    }

    private static async IAsyncEnumerable<FastqRecord> OpenCore(string path, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan);
        await foreach (var record in ReadAsync(stream, cancellationToken).ConfigureAwait(false))
        {
            yield return record;
        }
    }

    private static async IAsyncEnumerable<FastqRecord> ReadCore(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var textReader = new StreamReader(
            Compression.MaybeDecompress(stream),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1 << 16,
            leaveOpen: true);

        long lineNumber = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string? line;
            (line, lineNumber) = await ReadLineAsync(textReader, lineNumber, cancellationToken).ConfigureAwait(false);
            var header = line;
            if (header is null)
            {
                yield break;
            }

            if (header.Length == 0 || string.IsNullOrWhiteSpace(header))
            {
                throw new GenomicsFormatException($"FASTQ file contains a blank line where a record header was expected (line {lineNumber}).");
            }

            if (header[0] != '@')
            {
                throw new GenomicsFormatException($"FASTQ record must start with '@' (line {lineNumber}).");
            }

            var (id, description) = ParseHeader(header, lineNumber);

            (line, lineNumber) = await ReadLineAsync(textReader, lineNumber, cancellationToken).ConfigureAwait(false);
            var sequence = line;
            if (sequence is null || sequence.Length == 0)
            {
                throw new GenomicsFormatException($"FASTQ record '{id}' is incomplete: missing sequence line or unexpected end of file (line {lineNumber}).");
            }

            (line, lineNumber) = await ReadLineAsync(textReader, lineNumber, cancellationToken).ConfigureAwait(false);
            var plusLine = line;
            if (plusLine is null)
            {
                throw new GenomicsFormatException($"FASTQ record '{id}' is incomplete: missing '+' separator line or unexpected end of file (line {lineNumber}).");
            }

            ValidatePlusLine(plusLine, header, lineNumber);

            (line, lineNumber) = await ReadLineAsync(textReader, lineNumber, cancellationToken).ConfigureAwait(false);
            var quality = line;
            if (quality is null || quality.Length == 0)
            {
                throw new GenomicsFormatException($"FASTQ record '{id}' is incomplete: missing quality line or unexpected end of file (line {lineNumber}).");
            }

            if (sequence.Length != quality.Length)
            {
                throw new GenomicsFormatException($"FASTQ record '{id}' has {quality.Length} quality characters for a sequence of {sequence.Length} bases (line {lineNumber}).");
            }

            yield return new FastqRecord(id, description, sequence, quality);
        }
    }

    private static async Task<(string? Line, long LineNumber)> ReadLineAsync(StreamReader textReader, long lineNumber, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var line = await textReader.ReadLineAsync().ConfigureAwait(false);
        if (line is null)
        {
            return (null, lineNumber);
        }

        lineNumber++;

        foreach (var c in line)
        {
            if (c < ' ' && c != '\t')
            {
                throw new GenomicsFormatException($"FASTQ file contains an invalid control character on line {lineNumber}.");
            }
        }

        return (line, lineNumber);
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
            throw new GenomicsFormatException($"FASTQ header on line {lineNumber} has an empty id.");
        }

        return (id, description);
    }

    private static void ValidatePlusLine(string line, string header, long lineNumber)
    {
        if (line[0] != '+')
        {
            throw new GenomicsFormatException($"FASTQ record must have a '+' separator line (line {lineNumber}).");
        }

        var expected = header.Substring(1).Trim(' ', '\t');
        var rest = line.Substring(1).Trim(' ', '\t');
        if (rest.Length > 0 && rest != expected)
        {
            throw new GenomicsFormatException($"FASTQ record '{expected}' has a '+' separator with a mismatched id '{rest}' (line {lineNumber}).");
        }
    }
}