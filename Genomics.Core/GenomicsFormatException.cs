using System;

namespace Genomics;

/// <summary>
/// Raised when a genomics file format is malformed, for example when a FASTA
/// file does not start with a header line or a record has an empty id.
/// </summary>
public class GenomicsFormatException : GenomicsException
{
    /// <summary>Initializes a new instance of the <see cref="GenomicsFormatException"/> class with a message.</summary>
    /// <param name="message">The message that describes the error.</param>
    public GenomicsFormatException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GenomicsFormatException"/> class with a message and inner exception.</summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused this exception.</param>
    public GenomicsFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}