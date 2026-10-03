using Genomics.Sequences;

namespace Genomics.Console;

internal sealed class AlignScenario : Scenario
{
    public override string Name => "align";

    public override string Title => "Pairwise alignment";

    public override string Summary => "Global, local, and seeded alignment with affine gaps and CIGAR output (v1.2).";

    protected override Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "PairwiseAligner.Global(query, reference);",
            "PairwiseAligner.Local(query, reference);",
            "PairwiseAligner.SeedAndExtend(query, reference);",
            "alignment.Score; alignment.Cigar; alignment.Identity;");

        var exact = PairwiseAligner.Global(new DnaSequence("ACGT"), new DnaSequence("ACGT"));
        output.Detail($"Global(\"ACGT\", \"ACGT\") -> {exact.Cigar}, score {exact.Score}");
        checks.Add(exact.Score == 4 && exact.Cigar == "4M", "an exact global alignment is a single match run scoring 4");
        checks.Add(exact.Identity == 1.0, "an exact global alignment has identity 1.0");

        var gapped = PairwiseAligner.Global(new DnaSequence("AC"), new DnaSequence("ACG"));
        output.Detail($"Global(\"AC\", \"ACG\") -> {gapped.Cigar}, score {gapped.Score}");
        output.Detail($"  query     {gapped.QueryAligned}");
        output.Detail($"  reference {gapped.ReferenceAligned}");
        checks.Add(gapped.Score == -5 && gapped.Cigar == "2M1D", "a surplus reference base becomes one deletion charged by the affine gap");

        var surplus = PairwiseAligner.Global(new DnaSequence("AAAA"), new DnaSequence("AA"));
        checks.Add(surplus.Score == 2 - (5 + (2 * 2)), "two surplus query bases cost one open plus two extensions");

        var local = PairwiseAligner.Local(new DnaSequence("AAAA"), new DnaSequence("TTAAAA"));
        checks.Add(local.Score == 4 && local.Cigar == "4M", "a local alignment scores the best matching segment");
        checks.Add(local.QueryStart == 0 && local.ReferenceStart == 2, "a local alignment skips the unaligned flanks");

        var nothing = PairwiseAligner.Local(new DnaSequence("AAAA"), new DnaSequence("TTTT"));
        checks.Add(nothing.IsEmpty && nothing.Score == 0, "a local alignment stays empty when nothing scores above zero");

        var linear = new PairwiseAlignmentOptions(matchScore: 0, mismatchPenalty: 1, gapOpenPenalty: 0, gapExtendPenalty: 1);
        var query = new DnaSequence("GATTACA");
        var reference = new DnaSequence("GCATGCT");
        var levenshtein = SequenceMetrics.LevenshteinDistance(query, reference);
        checks.Add(
            PairwiseAligner.Global(query, reference, linear).Score == -levenshtein,
            "linear-gap global alignment reproduces the v1.1 Levenshtein distance");

        var chr1 = new DnaSequence(context.Data.Chr1Sequence);
        var read = chr1.Slice(200, 120);
        var seeded = PairwiseAligner.SeedAndExtend(read, chr1);
        output.Detail($"SeedAndExtend(read, chr1) -> {seeded.Cigar}, score {seeded.Score} at chr1:{seeded.ReferenceStart}");
        checks.Add(
            seeded.Strategy == PairwiseAlignmentStrategy.SeedAndExtend,
            "a 120-base read takes the seeded path instead of the full fallback");
        checks.Add(
            seeded.Score == PairwiseAligner.Local(read, chr1).Score && seeded.Score == 120,
            "the seeded alignment matches the optimal local score for the planted read");
        checks.Add(
            seeded.QueryStart == 0 && seeded.ReferenceStart == 200 && seeded.ReferenceEnd == 320,
            "the seeded alignment reports the planted coordinates");

        return Task.CompletedTask;
    }
}
