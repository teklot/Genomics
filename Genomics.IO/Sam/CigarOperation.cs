namespace Genomics.IO.Sam;

/// <summary>
/// The CIGAR operation codes defined by the SAM specification. Each operation
/// consumes a length of the read and/or the reference (<see cref="Cigar.ReadLength"/>
/// and <see cref="Cigar.ReferenceLength"/> summarize the totals).
/// </summary>
public enum CigarOperation
{
    /// <summary>Match or substitution; consumes a read base and a reference base.</summary>
    Match = 'M',

    /// <summary>Insertion of read bases not present in the reference; consumes read bases only.</summary>
    Insertion = 'I',

    /// <summary>Deletion of reference bases; consumes reference bases only.</summary>
    Deletion = 'D',

    /// <summary>Skipped region on the reference (for example a spliced intron); consumes reference bases only.</summary>
    SkippedRegion = 'N',

    /// <summary>Soft-clipped read bases retained in the sequence but not aligned; consumes read bases only.</summary>
    SoftClip = 'S',

    /// <summary>Hard-clipped read bases removed from the sequence; consumes nothing.</summary>
    HardClip = 'H',

    /// <summary>Padding used to keep reference and read coordinates aligned; consumes nothing.</summary>
    Padding = 'P',

    /// <summary>Explicit sequence match; consumes a read base and a reference base.</summary>
    SequenceMatch = '=',

    /// <summary>Explicit sequence mismatch; consumes a read base and a reference base.</summary>
    SequenceMismatch = 'X',
}