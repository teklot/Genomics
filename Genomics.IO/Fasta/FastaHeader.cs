using System;
using Genomics;

namespace Genomics.IO.Fasta;

/// <summary>
/// The header line of a FASTA record: the id (first whitespace-delimited token
/// after the leading <c>&gt;</c>) and an optional human-readable description
/// (the remainder of the line).
/// </summary>
public sealed record FastaHeader
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FastaHeader"/> record.
    /// </summary>
    /// <param name="id">The sequence identifier; must be non-empty.</param>
    /// <param name="description">An optional description. Defaults to an empty string.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> is null or whitespace.</exception>
    public FastaHeader(string id, string description = "")
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new GenomicsValidationException("A FASTA header id must be a non-empty string.", nameof(id));
        }

        Id = id;
        Description = description ?? string.Empty;
    }

    /// <summary>Gets the sequence identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the human-readable description, or an empty string when absent.</summary>
    public string Description { get; }

    /// <summary>Returns the header line as it appears after the leading <c>&gt;</c>.</summary>
    /// <returns><c>id</c>, or <c>id description</c> when a description is present.</returns>
    public override string ToString() => Description.Length == 0 ? Id : $"{Id} {Description}";
}