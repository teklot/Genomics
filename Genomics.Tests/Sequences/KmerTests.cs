using System.Linq;
using Genomics;
using Genomics.Sequences;
using Xunit;

public class KmerTests
{
    [Fact]
    public void From_RoundTripsToString() =>
        Assert.Equal("ACGTCGA", Kmer.From(new DnaSequence("ACGTCGA")).ToString());

    [Fact]
    public void From_TracksK() =>
        Assert.Equal(7, Kmer.From(new DnaSequence("ACGTCGA")).K);

    [Fact]
    public void From_EmptySequenceThrows() =>
        Assert.Throws<GenomicsValidationException>(() => Kmer.From(new DnaSequence("")));

    [Fact]
    public void From_SequenceTooLongThrows() =>
        Assert.Throws<GenomicsValidationException>(() => Kmer.From(new DnaSequence(new string('A', Kmer.MaxK + 1))));

    [Fact]
    public void From_MaxKIsSupported() =>
        Assert.Equal(Kmer.MaxK, Kmer.From(new DnaSequence(new string('A', Kmer.MaxK))).K);

    [Fact]
    public void From_AmbiguousSpanThrows() =>
        Assert.Throws<GenomicsValidationException>(() =>
            Kmer.From(new[] { Nucleotide.A, Nucleotide.N }));

    [Fact]
    public void Equality_IsContentBased() =>
        Assert.Equal(Kmer.From(new DnaSequence("AT")), Kmer.From(new DnaSequence("AT")));

    [Fact]
    public void Equality_DoesNotCollapseDifferentK() =>
        Assert.NotEqual(Kmer.From(new DnaSequence("AA")), Kmer.From(new DnaSequence("AAAA")));

    [Fact]
    public void ReverseComplement_AreComplemented() =>
        Assert.Equal("TT", Kmer.From(new DnaSequence("AA")).ReverseComplement().ToString());

    [Fact]
    public void ReverseComplement_IsInvolution() =>
        Assert.Equal(
            Kmer.From(new DnaSequence("GATTACA")),
            Kmer.From(new DnaSequence("GATTACA")).ReverseComplement().ReverseComplement());

    [Fact]
    public void ReverseComplement_SelfComplementaryKmers() =>
        Assert.Equal("ACGT", Kmer.From(new DnaSequence("ACGT")).ReverseComplement().ToString());

    [Fact]
    public void Canonical_IsTheSmallerOrientation() =>
        Assert.Equal("AACG", Kmer.From(new DnaSequence("CGTT")).Canonical.ToString());

    [Fact]
    public void Canonical_AlreadyCanonicalIsItself() =>
        Assert.Equal("AACG", Kmer.From(new DnaSequence("AACG")).Canonical.ToString());

    [Fact]
    public void IsCanonical_DistinguishesOrientations()
    {
        Assert.True(Kmer.From(new DnaSequence("AACG")).IsCanonical);
        Assert.False(Kmer.From(new DnaSequence("CGTT")).IsCanonical);
    }

    [Fact]
    public void Kmers_EnumeratesOverlappingWindows()
    {
        var windows = Kmer.Kmers(new DnaSequence("ACGTACGT"), 3).Select(k => k.ToString()).ToList();
        Assert.Equal(new[] { "ACG", "CGT", "GTA", "TAC", "ACG", "CGT" }, windows);
    }

    [Fact]
    public void Kmers_YieldsWindowCountForKWithinLength() =>
        Assert.Equal(7, Kmer.Kmers(new DnaSequence("ACGTACGTAC"), 4).Count());

    [Fact]
    public void Kmers_EmptyWhenKExceedsLength() =>
        Assert.Empty(Kmer.Kmers(new DnaSequence("AC"), 5));

    [Fact]
    public void Kmers_InvalidKThrows()
    {
        Assert.Throws<GenomicsValidationException>(() => Kmer.Kmers(new DnaSequence("ACGT"), 0).ToList());
        Assert.Throws<GenomicsValidationException>(() => Kmer.Kmers(new DnaSequence("ACGT"), Kmer.MaxK + 1).ToList());
    }

    [Fact]
    public void Composition_CountsRepeatedWindows()
    {
        var composition = KmerComposition.From(new DnaSequence("AAAA"), 2);
        Assert.Equal(3, composition.Total);
        Assert.Equal(1, composition.Count);
        Assert.Equal(3, composition.Frequency(Kmer.From(new DnaSequence("AA"))));
        Assert.True(composition.Contains(Kmer.From(new DnaSequence("AA"))));
    }

    [Fact]
    public void Composition_FoldsReverseComplements()
    {
        var composition = KmerComposition.From(new DnaSequence("ATAT"), 2);
        Assert.Equal(3, composition.Total);
        Assert.Equal(2, composition.Count);
        Assert.Equal(2, composition.Frequency(Kmer.From(new DnaSequence("AT"))));
        Assert.Equal(1, composition.Frequency(Kmer.From(new DnaSequence("TA"))));
    }

    [Fact]
    public void Composition_EmptyWhenKExceedsLength()
    {
        var composition = KmerComposition.From(new DnaSequence("AC"), 4);
        Assert.Equal(0, composition.Total);
        Assert.Equal(0, composition.Count);
    }
}