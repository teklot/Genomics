using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using Genomics;

namespace Genomics.IO.Bam.Indexing;

/// <summary>
/// Serializes a <see cref="BamIndex"/> in the BAI v1 format described by the
/// SAM specification, using the BGZF virtual-offset chunk layout.
/// </summary>
internal sealed class BaiIndexSerializer : IBamIndexSerializer
{
    private static readonly byte[] Magic = { 0x42, 0x41, 0x49, 0x01 };

    /// <summary>Gets the shared instance.</summary>
    public static BaiIndexSerializer Instance { get; } = new();

    /// <inheritdoc/>
    public void Write(Stream stream, BamIndex index)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (index is null)
        {
            throw new ArgumentNullException(nameof(index));
        }

        stream.Write(Magic, 0, Magic.Length);

        var buffer = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(buffer, index.References.Count);
        stream.Write(buffer, 0, 4);

        foreach (var reference in index.References)
        {
            BinaryPrimitives.WriteInt32LittleEndian(buffer, reference.Bins.Count);
            stream.Write(buffer, 0, 4);

            foreach (var bin in reference.Bins)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(buffer, (uint)bin.Number);
                stream.Write(buffer, 0, 4);

                BinaryPrimitives.WriteInt32LittleEndian(buffer, bin.Chunks.Count);
                stream.Write(buffer, 0, 4);

                foreach (var chunk in bin.Chunks)
                {
                    BinaryPrimitives.WriteUInt64LittleEndian(buffer, chunk.Begin.Value);
                    stream.Write(buffer, 0, 8);

                    BinaryPrimitives.WriteUInt64LittleEndian(buffer, chunk.End.Value);
                    stream.Write(buffer, 0, 8);
                }
            }

            BinaryPrimitives.WriteInt32LittleEndian(buffer, reference.LinearIntervals.Count);
            stream.Write(buffer, 0, 4);

            foreach (var interval in reference.LinearIntervals)
            {
                BinaryPrimitives.WriteUInt64LittleEndian(buffer, interval.Value);
                stream.Write(buffer, 0, 8);
            }
        }
    }

    /// <inheritdoc/>
    public BamIndex Read(Stream stream)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);

        var magic = reader.ReadBytes(4);
        if (magic.Length != 4 || !magic.AsSpan().SequenceEqual(Magic))
        {
            throw new GenomicsIndexException("Missing BAI magic string 'BAI\\1'.");
        }

        var nRef = ReadInt32(reader, "reference count");
        if (nRef < 0)
        {
            throw new GenomicsIndexException($"Invalid BAI reference count {nRef}.");
        }

        var references = new BamReferenceIndex[nRef];
        for (var i = 0; i < nRef; i++)
        {
            var nBin = ReadInt32(reader, "bin count");
            if (nBin < 0)
            {
                throw new GenomicsIndexException($"Invalid BAI bin count {nBin} for reference {i}.");
            }

            var bins = new BamBin[nBin];
            for (var b = 0; b < nBin; b++)
            {
                var binNumber = reader.ReadUInt32();
                if (binNumber > int.MaxValue)
                {
                    throw new GenomicsIndexException($"Invalid BAI bin number 0x{binNumber:X} for reference {i}.");
                }

                var nChunk = ReadInt32(reader, "chunk count");
                if (nChunk < 0)
                {
                    throw new GenomicsIndexException($"Invalid BAI chunk count {nChunk} for bin {binNumber}.");
                }

                var chunks = new BamChunk[nChunk];
                for (var c = 0; c < nChunk; c++)
                {
                    chunks[c] = new BamChunk(
                        BamVirtualOffset.FromValue(reader.ReadUInt64()),
                        BamVirtualOffset.FromValue(reader.ReadUInt64()));
                }

                bins[b] = new BamBin((int)binNumber, chunks);
            }

            var nIntv = ReadInt32(reader, "linear interval count");
            if (nIntv < 0)
            {
                throw new GenomicsIndexException($"Invalid BAI interval count {nIntv} for reference {i}.");
            }

            var intervals = new BamVirtualOffset[nIntv];
            for (var k = 0; k < nIntv; k++)
            {
                intervals[k] = BamVirtualOffset.FromValue(reader.ReadUInt64());
            }

            references[i] = new BamReferenceIndex(bins, intervals);
        }

        return new BamIndex(references);
    }

    private static int ReadInt32(BinaryReader reader, string field)
    {
        try
        {
            return reader.ReadInt32();
        }
        catch (EndOfStreamException exception)
        {
            throw new GenomicsIndexException($"Truncated BAI file while reading {field}.", exception);
        }
    }
}