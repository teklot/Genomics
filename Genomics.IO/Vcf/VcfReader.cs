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

namespace Genomics.IO.Vcf;

/// <summary>
/// Streaming VCF reader. Parses the header block (<c>##fileformat</c>,
/// meta-information and the <c>#CHROM</c> column line) and enumerates variant
/// records asynchronously, one at a time, from a plain or gzip-compressed
/// stream, mirroring the shape of the FASTA and FASTQ readers.
/// <para>
/// Validation is strict on structure (header requirements, column counts,
/// mandatory fields, well-formed alleles and indices) and permissive on
/// content (custom meta keys and undeclared INFO/FORMAT fields are preserved
/// faithfully rather than rejected).
/// </para>
/// </summary>
public static class VcfReader
{
    /// <summary>
    /// Parses the header block from the given stream.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>The parsed header.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When the header block is missing or malformed.</exception>
    public static Task<VcfHeader> ReadHeaderAsync(Stream stream, CancellationToken cancellationToken = default)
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
    /// <param name="path">The path of the VCF file, plain or gzip-compressed.</param>
    /// <param name="cancellationToken">A token to observe while opening and reading.</param>
    /// <returns>The parsed header.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When the header block is missing or malformed.</exception>
    public static async Task<VcfHeader> OpenHeaderAsync(string path, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        using var stream = OpenFile(path);
        return await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads VCF records from the given stream as an asynchronous sequence.
    /// The header block is parsed first and used to type INFO and FORMAT
    /// fields; gzip-compressed streams are decompressed transparently.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When the input does not match the VCF profile.</exception>
    public static IAsyncEnumerable<VcfRecord> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        return ReadCore(stream, cancellationToken);
    }

    /// <summary>
    /// Reads VCF records from the file at the given path as an asynchronous
    /// sequence. The file is opened with sequential-read hints and disposed
    /// when enumeration completes or the returned enumerable is abandoned.
    /// </summary>
    /// <param name="path">The path of the VCF file, plain or gzip-compressed.</param>
    /// <param name="cancellationToken">A token to observe while opening and reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When the file does not match the VCF profile.</exception>
    public static IAsyncEnumerable<VcfRecord> OpenAsync(string path, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        return OpenCore(path, cancellationToken);
    }

    private static async Task<VcfHeader> ReadHeaderCore(Stream stream, CancellationToken cancellationToken)
    {
        using var textReader = CreateTextReader(stream);
        var lineReader = new VcfLineReader(textReader);
        return await VcfHeaderParser.ParseAsync(lineReader, cancellationToken).ConfigureAwait(false);
    }

    private static async IAsyncEnumerable<VcfRecord> OpenCore(string path, [EnumeratorCancellation] CancellationToken cancellationToken)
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

