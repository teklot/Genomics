using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.Sequences;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for the v1.2 pairwise aligner: optimal global
/// (Needleman–Wunsch), optimal local (Smith–Waterman), and seeded local
/// alignment over query/reference pairs of increasing length, plus a 200-base
/// read against a 4 kb reference, all under the default affine scoring scheme.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class PairwiseAlignmentBenchmark
{
    private DnaSequence _query100 = null!;
    private DnaSequence _reference100 = null!;
    private DnaSequence _query1000 = null!;
    private DnaSequence _reference1000 = null!;
    private DnaSequence _query4000 = null!;
    private DnaSequence _reference4000 = null!;
    private DnaSequence _read200 = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        (_query100, _reference100) = BuildPair(100);
        (_query1000, _reference1000) = BuildPair(1_000);
        (_query4000, _reference4000) = BuildPair(4_000);
        _read200 = BuildRead(_reference4000, 200, 1_234);
    }

    [Benchmark]
    public PairwiseAlignment Global_100() => PairwiseAligner.Global(_query100, _reference100);

    [Benchmark]
    public PairwiseAlignment Global_1000() => PairwiseAligner.Global(_query1000, _reference1000);

    [Benchmark]
    public PairwiseAlignment Global_4000() => PairwiseAligner.Global(_query4000, _reference4000);

    [Benchmark]
    public PairwiseAlignment Local_100() => PairwiseAligner.Local(_query100, _reference100);

    [Benchmark]
    public PairwiseAlignment Local_1000() => PairwiseAligner.Local(_query1000, _reference1000);

    [Benchmark]
    public PairwiseAlignment Local_4000() => PairwiseAligner.Local(_query4000, _reference4000);

    [Benchmark]
    public PairwiseAlignment SeedAndExtend_100() => PairwiseAligner.SeedAndExtend(_query100, _reference100);

    [Benchmark]
    public PairwiseAlignment SeedAndExtend_1000() => PairwiseAligner.SeedAndExtend(_query1000, _reference1000);

    [Benchmark]
    public PairwiseAlignment SeedAndExtend_4000() => PairwiseAligner.SeedAndExtend(_query4000, _reference4000);

    [Benchmark]
    public PairwiseAlignment Local_Read200() => PairwiseAligner.Local(_read200, _reference4000);

    [Benchmark]
    public PairwiseAlignment SeedAndExtend_Read200() => PairwiseAligner.SeedAndExtend(_read200, _reference4000);

    private static DnaSequence BuildRead(DnaSequence reference, int length, int start)
    {
        var read = reference.ToString().Substring(start, length).ToCharArray();
        for (var i = 0; i < read.Length; i += 25)
        {
            read[i] = read[i] == 'A' ? 'C' : 'A';
        }

        return new DnaSequence(new string(read));
    }

    private static (DnaSequence Query, DnaSequence Reference) BuildPair(int length)
    {
        var query = new char[length];
        var reference = new char[length];
        var state = 20260930u;
        for (var i = 0; i < length; i++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            var basis = "ACGT"[(int)(state & 3)];
            query[i] = basis;
            reference[i] = i % 20 == 0 ? basis == 'A' ? 'C' : 'A' : basis;
        }

        return (new DnaSequence(new string(query)), new DnaSequence(new string(reference)));
    }
}
