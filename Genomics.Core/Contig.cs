namespace Genomics;

/// <summary>
/// A contiguous sequence assembled from sequencing data — the generic building
/// block of a reference assembly. Chromosomes are distinguished from unplaced
/// contigs by convention only.
/// </summary>
public sealed record Contig
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Contig"/> class, validating the definition.
    /// </summary>
    /// <param name="id">The contig identifier, for example <c>"chr1"</c> or <c>"Contig_1"</c>.</param>
    /// <param name="length">The length of the contig in bases.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> is blank or <paramref name="length"/> is not positive.</exception>
    public Contig(string id, long length)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new GenomicsValidationException("A contig identifier must not be null or whitespace.", nameof(id));
        }

        if (length <= 0)
        {
            throw new GenomicsValidationException("A contig length must be greater than zero.", nameof(length));
        }

        Id = id;
        Length = length;
    }

    /// <summary>Gets the contig identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the length of the contig in bases.</summary>
    public long Length { get; }

    /// <summary>Gets a value indicating whether this contig holds a valid definition.</summary>
    public bool IsValid => !string.IsNullOrWhiteSpace(Id) && Length > 0;

    /// <inheritdoc />
    public override string ToString() => Id;
}