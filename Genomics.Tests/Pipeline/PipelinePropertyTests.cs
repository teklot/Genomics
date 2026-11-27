using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Genomics.Pipeline;
using Xunit;

public class PipelinePropertyTests
{
    [Property]
    public void ComposedPipeline_MatchesSequentialFunctions(int[] values)
    {
        var options = new PipelineExecutionOptions(values.Length % 4 + 1);
        var pipeline = new Pipeline<int, int>(new TestSelectStage<int, int>(value => value + 1), options)
            .Then(new TestSelectStage<int, int>(value => value * 3));

        var expected = values.Select(value => (value + 1) * 3).ToArray();

        Assert.Equal(expected, Collect(pipeline, values));
    }

    [Property]
    public void FilterStage_KeepsExactlyMatchingItems(int[] values)
    {
        var pipeline = new Pipeline<int, int>(new TestWhereStage<int>(value => value % 2 == 0));

        Assert.Equal(values.Where(value => value % 2 == 0), Collect(pipeline, values));
    }

    [Property]
    public void ProcessedCount_MatchesOutputCountForPassThrough(int[] values)
    {
        var context = new PipelineContext();
        var pipeline = new Pipeline<int, int>(new TestSelectStage<int, int>(value => value));

        var results = Collect(pipeline, values, context);

        Assert.Equal(results.Length, context.Result!.ProcessedCount);
        Assert.True(context.Result.Succeeded);
    }

    [Property]
    public void EmptyInput_ProducesNoOutput(int concurrency)
    {
        var options = new PipelineExecutionOptions(PositiveModulo(concurrency, 8) + 1);
        var pipeline = new Pipeline<int, int>(new TestSelectStage<int, int>(value => value), options);

        Assert.Empty(Collect(pipeline, Array.Empty<int>()));
    }

    [Property]
    public void BoundedConcurrency_PreservesInputOrder(int[] values)
    {
        var options = new PipelineExecutionOptions(values.Length % 4 + 1);
        var pipeline = new Pipeline<int, int>(new TestConcurrencyStage<int>(), options);

        Assert.Equal(values, Collect(pipeline, values));
    }

    private static int[] Collect(
        Pipeline<int, int> pipeline,
        IEnumerable<int> values,
        PipelineContext? context = null) =>
        CollectAsync(pipeline, values, context).GetAwaiter().GetResult();

    private static async Task<int[]> CollectAsync(
        Pipeline<int, int> pipeline,
        IEnumerable<int> values,
        PipelineContext? context)
    {
        var results = new List<int>();
        await foreach (var item in pipeline.ExecuteAsync(
            PipelineInput.FromItems(values),
            context ?? new PipelineContext(),
            CancellationToken.None))
        {
            results.Add(item);
        }

        return results.ToArray();
    }

    private static int PositiveModulo(int value, int modulus) => ((value % modulus) + modulus) % modulus;
}
