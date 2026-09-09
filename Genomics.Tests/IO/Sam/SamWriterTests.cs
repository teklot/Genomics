using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Genomics.IO.Sam;
using Xunit;

public class SamWriterTests
{
    [Fact]
    public async Task WriteHeaderAsyncProducesCanonicalHeader()
    {
        var stream = new MemoryStream();
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        await SamWriter.WriteHeaderAsync(stream, header, TestContext.Current.CancellationToken);

        Assert.Equal(SamTestData.StandardHeader, Encoding.UTF8.GetString(stream.ToArray()));
    }

    [Fact]
    public async Task WritesHeaderAndRecordsCanonically()
    {
        var stream = new MemoryStream();
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);

        await SamWriter.WriteAsync(stream, header, records, TestContext.Current.CancellationToken);

        Assert.Equal(SamTestData.StandardSam, Encoding.UTF8.GetString(stream.ToArray()));
    }

    [Fact]
    public async Task WritesAsynchronousSequence()
    {
        var stream = new MemoryStream();
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);

        await SamWriter.WriteAsync(stream, header, ToAsync(records), TestContext.Current.CancellationToken);

        Assert.Equal(SamTestData.StandardSam, Encoding.UTF8.GetString(stream.ToArray()));
    }

    [Fact]
    public async Task WritesEmptyHeader()
    {
        var stream = new MemoryStream();

        await SamWriter.WriteHeaderAsync(stream, SamHeader.Empty, TestContext.Current.CancellationToken);

        Assert.Equal("", Encoding.UTF8.GetString(stream.ToArray()));
    }

    [Fact]
    public async Task WriteMethodsRequireNonNullArguments()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await SamWriter.WriteHeaderAsync(null!, SamHeader.Empty, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await SamWriter.WriteHeaderAsync(new MemoryStream(), null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await SamWriter.WriteAsync(null!, SamHeader.Empty, Array.Empty<SamRecord>(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await SamWriter.WriteAsync(new MemoryStream(), null!, Array.Empty<SamRecord>(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await SamWriter.WriteAsync(new MemoryStream(), SamHeader.Empty, (IEnumerable<SamRecord>)null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await SamWriter.WriteAsync(new MemoryStream(), SamHeader.Empty, (IAsyncEnumerable<SamRecord>)null!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RoundTripsWrittenStreamWithReader()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);
        var stream = new MemoryStream();

        await SamWriter.WriteAsync(stream, header, records, TestContext.Current.CancellationToken);
        stream.Position = 0;

        var reparsedHeader = await SamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var reparsed = await SamTestData.ReadAllAsync(Encoding.UTF8.GetString(stream.ToArray()), TestContext.Current.CancellationToken);

        Assert.Equal(header, reparsedHeader);
        Assert.Equal(records, reparsed);
    }

    private static async IAsyncEnumerable<SamRecord> ToAsync(IEnumerable<SamRecord> records)
    {
        foreach (var record in records)
        {
            await Task.Yield();
            yield return record;
        }
    }
}