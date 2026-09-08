using System.Collections.Generic;

namespace Genomics;

/// <summary>
/// The result of subtracting one region from another: the leftover pieces on the
/// same chromosome, ordered from left to right, with zero, one or two regions.
/// <para>
/// Zero pieces means the removed region fully swallowed the other; one piece
/// means it clipped one edge (or the regions were on different chromosomes);
/// two pieces means it carved out the middle.
/// </para>
/// </summary>
/// <param name="Left">The left-most remaining region, or null when the result starts at the removed region's start or beyond.</param>
/// <param name="Right">The right-most remaining region, or null when the result ends at the removed region's end or before.</param>
public readonly record struct GenomeRegionSubtraction(GenomeRegion? Left, GenomeRegion? Right)
{
    /// <summary>Gets the number of remaining pieces (0, 1 or 2).</summary>
    public int Count => (Left.HasValue ? 1 : 0) + (Right.HasValue ? 1 : 0);

    /// <summary>Gets a value indicating whether no pieces remain.</summary>
    public bool IsEmpty => Count == 0;

    /// <summary>Enumerates the remaining pieces, ordered from left to right.</summary>
    /// <returns>The non-null pieces of this subtraction.</returns>
    public IEnumerable<GenomeRegion> Pieces
    {
        get
        {
            if (Left.HasValue)
            {
                yield return Left.Value;
            }

            if (Right.HasValue)
            {
                yield return Right.Value;
            }
        }
    }
}