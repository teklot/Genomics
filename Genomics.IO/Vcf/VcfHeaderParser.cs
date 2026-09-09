using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// Internal header-block parser: reads the <c>##fileformat</c> line, the
/// <c>##</c> meta-information lines, and the <c>#CHROM</c> column line from a
/// <see cref="VcfLineReader"/>. Not part of the public API.
/// </summary>
internal static class VcfHeaderParser
{
    private const string ColumnLinePrefix = "#CHROM";

    /// <summary>
    /// Parses the header block from the current position of the line reader.
    /// The reader is positioned just after the <c>#CHROM</c> line on return.
    /// </summary>
    public static async Task<VcfHeader> ParseAsync(VcfLineReader lineReader, CancellationToken cancellationToken)
    {
        var metaLines = new List<VcfMetaLine>();

        var fileformatLine = await lineReader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
        if (fileformatLine is null)
        {
            throw new GenomicsFormatException("VCF file is empty: expected a ##fileformat line.");
        }

        VcfVersion fileFormat;
        if (!fileformatLine.StartsWith("##fileformat=", StringComparison.Ordinal))
        {
            throw new GenomicsFormatException($"VCF file must start with a ##fileformat line (line {lineReader.LineNumber}).");
        }

        try
        {
            fileFormat = VcfVersion.Parse(fileformatLine.Substring("##fileformat=".Length));
        }
        catch (GenomicsValidationException e)
        {
            throw new GenomicsFormatException($"Invalid ##fileformat line {lineReader.LineNumber}: {e.Message}", e);
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = await lineReader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
            {
                throw new GenomicsFormatException("VCF file ended before the #CHROM column line was found.");
            }

            if (line.StartsWith("##", StringComparison.Ordinal))
            {
                var equals = line.IndexOf('=');
                if (equals <= 2)
                {
                    throw new GenomicsFormatException($"Malformed meta-information line {lineReader.LineNumber}: missing '='.");
                }

                metaLines.Add(new VcfMetaLine(line.Substring(2, equals - 2), line.Substring(equals + 1)));
                continue;
            }

            if (line.StartsWith(ColumnLinePrefix, StringComparison.Ordinal))
            {
                var sampleNames = ParseColumnLine(line, lineReader.LineNumber);
                metaLines.TrimExcess();
                return new VcfHeader(fileFormat, metaLines, sampleNames);
            }

            if (line.Length > 0 && line[0] == '#')
            {
                throw new GenomicsFormatException($"Unexpected header line {lineReader.LineNumber}: expected ## meta-information lines or the #CHROM column line.");
            }

            throw new GenomicsFormatException($"VCF data appears before the #CHROM column line (line {lineReader.LineNumber}).");
        }
    }

    private static List<string> ParseColumnLine(string line, long lineNumber)
    {
        var columns = line.Split('\t');
        var fixedNames = new[] { "#CHROM", "POS", "ID", "REF", "ALT", "QUAL", "FILTER", "INFO" };

        if (columns.Length < fixedNames.Length)
        {
            throw new GenomicsFormatException($"The #CHROM column line (line {lineNumber}) has {columns.Length} columns; at least {fixedNames.Length} are required.");
        }

        for (var i = 0; i < fixedNames.Length; i++)
        {
            if (columns[i] != fixedNames[i])
            {
                throw new GenomicsFormatException($"The #CHROM column line (line {lineNumber}) has unexpected column '{columns[i]}' in position {i + 1}; expected '{fixedNames[i]}'.");
            }
        }

        var samples = new List<string>();
        if (columns.Length > fixedNames.Length)
        {
            if (columns[fixedNames.Length] != "FORMAT")
            {
                throw new GenomicsFormatException($"The #CHROM column line (line {lineNumber}) must name the FORMAT column after INFO when samples are present.");
            }

            for (var i = fixedNames.Length + 1; i < columns.Length; i++)
            {
                if (columns[i].Length == 0)
                {
                    throw new GenomicsFormatException($"The #CHROM column line (line {lineNumber}) has an empty sample name.");
                }

                samples.Add(columns[i]);
            }
        }

        return samples;
    }
}