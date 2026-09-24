using System.IO.Compression;
using System.Text;
using Genomics.IO.Bam;
using Genomics.IO.Bam.Indexing;
using Genomics.IO.Fasta;
using Genomics.IO.Fastq;
using Genomics.IO.Sam;

namespace Genomics.Console;

internal static class SyntheticData
{
    private static readonly char[] DnaAlphabet = { 'A', 'C', 'G', 'T' };

    public static async Task<DemoData> CreateAsync(string workDirectory, int seed, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(workDirectory);

        var random = new Random(seed);
        var chr1 = RandomDna(random, 1000);
        var chr2 = RandomDna(random, 500);

        var referencePath = Path.Combine(workDirectory, "reference.fa");
        await WriteReferenceAsync(referencePath, chr1, chr2, cancellationToken);

        var reads = BuildReads(random, count: 24, length: 40);
        var readsPath = Path.Combine(workDirectory, "reads.fastq");
        await WriteReadsAsync(readsPath, reads, gzip: false, cancellationToken);
        var readsGzipPath = Path.Combine(workDirectory, "reads.fastq.gz");
        await WriteReadsAsync(readsGzipPath, reads, gzip: true, cancellationToken);

        var variantsPath = Path.Combine(workDirectory, "variants.vcf");
        var variantCount = await WriteVariantsAsync(variantsPath, chr1, cancellationToken);

        var samPath = Path.Combine(workDirectory, "alignments.sam");
        var alignmentCount = await WriteAlignmentsAsync(samPath, random, cancellationToken);

        var bamPath = Path.Combine(workDirectory, "alignments.bam");
        await WriteBamAsync(samPath, bamPath, cancellationToken);

        return new DemoData
        {
            WorkDirectory = workDirectory,
            ReferencePath = referencePath,
            ReadsPath = readsPath,
            ReadsGzipPath = readsGzipPath,
            VariantsPath = variantsPath,
            SamPath = samPath,
            BamPath = bamPath,
            BaiPath = BamIndexFile.GetIndexPath(bamPath),
            Chr1Name = "chr1",
            Chr2Name = "chr2",
            Chr1Length = chr1.Length,
            Chr2Length = chr2.Length,
            Chr1Sequence = chr1,
            Chr2Sequence = chr2,
            Reads = reads,
            VariantCount = variantCount,
            AlignmentCount = alignmentCount,
            RegionReference = "chr1",
            RegionStart = 150,
            RegionEnd = 250,
            ExpectedRegionRead = "read2",
        };
    }

    private static string RandomDna(Random random, int length)
    {
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = DnaAlphabet[random.Next(DnaAlphabet.Length)];
        }

