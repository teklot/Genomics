using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Bam;
using Genomics.IO.Sam;
using Xunit;

public class BamRecordCodecTests
{
    [Theory]
    [InlineData("READ01\t99\tchr1\t10000\t60\t10M\t=\t10200\t200\tACGTACGTAC\tIIIIIIIIII\tNM:i:0\tRG:Z:sample1")]
    [InlineData("READ02\t4\t*\t0\t0\t*\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII")]
    [InlineData("READ03\t73\tchr1\t15000\t0\t10M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\tNM:i:3")]
    [InlineData("READ04\t256\tchr1\t20000\t30\t10M\t=\t0\t0\tACGTACGTAC\tIIIIIIIIII\tAS:f:3.5")]
    [InlineData("READ05\t2064\tchr1\t30000\t20\t5S5M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\tSA:Z:chr1,31000,+,5M,0,0")]
    [InlineData("READ06\t0\tchr2\t50000\t60\t10M10N10M\t*\t0\t0\tACGTACGTACGTACGTACGT\tIIIIIIIIIIIIIIIIIIII")]
    [InlineData("READ07\t4\t*\t0\t0\t*\t*\t0\t0\t*\t*")]
    [InlineData("READ08\t0\tchr1\t40000\t60\t10M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\tNM:i:0\tYY:A:R\tZZ:B:c,1,2,-3\tWW:B:i,10,20\tVV:B:f,1.5,2.5\tXX:H:0A1B")]
    public async Task EncodesDecodesSingleRecord(string samLine)
    {
        var records = await SamTestData.ReadAllAsync(samLine + "\n", TestContext.Current.CancellationToken);
        var record = records[0];

        var sequences = new List<ReferenceSequence>
        {
            new("chr1", 249250621),
            new("chr2", 243199373),
        };
        var refMap = new ReferenceNameMap(sequences);

        var encoded = BamRecordCodec.Encode(record, refMap);
        var decoded = BamRecordCodec.Decode(encoded.AsSpan(4), refMap);

        Assert.Equal(record.QName, decoded.QName);
        Assert.Equal(record.Flag, decoded.Flag);
        Assert.Equal(record.RName, decoded.RName);
        Assert.Equal(record.Pos, decoded.Pos);
        Assert.Equal(record.MapQ, decoded.MapQ);
        Assert.Equal(record.RNext, decoded.RNext);
        Assert.Equal(record.PNext, decoded.PNext);
        Assert.Equal(record.TLen, decoded.TLen);
        Assert.Equal(record.Sequence, decoded.Sequence);
        Assert.Equal(record.Tags.Count, decoded.Tags.Count);
    }

    [Fact]
    public void SequencePackUnpackAllBases()
    {
        var bases = "ACMGRSVTWYHKDBN";
        var packed = BamEncoding.PackSequence(bases);
        var unpacked = BamEncoding.UnpackSequence(packed, bases.Length);
        Assert.Equal(bases, unpacked);
    }

    [Fact]
    public void SequencePackUnpackOddLength()
    {
        var seq = "ACGTN";
        var packed = BamEncoding.PackSequence(seq);
        var unpacked = BamEncoding.UnpackSequence(packed, seq.Length);
        Assert.Equal(seq, unpacked);
    }

    [Fact]
    public void CigarRoundTripsAllOperationTypes()
    {
        var cigarText = "10M3I5D15N8S7H2P9=4X";
        var cigar = Cigar.Parse(cigarText);
        var encoded = BamEncoding.EncodeCigar(cigar);
        var decoded = BamEncoding.DecodeCigar(encoded);

        Assert.NotNull(decoded);
        var decodedCigar = decoded!;
        Assert.Equal(cigar.Count, decodedCigar.Count);
        for (var i = 0; i < cigar.Count; i++)
        {
            Assert.Equal(cigar[i].Operation, decodedCigar[i].Operation);
            Assert.Equal(cigar[i].Length, decodedCigar[i].Length);
        }
    }

    [Fact]
    public void TagsRoundTripAllValueTypes()
    {
        var tags = new List<SamTag>
        {
            new("NM", SamTagType.Integer, SamTagValue.Integer(42)),
            new("RG", SamTagType.String, SamTagValue.String("sample1")),
            new("AS", SamTagType.Float, SamTagValue.Float(3.5f)),
            new("YY", SamTagType.Character, SamTagValue.Character('R')),
            new("XX", SamTagType.Hex, SamTagValue.Hex("0A1B")),
            new("ZZ", SamTagType.ByteArray, SamTagValue.ByteArray(SamTagArray.OfIntegers('c', new long[] { 1, 2, -3 }))),
        };

        var encoded = BamEncoding.EncodeAuxTags(tags);
        var decoded = BamEncoding.DecodeAuxTags(encoded);

        Assert.Equal(tags.Count, decoded.Count);
        for (var i = 0; i < tags.Count; i++)
        {
            Assert.Equal(tags[i].Name, decoded[i].Name);
            Assert.Equal(tags[i].Type, decoded[i].Type);
        }
    }

    [Theory]
    [InlineData(0, 1, 4681)]
    [InlineData(0, 100, 4681)]
    [InlineData(100000, 101000, 4687)]
    [InlineData(16384, 16385, 4682)]
    [InlineData(0, 500000, 73)]
    [InlineData(140000, 200000, 586)]
    [InlineData(0, 5000000, 9)]
    [InlineData(0, 50000000, 1)]
    [InlineData(1 << 26, (1 << 26) + 1, 8777)]
    [InlineData(0, 1 << 27, 0)]
    public void Reg2BinMatchesSpecVectors(int start, int end, int expected)
    {
        var bin = BamEncoding.Reg2Bin(start, end);
        Assert.Equal(expected, bin);
    }
}
