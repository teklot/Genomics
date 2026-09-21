using System;
using System.Linq;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Genomics.Sequences;
using Xunit;

public static class SequenceArbitraries
{
    private static readonly char[] Bases = { 'A', 'C', 'G', 'T' };

    public static Arbitrary<DnaSequence> DnaSequence()
    {
        var gen = Gen.ListOf(Gen.Elements(Bases))
            .Select(bases => new DnaSequence(new string(bases.ToArray())));
        return Arb.From(gen);
    }

    public static Arbitrary<DnaPair> DnaPair()
    {
        var gen = Gen.SelectMany(
            Gen.ListOf(Gen.Elements(Bases)),
            left => Gen.Select(
                Gen.ListOf(Gen.Elements(Bases)),
                right =>
                {
                    var length = left.Count;
                    var pairBases = new char[length];
                    for (var i = 0; i < length; i++)
                    {
                        pairBases[i] = i < right.Count ? right[i] : 'A';
                    }

                    return new DnaPair(
                        new DnaSequence(new string(left.ToArray())),
                        new DnaSequence(new string(pairBases)));
                }));
        return Arb.From(gen);
    }
}

public sealed record DnaPair(DnaSequence Left, DnaSequence Right);

[Properties(Arbitrary = new[] { typeof(SequenceArbitraries) })]
public class SequenceAlgorithmPropertyTests
{
    [Property]
    public void GcContent_IsBounded(DnaSequence sequence) =>
        Assert.InRange(SequenceMetrics.GcContent(sequence), 0.0, 1.0);

    [Property]
    public void GcContent_IsAdditiveOverConcatenation(DnaSequence a, DnaSequence b)
    {
        if (a.Length + b.Length == 0)
        {
            return;
        }

        var combined = new DnaSequence(a.ToString() + b.ToString());
        var expected = (SequenceMetrics.GcContent(a) * a.Length + SequenceMetrics.GcContent(b) * b.Length) / combined.Length;
        Assert.Equal(expected, SequenceMetrics.GcContent(combined), 9);
    }

    [Property]
    public void HammingDistance_IsSymmetric(DnaPair pair) =>
        Assert.Equal(
            SequenceMetrics.HammingDistance(pair.Left, pair.Right),
            SequenceMetrics.HammingDistance(pair.Right, pair.Left));

    [Property]
    public void HammingDistance_IsZeroExactlyWhenEqual(DnaPair pair)
    {
        var equal = pair.Left == pair.Right;
        Assert.Equal(equal, SequenceMetrics.HammingDistance(pair.Left, pair.Right) == 0);
    }

    [Property]
    public void HammingDistance_AtMostSequenceLength(DnaPair pair) =>
        Assert.InRange(SequenceMetrics.HammingDistance(pair.Left, pair.Right), 0, pair.Left.Length);

    [Property]
    public void LevenshteinDistance_IsSymmetric(DnaSequence a, DnaSequence b) =>
        Assert.Equal(SequenceMetrics.LevenshteinDistance(a, b), SequenceMetrics.LevenshteinDistance(b, a));

    [Property]
    public void LevenshteinDistance_IsZeroExactlyWhenEqual(DnaSequence a, DnaSequence b)
    {
        var equal = a == b;
        Assert.Equal(equal, SequenceMetrics.LevenshteinDistance(a, b) == 0);
    }

    [Property]
    public void LevenshteinDistance_SatisfiesTriangleInequality(DnaSequence a, DnaSequence b, DnaSequence c)
    {
        var direct = SequenceMetrics.LevenshteinDistance(a, c);
        var viaB = SequenceMetrics.LevenshteinDistance(a, b) + SequenceMetrics.LevenshteinDistance(b, c);
        Assert.True(direct <= viaB, $"distance({a}->{c}) = {direct}, via b = {viaB}");
    }

    [Property]
    public void LevenshteinDistance_AtMostMaxLength(DnaSequence a, DnaSequence b) =>
        Assert.InRange(SequenceMetrics.LevenshteinDistance(a, b), 0, Math.Max(a.Length, b.Length));

    [Property]
    public void LevenshteinDistance_NoWorseThanHammingOnEqualLengths(DnaPair pair) =>
        Assert.True(
            SequenceMetrics.LevenshteinDistance(pair.Left, pair.Right) <= SequenceMetrics.HammingDistance(pair.Left, pair.Right));

    [Property]
    public void Kmers_CountMatchesWindowCount(DnaSequence sequence, int kGenerated)
    {
        var k = PositiveModulo(kGenerated, 16) + 1;
        var expected = sequence.Length >= k ? sequence.Length - k + 1 : 0;
        Assert.Equal(expected, Kmer.Kmers(sequence, k).Count());
    }

    [Property]
    public void Kmers_WindowContentMatchesSubstring(DnaSequence sequence, int kGenerated)
    {
        var k = PositiveModulo(kGenerated, 16) + 1;
        var text = sequence.ToString();
        if (sequence.Length < k)
        {
            Assert.Empty(Kmer.Kmers(sequence, k));
            return;
        }

        var index = 0;
        foreach (var kmer in Kmer.Kmers(sequence, k))
        {
            Assert.Equal(text.Substring(index, k), kmer.ToString());
            index++;
        }
    }

    [Property]
    public void Composition_TotalMatchesWindowCount(DnaSequence sequence, int kGenerated)
    {
        var k = PositiveModulo(kGenerated, 16) + 1;
        var expected = sequence.Length >= k ? sequence.Length - k + 1 : 0;
        Assert.Equal(expected, KmerComposition.From(sequence, k).Total);
    }

    [Property]
    public void Composition_FrequencyIsCanonicalInvariant(DnaSequence sequence, int kGenerated)
    {
        var k = PositiveModulo(kGenerated, 16) + 1;
        var composition = KmerComposition.From(sequence, k);
        foreach (var kmer in Kmer.Kmers(sequence, k))
        {
            Assert.Equal(composition.Frequency(kmer), composition.Frequency(kmer.ReverseComplement()));
        }
    }

    [Property]
    public void Occurrences_MatchAndCountAgree(DnaSequence sequence, DnaSequence motif)
    {
        var text = sequence.ToString();
        var pattern = motif.ToString();
        var count = 0;
        var previous = -1;
        foreach (var start in MotifSearch.FindOccurrences(sequence, motif))
        {
            Assert.Equal(pattern, text.Substring(start, pattern.Length));
            Assert.True(start > previous);
            previous = start;
            count++;
        }

        Assert.Equal(count, MotifSearch.CountOccurrences(sequence, motif));
    }

    private static int PositiveModulo(int value, int modulus) => ((value % modulus) + modulus) % modulus;
}