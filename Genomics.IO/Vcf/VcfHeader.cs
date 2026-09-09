using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// A parsed VCF file header: the <c>##fileformat</c> version, the ordered
/// <c>##</c> meta-information lines (raw, so unknown and custom lines
/// round-trip verbatim), typed views over the recognized structured meta
/// declarations (<c>INFO</c>, <c>FORMAT</c>, <c>FILTER</c>, <c>contig</c>),
/// and the sample names from the <c>#CHROM</c> column line.
/// </summary>
public sealed record VcfHeader
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfHeader"/> record from
    /// parsed parts.
    /// </summary>
    /// <param name="fileFormat">The file-format version; must be valid.</param>
    /// <param name="metaLines">The ordered meta-information lines, excluding the <c>##fileformat</c> line.</param>
    /// <param name="sampleNames">The sample names from the <c>#CHROM</c> line.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="metaLines"/> or <paramref name="sampleNames"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="fileFormat"/> is the invalid sentinel.</exception>
    public VcfHeader(VcfVersion fileFormat, IReadOnlyList<VcfMetaLine> metaLines, IReadOnlyList<string> sampleNames)
    {
        if (!fileFormat.IsValid)
        {
            throw new GenomicsValidationException("A VCF header requires a valid file format version.");
        }

        if (metaLines is null)
        {
            throw new ArgumentNullException(nameof(metaLines));
        }

        if (sampleNames is null)
        {
            throw new ArgumentNullException(nameof(sampleNames));
        }

        FileFormat = fileFormat;
        MetaLines = metaLines;
        SampleNames = sampleNames;

        var infoMetas = new List<VcfInfoMeta>();
        var formatMetas = new List<VcfFormatMeta>();
        var filterMetas = new List<VcfFilterMeta>();
        var contigs = new List<VcfContigMeta>();

        foreach (var line in metaLines)
        {
            switch (line.Key)
            {
                case "INFO":
                    if (VcfStructuredMetaParser.TryParseInfoMeta(line.RawValue, out var infoMeta))
                    {
                        infoMetas.Add(infoMeta!);
                    }

                    break;
                case "FORMAT":
                    if (VcfStructuredMetaParser.TryParseFormatMeta(line.RawValue, out var formatMeta))
                    {
                        formatMetas.Add(formatMeta!);
                    }

                    break;
                case "FILTER":
                    if (VcfStructuredMetaParser.TryParseFilterMeta(line.RawValue, out var filterMeta))
                    {
                        filterMetas.Add(filterMeta!);
                    }

                    break;
                case "contig":
                    if (VcfStructuredMetaParser.TryParseContigMeta(line.RawValue, out var contig))
                    {
                        contigs.Add(contig!);
                    }

                    break;
            }
        }

        InfoMetas = infoMetas;
        FormatMetas = formatMetas;
        FilterMetas = filterMetas;
        Contigs = contigs;
    }

    /// <summary>Gets the file-format version.</summary>
    public VcfVersion FileFormat { get; }

    /// <summary>Gets the ordered meta-information lines, excluding <c>##fileformat</c>.</summary>
    public IReadOnlyList<VcfMetaLine> MetaLines { get; }

    /// <summary>Gets the typed INFO field declarations.</summary>
    public IReadOnlyList<VcfInfoMeta> InfoMetas { get; }

    /// <summary>Gets the typed FORMAT field declarations.</summary>
    public IReadOnlyList<VcfFormatMeta> FormatMetas { get; }

    /// <summary>Gets the typed FILTER declarations.</summary>
    public IReadOnlyList<VcfFilterMeta> FilterMetas { get; }

    /// <summary>Gets the typed contig declarations.</summary>
    public IReadOnlyList<VcfContigMeta> Contigs { get; }

    /// <summary>Gets the sample names from the <c>#CHROM</c> line, in file order.</summary>
    public IReadOnlyList<string> SampleNames { get; }

    /// <summary>Looks up a declared INFO field.</summary>
    /// <param name="id">The INFO field id.</param>
    /// <returns>The declaration, or null when not declared.</returns>
    public VcfInfoMeta? FindInfo(string id)
    {
        foreach (var meta in InfoMetas)
        {
            if (meta.Id == id)
            {
                return meta;
            }
        }

        return null;
    }

    /// <summary>Looks up a declared FORMAT field.</summary>
    /// <param name="id">The FORMAT field id.</param>
    /// <returns>The declaration, or null when not declared.</returns>
    public VcfFormatMeta? FindFormat(string id)
    {
        foreach (var meta in FormatMetas)
        {
            if (meta.Id == id)
            {
                return meta;
            }
        }

        return null;
    }

    /// <summary>Looks up a declared FILTER.</summary>
    /// <param name="id">The filter id.</param>
    /// <returns>The declaration, or null when not declared.</returns>
    public VcfFilterMeta? FindFilter(string id)
    {
        foreach (var meta in FilterMetas)
        {
            if (meta.Id == id)
            {
                return meta;
            }
        }

        return null;
    }

    /// <summary>
    /// Parses a header block from its text, including the <c>##fileformat</c>
    /// line and the <c>#CHROM</c> column line. Any data after the header block
    /// is ignored.
    /// </summary>
    /// <param name="text">The header block text.</param>
    /// <param name="cancellationToken">A token to observe while parsing.</param>
    /// <returns>The parsed header.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When the header block is malformed.</exception>
    public static async Task<VcfHeader> ParseAsync(string text, CancellationToken cancellationToken = default)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        using var reader = new StringReader(text);
        var lineReader = new VcfLineReader(reader);
        return await VcfHeaderParser.ParseAsync(lineReader, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Returns the whole header block in file form, ending with a newline.</summary>
    /// <returns>The <c>##</c> lines, the <c>#CHROM</c> line, and a trailing newline.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("##fileformat=").Append(FileFormat.ToString()).Append('\n');
        foreach (var meta in MetaLines)
        {
            sb.Append(meta.ToString()).Append('\n');
        }

        sb.Append("#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO");
        if (SampleNames.Count > 0)
        {
            sb.Append("\tFORMAT");
            foreach (var sample in SampleNames)
            {
                sb.Append('\t').Append(sample);
            }
        }

        sb.Append('\n');
        return sb.ToString();
    }
}