    private static async IAsyncEnumerable<VcfRecord> ReadCore(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var textReader = CreateTextReader(stream);
        var lineReader = new VcfLineReader(textReader);
        var header = await VcfHeaderParser.ParseAsync(lineReader, cancellationToken).ConfigureAwait(false);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = await lineReader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
            {
                yield break;
            }

            if (line.Length == 0)
            {
                throw new GenomicsFormatException($"VCF file contains a blank line where a record was expected (line {lineReader.LineNumber}).");
            }

            if (line[0] == '#')
            {
                throw new GenomicsFormatException($"Unexpected header line {lineReader.LineNumber} after the #CHROM column line.");
            }

            yield return ParseRecord(line, lineReader.LineNumber, header);
        }
    }

    private static VcfRecord ParseRecord(string line, long lineNumber, VcfHeader header)
    {
        var columns = line.Split('\t');

        var fix = 8;
        if (header.SampleNames.Count == 0)
        {
            if (columns.Length != fix)
            {
                throw new GenomicsFormatException($"VCF record on line {lineNumber} has {columns.Length} columns; expected {fix} when the header declares no samples.");
            }
        }
        else if (columns.Length != fix + 1 + header.SampleNames.Count)
        {
            throw new GenomicsFormatException($"VCF record on line {lineNumber} has {columns.Length} columns; expected {fix + 1 + header.SampleNames.Count} for {header.SampleNames.Count} samples with a FORMAT column.");
        }

        var chromosome = columns[0];
        if (chromosome.Length == 0 || chromosome.IndexOf(' ') >= 0 || chromosome.IndexOf('\t') >= 0)
        {
            throw new GenomicsFormatException($"VCF record on line {lineNumber} has an invalid CHROM '{chromosome}'.");
        }

        GenomePosition position;
        if (!int.TryParse(columns[1], NumberStyles.None, CultureInfo.InvariantCulture, out var oneBased) || oneBased < 1)
        {
            throw new GenomicsFormatException($"VCF record on line {lineNumber} has an invalid POS '{columns[1]}'; expected a positive integer.");
        }

        try
        {
            position = GenomePosition.FromOneBased(oneBased);
        }
        catch (GenomicsValidationException e)
        {
            throw new GenomicsFormatException($"VCF record on line {lineNumber} has an invalid POS: {e.Message}", e);
        }

        var ids = ParseIds(columns[2], lineNumber);
        var reference = ParseReference(columns[3], lineNumber);
        var alternates = ParseAlternates(columns[4], lineNumber);
        var quality = ParseQuality(columns[5], lineNumber);
        var filters = ParseFilters(columns[6], lineNumber);
        var info = ParseInfo(columns[7], lineNumber, header);

        IReadOnlyList<string> formatKeys = Array.Empty<string>();
        var genotypes = (IReadOnlyList<VcfGenotypeData>)Array.Empty<VcfGenotypeData>();

        if (columns.Length > fix)
        {
            formatKeys = ParseFormatKeys(columns[fix], lineNumber);
            var alleleCount = 1 + alternates.Count;
            var sampleValues = new VcfGenotypeData[header.SampleNames.Count];
            for (var i = 0; i < header.SampleNames.Count; i++)
            {
                sampleValues[i] = ParseGenotypeData(header.SampleNames[i], columns[fix + 1 + i], formatKeys, alleleCount, lineNumber, header);
            }

            genotypes = sampleValues;
        }

        VcfRecord record;
        try
        {
            record = new VcfRecord(chromosome, position, ids, reference, alternates, quality, filters, info, formatKeys, genotypes);
        }
        catch (ArgumentNullException e)
        {
            throw new GenomicsFormatException($"VCF record on line {lineNumber} is invalid: {e.Message}", e);
        }

        return record;
    }

    private static IReadOnlyList<string> ParseIds(string column, long lineNumber)
    {
        if (column == ".")
        {
            return Array.Empty<string>();
        }

        var ids = column.Split(';');
        foreach (var id in ids)
        {
            if (id.Length == 0)
            {
                throw new GenomicsFormatException($"VCF record on line {lineNumber} has an empty id in '{column}'.");
            }
        }

        return ids;
    }

    private static VcfAllele ParseReference(string column, long lineNumber)
    {
        if (column.Length == 0 || !IsBaseSequence(column))
        {
            throw new GenomicsFormatException($"VCF record on line {lineNumber} has an invalid REF '{column}'; expected non-empty ACGTN bases.");
        }

        return new VcfAllele(column, isReference: true);
    }

    private static IReadOnlyList<VcfAllele> ParseAlternates(string column, long lineNumber)
    {
        if (column == ".")
        {
            return Array.Empty<VcfAllele>();
        }

        var tokens = column.Split(',');
        var alleles = new VcfAllele[tokens.Length];
        for (var i = 0; i < tokens.Length; i++)
        {
            if (tokens[i].Length == 0)
            {
                throw new GenomicsFormatException($"VCF record on line {lineNumber} has an empty ALT allele in '{column}'.");
            }

            alleles[i] = new VcfAllele(tokens[i], isReference: false);
        }

        return alleles;
    }

    private static double? ParseQuality(string column, long lineNumber)
    {
        if (column == ".")
        {
            return null;
        }

        if (!double.TryParse(column, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new GenomicsFormatException($"VCF record on line {lineNumber} has an invalid QUAL '{column}'; expected a floating-point number or '.'.");
        }

        return value;
    }

    private static IReadOnlyList<string> ParseFilters(string column, long lineNumber)
    {
        if (column == ".")
        {
            return Array.Empty<string>();
        }

        var filters = column.Split(';');
        foreach (var filter in filters)
        {
            if (filter.Length == 0)
            {
                throw new GenomicsFormatException($"VCF record on line {lineNumber} has an empty filter in '{column}'.");
            }
        }

        return filters;
    }

    private static VcfInfo ParseInfo(string column, long lineNumber, VcfHeader header)
    {
        if (column == ".")
        {
            return VcfInfo.Empty;
        }

        var entries = new List<VcfInfoEntry>();
        var tokens = column.Split(';');
        foreach (var token in tokens)
        {
            if (token.Length == 0)
            {
                throw new GenomicsFormatException($"VCF record on line {lineNumber} has an empty INFO entry in '{column}'.");
            }

            var equals = token.IndexOf('=');
            if (equals < 0)
            {
                var flagKey = token;
                if (string.IsNullOrWhiteSpace(flagKey))
                {
                    throw new GenomicsFormatException($"VCF record on line {lineNumber} has an empty INFO key in '{column}'.");
                }

                entries.Add(new VcfInfoEntry(flagKey, isFlag: true, isMissing: false, null));
                continue;
            }

            var key = token.Substring(0, equals);
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new GenomicsFormatException($"VCF record on line {lineNumber} has an empty INFO key in '{column}'.");
            }

            var valueText = token.Substring(equals + 1);
            if (valueText == ".")
            {
                entries.Add(new VcfInfoEntry(key, isFlag: false, isMissing: true, null));
                continue;
            }

            var declared = header.FindInfo(key);
            var values = ParseFieldValues(valueText, declared?.Type, lineNumber, $"INFO '{key}'");
            entries.Add(new VcfInfoEntry(key, isFlag: false, isMissing: false, values));
        }

        return new VcfInfo(entries);
    }

    private static IReadOnlyList<string> ParseFormatKeys(string column, long lineNumber)
    {
        var keys = column.Split(':');
        foreach (var key in keys)
        {
            if (key.Length == 0)
            {
                throw new GenomicsFormatException($"VCF record on line {lineNumber} has an empty FORMAT key in '{column}'.");
            }
        }

        return keys;
    }

    private static VcfGenotypeData ParseGenotypeData(
        string sampleName,
        string column,
        IReadOnlyList<string> formatKeys,
        int alleleCount,
        long lineNumber,
        VcfHeader header)
    {
        var tokens = column.Split(':');
        if (tokens.Length != formatKeys.Count)
        {
            throw new GenomicsFormatException($"VCF sample '{sampleName}' on line {lineNumber} has {tokens.Length} values for {formatKeys.Count} FORMAT keys.");
        }

        var fieldValues = new VcfFieldValue[formatKeys.Count];
        for (var i = 0; i < formatKeys.Count; i++)
        {
            var token = tokens[i];
            if (token.Length == 0)
            {
                throw new GenomicsFormatException($"VCF sample '{sampleName}' on line {lineNumber} has an empty value for FORMAT field '{formatKeys[i]}'.");
            }

            if (token == ".")
            {
                fieldValues[i] = new VcfFieldValue(isMissing: true, Array.Empty<VcfValue>());
                continue;
            }

            if (formatKeys[i] == "GT")
            {
                ValidateGenotype(token, alleleCount, sampleName, lineNumber);
                fieldValues[i] = new VcfFieldValue(isMissing: false, new[] { VcfValue.String(token) });
                continue;
            }

            var declared = FindFormatMeta(formatKeys[i], header, lineNumber);
            fieldValues[i] = new VcfFieldValue(isMissing: false, ParseFieldValues(token, declared?.Type, lineNumber, $"FORMAT '{formatKeys[i]}'"));
        }

        return new VcfGenotypeData(sampleName, formatKeys, fieldValues);
    }

    private static VcfFormatMeta? FindFormatMeta(string key, VcfHeader header, long lineNumber) => header.FindFormat(key);

    private static void ValidateGenotype(string token, int alleleCount, string? sampleName, long lineNumber)
    {
        Genotype genotype;
        try
        {
            genotype = Genotype.Parse(token);
        }
        catch (GenomicsValidationException e)
        {
            throw new GenomicsFormatException($"VCF sample '{sampleName}' on line {lineNumber} has an invalid GT '{token}': {e.Message}", e);
        }

        foreach (var index in genotype.AlleleIndices)
        {
            if (index >= alleleCount)
            {
                throw new GenomicsFormatException($"VCF sample '{sampleName}' on line {lineNumber} calls allele {index} but the record defines only {alleleCount} alleles.");
            }
        }
    }

    private static IReadOnlyList<VcfValue> ParseFieldValues(string valueText, VcfValueType? declaredType, long lineNumber, string fieldName)
    {
        var tokens = valueText.Split(',');
        var values = new VcfValue[tokens.Length];
        for (var i = 0; i < tokens.Length; i++)
        {
            var token = tokens[i];
            if (token == ".")
            {
                values[i] = VcfValue.String(".");
                continue;
            }

            if (declaredType is null)
            {
                values[i] = VcfValue.String(token);
                continue;
            }

            switch (declaredType.Value)
            {
                case VcfValueType.Integer:
                    if (!long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
                    {
                        throw new GenomicsFormatException($"VCF {fieldName} on line {lineNumber} has '{token}' but the field is declared Integer.");
                    }

                    values[i] = VcfValue.Integer(integer);
                    break;
                case VcfValueType.Float:
                    if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var floatValue))
                    {
                        throw new GenomicsFormatException($"VCF {fieldName} on line {lineNumber} has '{token}' but the field is declared Float.");
                    }

                    values[i] = VcfValue.Float(floatValue);
                    break;
                case VcfValueType.Character:
                    if (token.Length != 1)
                    {
                        throw new GenomicsFormatException($"VCF {fieldName} on line {lineNumber} has '{token}' but the field is declared Character.");
                    }

                    values[i] = VcfValue.Character(token[0]);
                    break;
                case VcfValueType.Flag:
                    throw new GenomicsFormatException($"VCF {fieldName} on line {lineNumber} declares a Flag but also carries a value '{token}'.");
                default:
                    values[i] = VcfValue.String(token);
                    break;
            }
        }

        return values;
    }

    private static bool IsBaseSequence(string text)
    {
        foreach (var c in text)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'A':
                case 'C':
                case 'G':
                case 'T':
                case 'N':
                    continue;
                default:
                    return false;
            }
        }

        return true;
    }
}