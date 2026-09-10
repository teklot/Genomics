using System.IO;

namespace Genomics.IO.Bam.Indexing;

/// <summary>
/// Serializes a <see cref="BamIndex"/> to and from its on-disk byte layout.
/// Implementations are selected by index format (for example BAI v1 now, CSI later).
/// </summary>
internal interface IBamIndexSerializer
{
    /// <summary>Writes the index to the stream.</summary>
    void Write(Stream stream, BamIndex index);

    /// <summary>Reads an index from the stream.</summary>
    BamIndex Read(Stream stream);
}