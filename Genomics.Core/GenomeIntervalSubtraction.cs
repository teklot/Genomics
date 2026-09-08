using System.Collections.Generic;

namespace Genomics;

/// <summary>
/// The result of subtracting one interval from another: the leftover pieces,
/// ordered from left to right, with zero, one or two intervals.
/// <para>
/// Zero pieces means the removed interval fully swallowed the other; one piece
/// means it clipped one edge; two pieces means it carved out the middle.
/// </para>
/// </summary>
/// <param name="Left">The left-most remaining piece, or null when the result starts at the removed interval's start or beyond.</param>
/// <param name="Right">The right-most remaining piece, or null when the result ends at the removed interval's end or before.</param>
public readonly record struct GenomeIntervalSubtraction(GenomeInterval? Left, GenomeInterval? Right)
{
    /// <summary>Gets the number of remaining pieces (0, 1 or 2).</summary>
    public int Count => (Left.HasValue ? 1 : 0) + (Right.HasValue ? 1 : 0);

    /// <summary>Gets a value indicating whether no pieces remain.</summary>
    public bool IsEmpty => Count == 0;

    /// <summary>Enumerates the remaining pieces, ordered from left to right.</summary>
    /// <returns>The non-null pieces of this subtraction.</returns>
    public IEnumerable<GenomeInterval> Pieces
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