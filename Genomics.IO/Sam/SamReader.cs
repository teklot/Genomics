using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO;
using Genomics.Sequencing;

namespace Genomics.IO.Sam;

/// <summary>
/// Streaming SAM reader. Parses the header block (<c>@HD</c>, <c>@SQ</c>, …)
/// and enumerates alignment records asynchronously, one at a time, from a
/// plain or gzip-compressed stream, mirroring the shape of the FASTA, FASTQ,
/// and VCF readers. The header is optional: record parsing never depends on it.
/// <para>
/// Validation is strict on structure (column counts, integers, flag bits,
/// CIGAR and tag shape) and permissive on content (unknown reference names,
/// unknown header lines, and optional fields are preserved faithfully rather
/// than rejected).
/// </para>
/// </summary>
public static class SamReader
{
    private const int FixedColumnCount = 11;

    /// <summary>
    /// Parses the header block from the given stream.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>The parsed header, empty when the input has none.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When a header line is malformed.</exception>
    public static Task<SamHeader> ReadHeaderAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        return ReadHeaderCore(stream, cancellationToken);
    }

    /// <summary>
    /// Parses the header block from the file at the given path.
    /// </summary>
    /// <param name="path">The path of the SAM file, plain or gzip-compressed.</param>
    /// <param name="cancellationToken">A token to observe while opening and reading.</param>
    /// <returns>The parsed header, empty when the file has none.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When a header line is malformed.</exception>
    public static async Task<SamHeader> OpenHeaderAsync(string path, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        using var stream = OpenFile(path);
        return await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads SAM records from the given stream as an asynchronous sequence.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When a record does not match the SAM profile.</exception>
    public static IAsyncEnumerable<SamRecord> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        return ReadCore(stream, cancellationToken);
    }

    /// <summary>
    /// Reads SAM records from the file at the given path as an asynchronous
    /// sequence. The file is opened with sequential-read hints and disposed
    /// when enumeration completes or the returned enumerable is abandoned.
    /// </summary>
    /// <param name="path">The path of the SAM file, plain or gzip-compressed.</param>
    /// <param name="cancellationToken">A token to observe while opening and reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When a record does not match the SAM profile.</exception>
    public static IAsyncEnumerable<SamRecord> OpenAsync(string path, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        return OpenCore(path, cancellationToken);
    }

    private static async Task<SamHeader> ReadHeaderCore(Stream stream, CancellationToken cancellationToken)
    {
        using var textReader = CreateTextReader(stream);
        var lineReader = new SamLineReader(textReader);
        var (header, _) = await SamHeaderParser.ParseAsync(lineReader, cancellationToken).ConfigureAwait(false);
        return header;
    }

    private static async IAsyncEnumerable<SamRecord> OpenCore(string path, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var stream = OpenFile(path);
        await foreach (var record in ReadAsync(stream, cancellationToken).ConfigureAwait(false))
        {
            yield return record;
        }
    }

    private static FileStream OpenFile(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan);

    private static StreamReader CreateTextReader(Stream stream) =>
        new(
            Compression.MaybeDecompress(stream),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1 << 16,
            leaveOpen: true);

    private static async IAsyncEnumerable<SamRecord> ReadCore(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var textReader = CreateTextReader(stream);
        var lineReader = new SamLineReader(textReader);
        var (_, firstRecordLine) = await SamHeaderParser.ParseAsync(lineReader, cancellationToken).ConfigureAwait(false);

        var line = firstRecordLine;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (line is null)
            {
                yield break;
            }

            if (line.Length == 0)
            {
                throw new GenomicsFormatException($"SAM file contains a blank line where a record was expected (line {lineReader.LineNumber}).");
            }

            if (line[0] == '@')
            {
                throw new GenomicsFormatException($"Unexpected header line {lineReader.LineNumber} after the first SAM record.");
            }

            yield return ParseRecord(line, lineReader.LineNumber);

            line = await lineReader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static SamRecord ParseRecord(string line, long lineNumber)
    {
        var columns = line.Split('\t');
        if (columns.Length < FixedColumnCount)
        {
            throw new GenomicsFormatException($"SAM record on line {lineNumber} has {columns.Length} columns; expected at least {FixedColumnCount}.");
        }

        var qName = columns[0];

        SamFlag flag;
        if (!ushort.TryParse(columns[1], NumberStyles.None, CultureInfo.InvariantCulture, out var flagValue))
        {
            throw new GenomicsFormatException($"SAM record on line {lineNumber} has an invalid FLAG '{columns[1]}'.");
        }

        flag = (SamFlag)flagValue;

        var rName = columns[2];

        if (!int.TryParse(columns[3], NumberStyles.None, CultureInfo.InvariantCulture, out var pos) || pos < 0)
        {
            throw new GenomicsFormatException($"SAM record on line {lineNumber} has an invalid POS '{columns[3]}'.");
        }

        if (!int.TryParse(columns[4], NumberStyles.None, CultureInfo.InvariantCulture, out var mapQ) || mapQ < 0 || mapQ > 255)
        {
            throw new GenomicsFormatException($"SAM record on line {lineNumber} has an invalid MAPQ '{columns[4]}'.");
        }

        Cigar? cigar = null;
        if (columns[5] != "*")
        {
            try
            {
                cigar = Cigar.Parse(columns[5]);
            }
            catch (GenomicsValidationException e)
            {
                throw new GenomicsFormatException($"SAM record on line {lineNumber} has an invalid CIGAR: {e.Message}");
            }
        }

        var rNext = columns[6];

        if (!int.TryParse(columns[7], NumberStyles.None, CultureInfo.InvariantCulture, out var pNext) || pNext < 0)
        {
            throw new GenomicsFormatException($"SAM record on line {lineNumber} has an invalid PNEXT '{columns[7]}'.");
        }

        if (!int.TryParse(columns[8], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var tLen))
        {
            throw new GenomicsFormatException($"SAM record on line {lineNumber} has an invalid TLEN '{columns[8]}'.");
        }

        var sequence = columns[9] == "*" ? null : columns[9];

        QualityScores? quality = null;
        if (columns[10] != "*")
        {
            try
            {
                quality = new QualityScores(columns[10]);
            }
            catch (GenomicsValidationException e)
            {
                throw new GenomicsFormatException($"SAM record on line {lineNumber} has an invalid QUAL: {e.Message}");
            }
        }

        var tags = new List<SamTag>(columns.Length - FixedColumnCount);
        for (var i = FixedColumnCount; i < columns.Length; i++)
        {
            try
            {
                tags.Add(SamTag.Parse(columns[i]));
            }
            catch (GenomicsValidationException e)
            {
                throw new GenomicsFormatException($"SAM record on line {lineNumber} has an invalid optional field: {e.Message}");
            }
        }

        try
        {
            return new SamRecord(qName, flag, rName, pos, mapQ, cigar, rNext, pNext, tLen, sequence, quality, tags);
        }
        catch (GenomicsValidationException e)
        {
            throw new GenomicsFormatException($"SAM record on line {lineNumber} is invalid: {e.Message}");
        }
    }
}