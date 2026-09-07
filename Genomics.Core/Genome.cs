using System;
using System.Collections.Generic;
using System.Linq;

namespace Genomics;
/// <summary>
/// A reference genome assembly: a named collection of chromosomes, optionally
/// accompanied by unplaced contigs. Provides a point of truth for the reference
/// sequences that positions and regions are described against.
/// </summary>
public sealed class Genome
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Genome"/> class.
    /// </summary>
    /// <param name="assemblyName">The assembly identifier, for example <c>"GRCh38"</c>.</param>
    /// <param name="chromosomes">The chromosomes of the assembly.</param>
    /// <param name="contigs">Optional unplaced or unlocalized contigs. Defaults to none.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="assemblyName"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentNullException">When <paramref name="chromosomes"/> is null.</exception>
    public Genome(string assemblyName, IEnumerable<Chromosome> chromosomes, IEnumerable<Contig>? contigs = null)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            throw new GenomicsValidationException("A genome assembly name must not be null or whitespace.", nameof(assemblyName));
        }

        if (chromosomes == null)
        {
            throw new ArgumentNullException(nameof(chromosomes));
        }

        AssemblyName = assemblyName;
        Chromosomes = chromosomes.ToArray();
        Contigs = (contigs ?? Enumerable.Empty<Contig>()).ToArray();
    }

    /// <summary>Gets the assembly identifier, for example <c>"GRCh38"</c>.</summary>
    public string AssemblyName { get; }

    /// <summary>Gets the chromosomes of the assembly, in assembly order.</summary>
    public IReadOnlyList<Chromosome> Chromosomes { get; }

    /// <summary>Gets the unplaced or unlocalized contigs of the assembly.</summary>
    public IReadOnlyList<Contig> Contigs { get; }

    /// <summary>
    /// Finds a chromosome by identifier. The <c>chr</c> prefix is ignored and
    /// matching is case-insensitive, so <c>"chr1"</c> finds <c>"1"</c> and vice versa.
    /// </summary>
    /// <param name="name">The chromosome identifier to find.</param>
    /// <returns>The matching chromosome, or null when none matches.</returns>
    public Chromosome? GetChromosome(string name)
    {
        if (name == null)
        {
            return null;
        }

        foreach (var chromosome in Chromosomes)
        {
            if (ChromosomeName.Equals(chromosome.Name, name))
            {
                return chromosome;
            }
        }

        return null;
    }

    /// <summary>Determines whether the assembly contains the given chromosome.</summary>
    /// <param name="chromosome">The chromosome to look for.</param>
    /// <returns>True when a matching chromosome is present.</returns>
    public bool Contains(Chromosome chromosome) => chromosome is not null && GetChromosome(chromosome.Name) is not null;

    /// <summary>Gets the total length of all chromosomes in bases.</summary>
    public long TotalLength
    {
        get
        {
            long total = 0;
            foreach (var chromosome in Chromosomes)
            {
                total += chromosome.Length;
            }

            return total;
        }
    }

    /// <summary>Gets the total length of all contigs in bases.</summary>
    public long TotalContigLength
    {
        get
        {
            long total = 0;
            foreach (var contig in Contigs)
            {
                total += contig.Length;
            }

            return total;
        }
    }

    /// <inheritdoc />
    public override string ToString() => AssemblyName;
}
