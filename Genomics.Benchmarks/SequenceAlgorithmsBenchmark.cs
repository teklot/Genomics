using System.Linq;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.Sequences;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for the v1.1 sequence algorithms: GC content,
/// Hamming and Levenshtein distances, k-mer iteration and composition, and
/// exact motif search over a chromosome-scale DNA sequence.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class SequenceAlgorithmsBenchmark
{
    private DnaSequence _chromosome = null!;
    private DnaSequence _left = null!;
    private DnaSequence _right = null!;
    private DnaSequence _motif = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var builder = new StringBuilder();
        for (var i = 0; i < 125_000; i++)
        {
            builder.Append("ACGT");
        }

        var text = builder.ToString();
        var length = text.Length;
        _chromosome = new DnaSequence(text);
        _left = new DnaSequence(text.Substring(0, 2_000));
        _right = new DnaSequence(text.Substring(length - 2_000, 2_000));
        _motif = new DnaSequence("ACGTACGTACGT");
    }

    [Benchmark]
    public double GcContent() => SequenceMetrics.GcContent(_chromosome);

    [Benchmark]
    public int HammingDistance() => SequenceMetrics.HammingDistance(_left, _right);

    [Benchmark]
    public int LevenshteinDistance() => SequenceMetrics.LevenshteinDistance(_left, _right);

    [Benchmark]
    public long Kmers_Compose16() => KmerComposition.From(_chromosome, 16).Total;

    [Benchmark]
    public long Kmers_Count31() => Kmer.Kmers(_chromosome, 31).LongCount();

    [Benchmark]
    public int MotifSearch_Count() => MotifSearch.CountOccurrences(_chromosome, _motif);
}