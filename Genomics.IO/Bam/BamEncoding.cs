using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;
using Genomics.IO.Sam;

namespace Genomics.IO.Bam;

/// <summary>
/// Internal helpers for BAM binary encoding: sequence packing, CIGAR
/// integer encoding, and aux tag binary serialization.
/// </summary>
internal static class BamEncoding
{
    private static readonly int[] BaseToNibble =
    {
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 0, -1, -1,
        -1, 1, 14, 2, 13, -1, -1, 4, 11, -1, -1, 12, -1, 3, 15, -1,
        -1, -1, 5, 6, 8, -1, 7, 9, -1, 10, -1, -1, -1, -1, -1, -1,
        -1, 1, 14, 2, 13, -1, -1, 4, 11, -1, -1, 12, -1, 3, 15, -1,
        -1, -1, 5, 6, 8, -1, 7, 9, -1, 10, -1, -1, -1, -1, -1, -1,
    };

    private static readonly char[] NibbleToBase = { '=', 'A', 'C', 'M', 'G', 'R', 'S', 'V', 'T', 'W', 'Y', 'H', 'K', 'D', 'B', 'N' };

    private static readonly Dictionary<char, int> CigarOpToCode = new()
    {
        ['M'] = 0, ['I'] = 1, ['D'] = 2, ['N'] = 3, ['S'] = 4,
        ['H'] = 5, ['P'] = 6, ['='] = 7, ['X'] = 8,
    };

    private static readonly char[] CigarCodeToOp = { 'M', 'I', 'D', 'N', 'S', 'H', 'P', '=', 'X' };

    /// <summary>
    /// Packs a nucleotide sequence into BAM's 2-bases-per-byte format.
    /// Unknown characters are encoded as N (0xF).
    /// </summary>
    public static byte[] PackSequence(string sequence)
    {
        if (sequence is null || sequence.Length == 0)
        {
            return Array.Empty<byte>();
        }

        var packed = new byte[(sequence.Length + 1) / 2];
        for (var i = 0; i < sequence.Length; i++)
        {
            var c = sequence[i];
            var nibble = c < BaseToNibble.Length ? BaseToNibble[c] : 15;
            if (nibble < 0)
            {
                nibble = 15;
            }

            var byteIndex = i / 2;
            if (i % 2 == 0)
            {
                packed[byteIndex] = (byte)(nibble << 4);
            }
            else
            {
                packed[byteIndex] |= (byte)nibble;
            }
        }

        return packed;
    }

