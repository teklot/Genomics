using System;
using System.Buffers.Binary;
using System.Text;
using Genomics;
using Genomics.IO.Sam;
using Genomics.Sequencing;

namespace Genomics.IO.Bam;

/// <summary>
/// Encodes and decodes a single BAM alignment record between the SAM
/// record model and the binary wire format.
/// </summary>
internal static class BamRecordCodec
{
    /// <summary>
    /// Decodes a single BAM alignment record from its binary representation.
    /// </summary>
    /// <param name="data">The raw record bytes (without the leading block_size int32).</param>
    /// <param name="refMap">The reference name map for resolving tid values.</param>
    /// <returns>The decoded SAM record.</returns>
    public static SamRecord Decode(ReadOnlySpan<byte> data, ReferenceNameMap refMap)
    {
        var pos = 0;

        var refId = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4));
        pos += 4;

        var alignPos = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4));
        pos += 4;
        var samPos = alignPos + 1;

        var lReadName = data[pos];
        pos += 1;

        var mapQ = data[pos];
        pos += 1;

        var bin = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(pos, 2));
        pos += 2;

        var nCigarOp = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(pos, 2));
        pos += 2;

        var flag = (SamFlag)BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(pos, 2));
        pos += 2;

        var lSeq = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4));
        pos += 4;

        var nextRefId = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4));
        pos += 4;

        var nextPos = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4));
        pos += 4;
        var samPNext = nextPos + 1;

        var tLen = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4));
        pos += 4;

        var qName = Encoding.UTF8.GetString(data.Slice(pos, lReadName - 1).ToArray());
        pos += lReadName;

        var cigarEncoded = new uint[nCigarOp];
        for (var i = 0; i < nCigarOp; i++)
        {
            cigarEncoded[i] = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(pos, 4));
            pos += 4;
        }

        var cigar = BamEncoding.DecodeCigar(cigarEncoded);

        var seqPacked = data.Slice(pos, (lSeq + 1) / 2);
        var sequence = lSeq > 0 ? BamEncoding.UnpackSequence(seqPacked.ToArray(), lSeq) : null;
        pos += (lSeq + 1) / 2;

        QualityScores? quality = null;
        if (lSeq > 0)
        {
            var allMissing = true;
            for (var i = 0; i < lSeq; i++)
            {
                if (data[pos + i] != 0xFF)
                {
                    allMissing = false;
                    break;
                }
            }

            if (!allMissing)
            {
                var qualChars = new char[lSeq];
                for (var i = 0; i < lSeq; i++)
                {
                    qualChars[i] = (char)(data[pos + i] + 33);
                }

                quality = new QualityScores(new string(qualChars));
            }
        }

        if (lSeq > 0)
        {
            pos += lSeq;
        }

        var tags = BamEncoding.DecodeAuxTags(data.Slice(pos));

        var rName = refMap.GetName(refId);
        var rNext = ResolveRNext(refMap, refId, nextRefId, flag);

        return new SamRecord(qName, flag, rName, samPos, mapQ, cigar, rNext, samPNext, tLen, sequence, quality, tags);
    }

    /// <summary>
    /// Encodes a SAM record into BAM binary format.
    /// </summary>
    /// <param name="record">The SAM record to encode.</param>
    /// <param name="refMap">The reference name map for resolving names to tids.</param>
    /// <returns>The encoded record bytes including the leading block_size int32.</returns>
    public static byte[] Encode(SamRecord record, ReferenceNameMap refMap)
    {
        var refId = refMap.GetTid(record.RName);
        var nextRefId = ResolveNextRefId(record, refMap);

        var qNameBytes = Encoding.UTF8.GetBytes(record.QName);
        var lReadName = qNameBytes.Length + 1;

        var cigar = record.Cigar is not null ? BamEncoding.EncodeCigar(record.Cigar) : Array.Empty<uint>();
        var nCigarOp = (ushort)cigar.Length;

        var sequence = record.Sequence ?? string.Empty;
        var lSeq = sequence.Length;
        var packedSeq = BamEncoding.PackSequence(sequence);

        byte[] qualBytes;
        if (record.Quality is not null)
        {
            var ascii = record.Quality.ToAscii();
            qualBytes = new byte[ascii.Length];
            for (var i = 0; i < ascii.Length; i++)
            {
                qualBytes[i] = (byte)(ascii[i] - 33);
            }
        }
        else
        {
            qualBytes = new byte[lSeq];
            for (var i = 0; i < lSeq; i++)
            {
                qualBytes[i] = 0xFF;
            }
        }

        var auxBytes = BamEncoding.EncodeAuxTags(record.Tags);
        var cigarBytes = new byte[cigar.Length * 4];
        for (var i = 0; i < cigar.Length; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(cigarBytes.AsSpan(i * 4), cigar[i]);
        }

        var alignPos = record.Pos - 1;
        var samPNext = record.PNext - 1;

        var blockSize = 32 + lReadName + cigarBytes.Length + packedSeq.Length + qualBytes.Length + auxBytes.Length;
        var result = new byte[4 + blockSize];
        var p = 0;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), blockSize);
        p += 4;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), refId);
        p += 4;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), alignPos);
        p += 4;

        result[p] = (byte)lReadName;
        p++;

        result[p] = (byte)record.MapQ;
        p++;

        var endPos = record.Pos > 0 && record.Cigar is not null ? record.Pos + record.ReferenceLength - 1 : record.Pos;
        var bin = endPos > record.Pos ? BamEncoding.Reg2Bin(record.Pos - 1, endPos) : 0;
        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(p), (ushort)bin);
        p += 2;

        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(p), nCigarOp);
        p += 2;

        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(p), (ushort)(int)record.Flag);
        p += 2;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), lSeq);
        p += 4;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), nextRefId);
        p += 4;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), samPNext);
        p += 4;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), record.TLen);
        p += 4;

        Array.Copy(qNameBytes, 0, result, p, qNameBytes.Length);
        result[p + qNameBytes.Length] = 0;
        p += lReadName;

        Array.Copy(cigarBytes, 0, result, p, cigarBytes.Length);
        p += cigarBytes.Length;

        Array.Copy(packedSeq, 0, result, p, packedSeq.Length);
        p += packedSeq.Length;

        Array.Copy(qualBytes, 0, result, p, qualBytes.Length);
        p += qualBytes.Length;

        Array.Copy(auxBytes, 0, result, p, auxBytes.Length);

        return result;
    }

    private static string ResolveRNext(ReferenceNameMap refMap, int refId, int nextRefId, SamFlag flag)
    {
        var isMateUnmapped = flag.IsMateUnmapped();
        if (isMateUnmapped && nextRefId < 0)
        {
            return "*";
        }

        if (nextRefId == refId && nextRefId >= 0)
        {
            return "=";
        }

        return refMap.GetName(nextRefId);
    }

    private static int ResolveNextRefId(SamRecord record, ReferenceNameMap refMap)
    {
        if (record.RNext == "=")
        {
            return refMap.GetTid(record.RName);
        }

        if (record.RNext == "*")
        {
            return -1;
        }

        return refMap.GetTid(record.RNext);
    }
}
