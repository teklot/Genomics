using Genomics.Sequences;

namespace Genomics.Console;

internal sealed class AlgorithmsScenario : Scenario
{
    public override string Name => "algorithms";

    public override string Title => "Sequence algorithms";

    public override string Summary => "GC content, edit distances, packed k-mers, and exact motif search (v1.1).";

    protected override Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "SequenceMetrics.GcContent(sequence);",
            "SequenceMetrics.HammingDistance(a, b);",
            "SequenceMetrics.LevenshteinDistance(a, b);",
            "foreach (var kmer in Kmer.Kmers(sequence, 21)) { ... }",
            "MotifSearch.CountOccurrences(sequence, motif);");

        var gc = SequenceMetrics.GcContent(new DnaSequence("ATGC"));
        output.Detail($"GcContent(\"ATGC\") = {gc}");
        checks.Add(gc == 0.5, "GC content of ATGC is 0.5");
        checks.Add(SequenceMetrics.GcContent(new DnaSequence("GGCC")) == 1.0, "GC content of GGCC is 1.0");
        checks.Add(SequenceMetrics.GcContent(new DnaSequence(string.Empty)) == 0.0, "GC content of an empty sequence is 0");

        checks.Add(SequenceMetrics.HammingDistance(new DnaSequence("ATGCATGC"), new DnaSequence("ATGCATCC")) == 1, "Hamming distance counts differing positions");
        checks.Add(SequenceMetrics.LevenshteinDistance(new DnaSequence("GATTACA"), new DnaSequence("GATACA")) == 1, "Levenshtein distance counts a single deletion");
        checks.Add(SequenceMetrics.LevenshteinDistance(new DnaSequence("ACGT"), new DnaSequence("ACGTA")) == 1, "Levenshtein distance counts a single insertion");

        var packed = Kmer.From(new DnaSequence("ACGT"));
        output.Detail($"Kmer.From(\"ACGT\").Packed = 0b{Convert.ToString((long)packed.Packed, 2).PadLeft(8, '0')}");
        checks.Add(packed.Packed == 0b00011011UL, "ACGT packs to 0b00011011 (A=00, C=01, G=10, T=11)");
        checks.Add(packed.ReverseComplement() == packed, "ACGT is its own reverse complement");
        checks.Add(Kmer.From(new DnaSequence("CGTT")).Canonical == Kmer.From(new DnaSequence("AACG")), "the canonical form of CGTT is AACG");

        var windowCount = Kmer.Kmers(new DnaSequence("ACGATACGT"), 3).Count();
        checks.Add(windowCount == 7, "a 9-base sequence has 7 windows of length 3");
        checks.Add(KmerComposition.From(new DnaSequence("ACGATACGT"), 3).Total == 7, "the composition covers every window");

        var occurrences = MotifSearch.FindOccurrences(new DnaSequence("AAAAA"), new DnaSequence("AAA")).ToArray();
        output.Detail($"FindOccurrences(\"AAAAA\", \"AAA\") = [{string.Join(", ", occurrences)}]");
        checks.Add(occurrences.SequenceEqual(new[] { 0, 1, 2 }), "AAA occurs at 0, 1, and 2 (overlapping)");
        checks.Add(MotifSearch.CountOccurrences(new DnaSequence("AAAAA"), new DnaSequence("AAA")) == 3, "overlapping occurrences are counted separately");

        var chromosome = new DnaSequence(context.Data.Chr1Sequence);
        var naive = NaiveGc(context.Data.Chr1Sequence);
        output.Detail($"GC content of chr1 = {SequenceMetrics.GcContent(chromosome):P2}");
        checks.Add(Math.Abs(SequenceMetrics.GcContent(chromosome) - naive) < 1e-12, "GC content matches an independent count over the synthetic chromosome");

        return Task.CompletedTask;
    }

    private static double NaiveGc(string sequence)
    {
        if (sequence.Length == 0)
        {
            return 0d;
        }

        var gc = 0;
        foreach (var symbol in sequence)
        {
            if (symbol == 'G' || symbol == 'C')
            {
                gc++;
            }
        }

        return gc / (double)sequence.Length;
    }
}
