namespace Genomics;

/// <summary>
/// A biological sample — the subject of a sequencing experiment, identified by
/// an arbitrary identifier with optional name and description.
/// </summary>
public sealed record Sample
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Sample"/> class, validating the identifier.
    /// </summary>
    /// <param name="id">The required sample identifier.</param>
    /// <param name="name">An optional human-readable sample name.</param>
    /// <param name="description">An optional free-text description.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> is null or whitespace.</exception>
    public Sample(string id, string? name = null, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new GenomicsValidationException("A sample identifier must not be null or whitespace.", nameof(id));
        }

        Id = id;
        Name = name;
        Description = description;
    }

    /// <summary>Gets the sample identifier.</summary>
    public string Id { get; }

    /// <summary>Gets an optional human-readable sample name.</summary>
    public string? Name { get; }

    /// <summary>Gets an optional free-text description.</summary>
    public string? Description { get; }

    /// <summary>Gets a value indicating whether this sample holds a valid identifier.</summary>
    public bool IsValid => !string.IsNullOrWhiteSpace(Id);

    /// <inheritdoc />
    public override string ToString() => Name ?? Id;
}