using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Genomics.Pipeline;

/// <summary>
/// A typed, linear composition of streaming stages with bounded in-flight records.
/// </summary>
/// <typeparam name="TInput">The record type entering the pipeline.</typeparam>
/// <typeparam name="TOutput">The record type leaving the pipeline.</typeparam>
public sealed class Pipeline<TInput, TOutput> : IPipeline<TInput, TOutput>
{
    private readonly IReadOnlyList<IPipelineStageInvoker> _stages;

    /// <summary>
    /// Initializes a pipeline from its first stage.
    /// </summary>
    /// <param name="stage">The stage that consumes the source records.</param>
    /// <param name="options">The execution limits; defaults to <see cref="PipelineExecutionOptions.Default"/>.</param>
    public Pipeline(IPipelineStage<TInput, TOutput> stage, PipelineExecutionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stage);

        _stages = new List<IPipelineStageInvoker> { new PipelineStageInvoker<TInput, TOutput>(stage) };
        Options = options ?? PipelineExecutionOptions.Default;
    }

    internal Pipeline(IReadOnlyList<IPipelineStageInvoker> stages, PipelineExecutionOptions options)
    {
        _stages = stages;
        Options = options;
    }

    /// <summary>Gets the execution limits applied to every stage.</summary>
    public PipelineExecutionOptions Options { get; }

    /// <summary>
    /// Appends a stage to the pipeline, producing a new typed pipeline.
    /// </summary>
    /// <typeparam name="TNextOutput">The record type produced by the new stage.</typeparam>
    /// <param name="stage">The stage to append.</param>
    /// <returns>A pipeline ending with the appended stage.</returns>
    public Pipeline<TInput, TNextOutput> Then<TNextOutput>(IPipelineStage<TOutput, TNextOutput> stage)
    {
        ArgumentNullException.ThrowIfNull(stage);

        var stages = new List<IPipelineStageInvoker>(_stages)
        {
            new PipelineStageInvoker<TOutput, TNextOutput>(stage),
        };

        return new Pipeline<TInput, TNextOutput>(stages, Options);
    }

    /// <summary>
    /// Executes the pipeline over a stream of input records.
    /// </summary>
    /// <param name="input">The source records.</param>
    /// <param name="context">The execution context to populate.</param>
    /// <param name="cancellationToken">An additional cancellation token.</param>
    /// <returns>The records produced by the final stage.</returns>
    public async IAsyncEnumerable<TOutput> ExecuteAsync(
        IAsyncEnumerable<TInput> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(context);

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, context.CancellationToken);
        var token = linked.Token;
        var channels = new Channel<object>[_stages.Count + 1];
        for (var i = 0; i < channels.Length; i++)
        {
            channels[i] = Channel.CreateBounded<object>(new BoundedChannelOptions(context.Options.MaxConcurrency)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = true,
            });
        }

        var tasks = new List<Task> { PumpAsync(input, channels[0].Writer, context, token) };
        for (var i = 0; i < _stages.Count; i++)
        {
            tasks.Add(_stages[i].InvokeAsync(channels[i].Reader, channels[i + 1].Writer, context, token));
        }

        try
        {
            await foreach (var item in PipelineStreams.ReadAsync<TOutput>(channels[_stages.Count].Reader, token).ConfigureAwait(false))
            {
                yield return item;
            }

            await Task.WhenAll(tasks).ConfigureAwait(false);
            context.Complete(true);
        }
        finally
        {
            linked.Cancel();
            context.Complete(false);
            foreach (var task in tasks)
            {
                if (task.IsFaulted)
                {
                    _ = task.Exception;
                }
            }
        }
    }

    private static async Task PumpAsync(
        IAsyncEnumerable<TInput> input,
        ChannelWriter<object> writer,
        PipelineContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var item in input.WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                await writer.WriteAsync(item!, cancellationToken).ConfigureAwait(false);
            }

            writer.TryComplete();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            writer.TryComplete();
            throw;
        }
        catch (Exception error)
        {
            var failure = new PipelineStageException("Source", error);
            context.RecordFailure(failure);
            writer.TryComplete(failure);
            throw failure;
        }
    }
}
