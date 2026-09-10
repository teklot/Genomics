using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Genomics;

namespace Genomics.IO.Bam.Indexing;

/// <summary>
/// Reads and writes <see cref="BamIndex"/> instances in the BAI v1 on-disk format.
/// </summary>
public static class BamIndexCodec
{
    private static readonly IBamIndexSerializer Serializer = BaiIndexSerializer.Instance;

    /// <summary>
    /// Writes the index to the given stream at its current position.
    /// </summary>
    /// <param name="stream">The stream to write to. The caller remains responsible for disposing it.</param>
    /// <param name="index">The index to serialize.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="index"/> is null.</exception>
    public static void Write(Stream stream, BamIndex index)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (index is null)
        {
            throw new ArgumentNullException(nameof(index));
        }

        Serializer.Write(stream, index);
    }

    /// <summary>
    /// Reads an index from the given stream at its current position.
    /// </summary>
    /// <param name="stream">The stream to read from. The caller remains responsible for disposing it.</param>
    /// <returns>The deserialized index.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsIndexException">When the data is not a well-formed BAI index.</exception>
    public static BamIndex Read(Stream stream)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        return Serializer.Read(stream);
    }

    /// <summary>
    /// Validates that the writer's virtual offsets and bin numbering are
    /// consistent with the BAM records of the indexed file. Currently limited
    /// to structural checks of the in-memory model.
    /// </summary>
    /// <param name="index">The index to validate.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="index"/> is null.</exception>
    /// <exception cref="GenomicsIndexException">When the index fails a structural check.</exception>
    public static void Validate(BamIndex index)
    {
        if (index is null)
        {
            throw new ArgumentNullException(nameof(index));
        }

        foreach (var reference in index.References)
        {
            foreach (var bin in reference.Bins)
            {
                if (bin.Number < 0 || bin.Number > 0xFFFF)
                {
                    throw new GenomicsIndexException($"Invalid BAM bin number {bin.Number}.");
                }

                foreach (var chunk in bin.Chunks)
                {
                    if (chunk.End.Value < chunk.Begin.Value)
                    {
                        throw new GenomicsIndexException($"Chunk end {chunk.End.Value} precedes chunk begin {chunk.Begin.Value}.");
                    }
                }
            }
        }
    }
}