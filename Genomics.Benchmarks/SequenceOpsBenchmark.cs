using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.Sequences;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for core sequence operations over a
/// chromosome-scale DNA sequence: construction, indexing, reverse
/// complement, transcription, translation, and substring search.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class SequenceOpsBenchmark
{
    private DnaSequence _sequence = null!;
    private string _text = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var builder = new StringBuilder();
        for (var i = 0; i < 125_000; i++)
        {
            builder.Append("ACGT");
        }

        _text = builder.ToString();
        _sequence = new DnaSequence(_text);
    }

    [Benchmark]
    public DnaSequence ConstructFromString() => new(_text);

    [Benchmark]
    public uint IndexAccess() => (uint)_sequence[1_000].Value;

    [Benchmark]
    public DnaSequence ReverseComplement() => _sequence.ReverseComplement();

    [Benchmark]
    public RnaSequence Transcribe() => _sequence.Transcribe();

    [Benchmark]
    public ProteinSequence Translate() => _sequence.Translate();

    [Benchmark]
    public bool ContainsLongMotif() => _sequence.Contains(new DnaSequence("ACGTACGTACGTACGT"));

    [Benchmark]
    public bool ContainsShortMotif() => _sequence.Contains("GATTACA");
}