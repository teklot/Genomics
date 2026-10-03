namespace Genomics.Sequences;

/// <summary>
/// One column of a pairwise alignment: how a slice of the query and a slice of
/// the reference correspond. Insertions and deletions are described relative to
/// the reference, so they carry the same meaning as the <c>I</c> and <c>D</c>
/// CIGAR operations (roadmap v1.2).
/// </summary>
public enum AlignmentOperation
{
    /// <summary>The query base and the reference base are identical.</summary>
    Match,

    /// <summary>The query base and the reference base differ.</summary>
    Mismatch,

    /// <summary>A query base aligned against nothing in the reference: a gap in the reference.</summary>
    Insertion,

    /// <summary>A reference base aligned against nothing in the query: a gap in the query.</summary>
    Deletion,
}