    /// <summary>
    /// Unpacks BAM's 2-bases-per-byte format into a nucleotide sequence string.
    /// </summary>
    public static string UnpackSequence(byte[] data, int length)
    {
        if (length == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(length);
        for (var i = 0; i < length; i++)
        {
            var byteVal = data[i / 2];
            var nibble = i % 2 == 0 ? (byteVal >> 4) & 0x0F : byteVal & 0x0F;
            sb.Append(NibbleToBase[nibble]);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Encodes a CIGAR into BAM's uint32 array format.
    /// </summary>
    public static uint[] EncodeCigar(Cigar cigar)
    {
        if (cigar is null)
        {
            return Array.Empty<uint>();
        }

        var result = new uint[cigar.Count];
        for (var i = 0; i < cigar.Count; i++)
        {
            var op = cigar[i];
            var opCode = CigarOpToCode.TryGetValue((char)op.Operation, out var code) ? code : 0;
            result[i] = (uint)(op.Length << 4 | opCode);
        }

        return result;
    }

    /// <summary>
    /// Decodes BAM's uint32 array format into a CIGAR.
    /// </summary>
    public static Cigar? DecodeCigar(uint[] encoded)
    {
        if (encoded is null || encoded.Length == 0)
        {
            return null;
        }

        var ops = new List<CigarOp>(encoded.Length);
        foreach (var val in encoded)
        {
            var length = (int)(val >> 4);
            var opCode = (int)(val & 0xF);
            var opChar = opCode < CigarCodeToOp.Length ? CigarCodeToOp[opCode] : 'M';
            ops.Add(new CigarOp((CigarOperation)opChar, length));
        }

        return new Cigar(ops);
    }

    /// <summary>
    /// Encodes aux tags into BAM's binary format.
    /// </summary>
    public static byte[] EncodeAuxTags(IReadOnlyList<SamTag> tags)
    {
        if (tags is null || tags.Count == 0)
        {
            return Array.Empty<byte>();
        }

        using var output = new System.IO.MemoryStream();
        foreach (var tag in tags)
        {
            output.WriteByte((byte)tag.Name[0]);
            output.WriteByte((byte)tag.Name[1]);

            switch (tag.Type)
            {
                case SamTagType.Character:
                    output.WriteByte((byte)'A');
                    output.WriteByte((byte)tag.Value.GetCharacter());
                    break;
                case SamTagType.Integer:
                    var intVal = tag.Value.GetInteger();
                    if (intVal >= byte.MinValue && intVal <= byte.MaxValue)
                    {
                        output.WriteByte((byte)'C');
                        output.WriteByte((byte)intVal);
                    }
                    else if (intVal >= sbyte.MinValue && intVal <= sbyte.MaxValue)
                    {
                        output.WriteByte((byte)'c');
                        output.WriteByte((byte)(sbyte)intVal);
                    }
                    else if (intVal >= short.MinValue && intVal <= short.MaxValue)
                    {
                        output.WriteByte((byte)'s');
                        WriteInt16LittleEndian(output, (short)intVal);
                    }
                    else if (intVal >= ushort.MinValue && intVal <= ushort.MaxValue)
                    {
                        output.WriteByte((byte)'S');
                        WriteUInt16LittleEndian(output, (ushort)intVal);
                    }
                    else
                    {
                        output.WriteByte((byte)'i');
                        WriteInt32LittleEndian(output, intVal);
                    }

                    break;
                case SamTagType.Float:
                    output.WriteByte((byte)'f');
                    WriteFloatLittleEndian(output, tag.Value.GetFloat());
                    break;
                case SamTagType.String:
                    output.WriteByte((byte)'Z');
                    var strBytes = Encoding.UTF8.GetBytes(tag.Value.GetString());
                    output.Write(strBytes, 0, strBytes.Length);
                    output.WriteByte(0);
                    break;
                case SamTagType.Hex:
                    output.WriteByte((byte)'H');
                    var hexBytes = DecodeHex(tag.Value.GetHex());
                    output.Write(hexBytes, 0, hexBytes.Length);
                    output.WriteByte(0);
                    break;
                case SamTagType.ByteArray:
                    var arr = tag.Value.GetByteArray();
                    output.WriteByte((byte)'B');
                    output.WriteByte((byte)arr.ElementType);
                    WriteInt32LittleEndian(output, arr.Count);
                    if (arr.IsFloat)
                    {
                        foreach (var v in arr.Floats)
                        {
                            WriteFloatLittleEndian(output, v);
                        }
                    }
                    else
                    {
                        foreach (var v in arr.Integers)
                        {
                            switch (arr.ElementType)
                            {
                                case 'c':
                                    output.WriteByte((byte)(sbyte)v);
                                    break;
                                case 'C':
                                    output.WriteByte((byte)v);
                                    break;
                                case 's':
                                    WriteInt16LittleEndian(output, (short)v);
                                    break;
                                case 'S':
                                    WriteUInt16LittleEndian(output, (ushort)v);
                                    break;
                                default:
                                    WriteInt32LittleEndian(output, (int)v);
                                    break;
                            }
                        }
                    }

                    break;
            }
        }

        return output.ToArray();
    }

    /// <summary>
    /// Decodes aux tags from BAM's binary format.
    /// </summary>
    public static List<SamTag> DecodeAuxTags(ReadOnlySpan<byte> data)
    {
        var tags = new List<SamTag>();
        var pos = 0;

        while (pos + 2 < data.Length)
        {
            var name = new string(new[] { (char)data[pos], (char)data[pos + 1] });
            pos += 2;
            var typeChar = (char)data[pos];
            pos++;

            switch (typeChar)
            {
                case 'A':
                    tags.Add(new SamTag(name, SamTagType.Character, SamTagValue.Character((char)data[pos])));
                    pos += 1;
                    break;
                case 'c':
                    tags.Add(new SamTag(name, SamTagType.Integer, SamTagValue.Integer((sbyte)data[pos])));
                    pos += 1;
                    break;
                case 'C':
                    tags.Add(new SamTag(name, SamTagType.Integer, SamTagValue.Integer(data[pos])));
                    pos += 1;
                    break;
                case 's':
                    tags.Add(new SamTag(name, SamTagType.Integer, SamTagValue.Integer(BinaryPrimitives.ReadInt16LittleEndian(data.Slice(pos, 2)))));
                    pos += 2;
                    break;
                case 'S':
                    tags.Add(new SamTag(name, SamTagType.Integer, SamTagValue.Integer(BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(pos, 2)))));
                    pos += 2;
                    break;
                case 'i':
                    tags.Add(new SamTag(name, SamTagType.Integer, SamTagValue.Integer(BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4)))));
                    pos += 4;
                    break;
                case 'I':
                    tags.Add(new SamTag(name, SamTagType.Integer, SamTagValue.Integer((int)BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(pos, 4)))));
                    pos += 4;
                    break;
                case 'f':
                    tags.Add(new SamTag(name, SamTagType.Float, SamTagValue.Float(Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4))))));
                    pos += 4;
                    break;
                case 'Z':
                    var strEnd = IndexOf(data, pos, 0);
                    var strVal = Encoding.UTF8.GetString(data.Slice(pos, strEnd - pos).ToArray());
                    tags.Add(new SamTag(name, SamTagType.String, SamTagValue.String(strVal)));
                    pos = strEnd + 1;
                    break;
                case 'H':
                    var hexEnd = IndexOf(data, pos, 0);
                    var hexVal = EncodeHex(data.Slice(pos, hexEnd - pos));
                    tags.Add(new SamTag(name, SamTagType.Hex, SamTagValue.Hex(hexVal)));
                    pos = hexEnd + 1;
                    break;
                case 'B':
                    var elemType = (char)data[pos];
                    pos++;
                    var count = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4));
                    pos += 4;
                    switch (elemType)
                    {
                        case 'f':
                            var floats = new float[count];
                            for (var j = 0; j < count; j++)
                            {
                                floats[j] = Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4)));
                                pos += 4;
                            }

                            tags.Add(new SamTag(name, SamTagType.ByteArray, SamTagValue.ByteArray(SamTagArray.OfFloats(floats))));
                            break;
                        default:
                            var integers = new long[count];
                            for (var j = 0; j < count; j++)
                            {
                                switch (elemType)
                                {
                                    case 'c':
                                        integers[j] = (sbyte)data[pos];
                                        pos += 1;
                                        break;
                                    case 'C':
                                        integers[j] = data[pos];
                                        pos += 1;
                                        break;
                                    case 's':
                                        integers[j] = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(pos, 2));
                                        pos += 2;
                                        break;
                                    case 'S':
                                        integers[j] = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(pos, 2));
                                        pos += 2;
                                        break;
                                    case 'i':
                                    case 'I':
                                    default:
                                        integers[j] = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4));
                                        pos += 4;
                                        break;
                                }
                            }

                            tags.Add(new SamTag(name, SamTagType.ByteArray, SamTagValue.ByteArray(SamTagArray.OfIntegers(elemType, integers))));
                            break;
                    }

                    break;
                default:
                    throw new GenomicsFormatException($"Unknown BAM aux tag type '{typeChar}' for tag '{name}'.");
            }
        }

        return tags;
    }

    /// <summary>
    /// Computes the BAM bin for a zero-based half-open region [start, end).
    /// Mirrors the <c>reg2bin</c> reference implementation from the SAM specification,
    /// whose layer offsets are `((1 &lt;&lt; 15) - 1) / 7 = 4681`, `((1 &lt;&lt; 12) - 1) / 7 = 585`,
    /// `((1 &lt;&lt; 9) - 1) / 7 = 73`, `((1 &lt;&lt; 6) - 1) / 7 = 9` and `((1 &lt;&lt; 3) - 1) / 7 = 1`.
    /// </summary>
    public static int Reg2Bin(int start, int end)
    {
        end--;
        if (start >> 14 == end >> 14)
        {
            return 4681 + (start >> 14);
        }

        if (start >> 17 == end >> 17)
        {
            return 585 + (start >> 17);
        }

        if (start >> 20 == end >> 20)
        {
            return 73 + (start >> 20);
        }

        if (start >> 23 == end >> 23)
        {
            return 9 + (start >> 23);
        }

        if (start >> 26 == end >> 26)
        {
            return 1 + (start >> 26);
        }

        return 0;
    }

    /// <summary>
    /// Computes the list of bins that may overlap a zero-based half-open region
    /// [start, end), including bin 0. Mirrors the <c>reg2bins</c> reference
    /// implementation from the SAM specification.
    /// </summary>
    /// <param name="start">The zero-based region start.</param>
    /// <param name="end">The zero-based exclusive region end.</param>
    /// <returns>The candidate bins in ascending order, always including 0.</returns>
    public static int[] Reg2Bins(int start, int end)
    {
        var result = new List<int> { 0 };
        if (start < 0)
        {
            start = 0;
        }

        if (end <= start)
        {
            end = start + 1;
        }

        end--;
        for (var k = 1 + (start >> 26); k <= 1 + (end >> 26); k++)
        {
            result.Add(k);
        }

        for (var k = 9 + (start >> 23); k <= 9 + (end >> 23); k++)
        {
            result.Add(k);
        }

        for (var k = 73 + (start >> 20); k <= 73 + (end >> 20); k++)
        {
            result.Add(k);
        }

        for (var k = 585 + (start >> 17); k <= 585 + (end >> 17); k++)
        {
            result.Add(k);
        }

        for (var k = 4681 + (start >> 14); k <= 4681 + (end >> 14); k++)
        {
            result.Add(k);
        }

        return result.ToArray();
    }

    private static int IndexOf(ReadOnlySpan<byte> data, int start, byte value)
    {
        for (var i = start; i < data.Length; i++)
        {
            if (data[i] == value)
            {
                return i;
            }
        }

        return data.Length;
    }

    private static void WriteInt16LittleEndian(System.IO.Stream stream, short value)
    {
        stream.WriteByte((byte)value);
        stream.WriteByte((byte)(value >> 8));
    }

    private static void WriteUInt16LittleEndian(System.IO.Stream stream, ushort value)
    {
        stream.WriteByte((byte)value);
        stream.WriteByte((byte)(value >> 8));
    }

    private static void WriteInt32LittleEndian(System.IO.Stream stream, int value)
    {
        stream.WriteByte((byte)value);
        stream.WriteByte((byte)(value >> 8));
        stream.WriteByte((byte)(value >> 16));
        stream.WriteByte((byte)(value >> 24));
    }

    private static void WriteFloatLittleEndian(System.IO.Stream stream, float value)
    {
        var bytes = BitConverter.GetBytes(value);
        if (BitConverter.IsLittleEndian)
        {
            stream.Write(bytes, 0, 4);
        }
        else
        {
            stream.WriteByte(bytes[3]);
            stream.WriteByte(bytes[2]);
            stream.WriteByte(bytes[1]);
            stream.WriteByte(bytes[0]);
        }
    }

    private static float Int32BitsToSingle(int value)
    {
        var bytes = BitConverter.GetBytes(value);
        return BitConverter.ToSingle(bytes, 0);
    }

    private static byte[] DecodeHex(string hex)
    {
        if (hex.Length % 2 != 0)
        {
            throw new GenomicsFormatException("A hex string must have an even number of digits.");
        }

        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)(HexCharToNibble(hex[i * 2]) << 4 | HexCharToNibble(hex[i * 2 + 1]));
        }

        return bytes;
    }

    private static string EncodeHex(ReadOnlySpan<byte> data)
    {
        var sb = new StringBuilder(data.Length * 2);
        const string hex = "0123456789ABCDEF";
        foreach (var b in data)
        {
            sb.Append(hex[(b >> 4) & 0xF]);
            sb.Append(hex[b & 0xF]);
        }

        return sb.ToString();
    }

    private static int HexCharToNibble(char c)
    {
        if (c >= '0' && c <= '9') return c - '0';
        if (c >= 'A' && c <= 'F') return c - 'A' + 10;
        if (c >= 'a' && c <= 'f') return c - 'a' + 10;
        throw new GenomicsFormatException($"Invalid hex digit '{c}'.");
    }
}