        return new string(chars);
    }

    private static List<ReadSpec> BuildReads(Random random, int count, int length)
    {
        var reads = new List<ReadSpec>(count);
        for (var i = 0; i < count; i++)
        {
            var sequence = RandomDna(random, length);
            var qualityChar = (char)(33 + random.Next(2, 41));
            reads.Add(new ReadSpec($"read{i + 1:D2}", sequence, new string(qualityChar, length)));
        }

        return reads;
    }

    private static async Task WriteReferenceAsync(string path, string chr1, string chr2, CancellationToken cancellationToken)
    {
        await using var stream = File.Create(path);
        await FastaWriter.WriteAsync(stream, new FastaRecord(new FastaHeader("chr1", "synthetic chromosome 1"), chr1), 80, cancellationToken);
        await FastaWriter.WriteAsync(stream, new FastaRecord(new FastaHeader("chr2", "synthetic chromosome 2"), chr2), 80, cancellationToken);
    }

    private static async Task WriteReadsAsync(string path, IReadOnlyList<ReadSpec> reads, bool gzip, CancellationToken cancellationToken)
    {
        await using var file = File.Create(path);
        if (gzip)
        {
            await using var compressed = new GZipStream(file, CompressionLevel.SmallestSize);
            await FastqWriter.WriteAllAsync(compressed, ToFastqRecords(reads), cancellationToken);
        }
        else
        {
            await FastqWriter.WriteAllAsync(file, ToFastqRecords(reads), cancellationToken);
        }
    }

    private static async IAsyncEnumerable<FastqRecord> ToFastqRecords(IReadOnlyList<ReadSpec> reads)
    {
        foreach (var read in reads)
        {
            yield return new FastqRecord(read.Name, read.Sequence, read.Quality);
        }

        await Task.CompletedTask;
    }

    private static async Task<int> WriteVariantsAsync(string path, string chr1, CancellationToken cancellationToken)
    {
        var positions = new[] { 100, 250, 400, 700 };
        var builder = new StringBuilder();
        builder.Append("##fileformat=VCFv4.2\n");
        builder.Append("##contig=<ID=chr1,length=1000>\n");
        builder.Append("##INFO=<ID=DP,Number=1,Type=Integer,Description=\"Total depth\">\n");
        builder.Append("##FORMAT=<ID=GT,Number=1,Type=String,Description=\"Genotype\">\n");
        builder.Append("#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\tFORMAT\tSAMPLE1\tSAMPLE2\n");

        for (var i = 0; i < positions.Length; i++)
        {
            var position = positions[i];
            var reference = chr1[position - 1];
            var alternate = reference == 'A' ? 'T' : 'A';
            var first = i % 2 == 0 ? "0/1" : "1/1";
            var second = i % 3 == 0 ? "0/0" : "0/1";
            builder.Append($"chr1\t{position}\t.\t{reference}\t{alternate}\t{50 + i}\tPASS\tDP={10 + i}\tGT\t{first}\t{second}\n");
        }

        await File.WriteAllTextAsync(path, builder.ToString(), cancellationToken);
        return positions.Length;
    }

    private static async Task<int> WriteAlignmentsAsync(string path, Random random, CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        builder.Append("@HD\tVN:1.6\tSO:coordinate\n");
        builder.Append("@SQ\tSN:chr1\tLN:1000\n");
        builder.Append("@SQ\tSN:chr2\tLN:500\n");
        builder.Append("@RG\tID:rg1\tSM:sample1\n");

        var specs = new (string Name, int Flag, string RName, int Pos, string Tag)[]
        {
            ("read1", 0, "chr1", 100, "NM:i:0"),
            ("read2", 16, "chr1", 200, "NM:i:1"),
            ("read3", 0, "chr1", 300, "NM:i:0"),
            ("read4", 0, "chr2", 50, "NM:i:0"),
        };

        foreach (var spec in specs)
        {
            var sequence = RandomDna(random, 40);
            var quality = new string('I', 40);
            builder.Append($"{spec.Name}\t{spec.Flag}\t{spec.RName}\t{spec.Pos}\t60\t40M\t*\t0\t0\t{sequence}\t{quality}\t{spec.Tag}\n");
        }

        await File.WriteAllTextAsync(path, builder.ToString(), cancellationToken);
        return specs.Length;
    }

    private static async Task WriteBamAsync(string samPath, string bamPath, CancellationToken cancellationToken)
    {
        SamHeader samHeader;
        await using (var samStream = File.OpenRead(samPath))
        {
            samHeader = await SamReader.ReadHeaderAsync(samStream, cancellationToken);
        }

        var records = new List<SamRecord>();
        await foreach (var record in SamReader.OpenAsync(samPath, cancellationToken))
        {
            records.Add(record);
        }

        var references = new List<ReferenceSequence>(samHeader.Sequences.Count);
        foreach (var sequence in samHeader.Sequences)
        {
            references.Add(new ReferenceSequence(sequence.Name, (int)sequence.Length));
        }

        var bamHeader = new BamHeader(samHeader, references);
        await using (var bamStream = File.Create(bamPath))
        {
            await BamWriter.WriteAsync(bamStream, bamHeader, records, cancellationToken);
        }

        await using var readStream = File.OpenRead(bamPath);
        var index = await BamIndexBuilder.BuildAsync(readStream, bamHeader, cancellationToken);
        await BamIndexFile.WriteAsync(bamPath, index, cancellationToken);
    }
}
