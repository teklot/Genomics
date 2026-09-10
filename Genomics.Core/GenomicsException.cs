using System;

namespace Genomics;
/// <summary>
/// Base type for all exceptions raised by the Genomics platform.
/// </summary>
public class GenomicsException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="GenomicsException"/> class.</summary>
    public GenomicsException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GenomicsException"/> class with a message.</summary>
    /// <param name="message">The message that describes the error.</param>
    public GenomicsException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GenomicsException"/> class with a message and inner exception.</summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused this exception.</param>
    public GenomicsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Raised when a genomic domain value fails validation, for example when a
/// coordinate is outside its allowed range or a sequence contains illegal bases.
/// </summary>
public class GenomicsValidationException : GenomicsException
{
    /// <summary>Initializes a new instance of the <see cref="GenomicsValidationException"/> class with a message.</summary>
    /// <param name="message">The message that describes the error.</param>
    public GenomicsValidationException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GenomicsValidationException"/> class with a message and inner exception.</summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused this exception.</param>
    public GenomicsValidationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GenomicsValidationException"/> class with a message and the offending parameter name.</summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="paramName">The name of the parameter that caused the error.</param>
    public GenomicsValidationException(string message, string paramName)
        : base($"{message} (parameter '{paramName}')")
    {
    }
}

/// <summary>
/// Raised when an index (for example a BAM .bai index) is missing, malformed, or
/// inconsistent with its data file.
/// </summary>
public class GenomicsIndexException : GenomicsException
{
    /// <summary>Initializes a new instance of the <see cref="GenomicsIndexException"/> class with a message.</summary>
    /// <param name="message">The message that describes the error.</param>
    public GenomicsIndexException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GenomicsIndexException"/> class with a message and inner exception.</summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused this exception.</param>
    public GenomicsIndexException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
