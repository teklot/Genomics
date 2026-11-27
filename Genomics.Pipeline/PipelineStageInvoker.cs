using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Genomics.Pipeline;

internal interface IPipelineStageInvoker
{
    string Name { get; }

    Task InvokeAsync(
        ChannelReader<object> input,
        ChannelWriter<object> output,
        PipelineContext context,
        CancellationToken cancellationToken);
}

internal sealed class PipelineStageInvoker<TInput, TOutput> : IPipelineStageInvoker
{
    private readonly IPipelineStage<TInput, TOutput> _stage;

    internal PipelineStageInvoker(IPipelineStage<TInput, TOutput> stage) => _stage = stage;

    public string Name => _stage.GetType().Name;

    public async Task InvokeAsync(
        ChannelReader<object> input,
        ChannelWriter<object> output,
        PipelineContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var item in _stage.ExecuteAsync(PipelineStreams.ReadAsync<TInput>(input, cancellationToken), context, cancellationToken)
                .WithCancellation(cancellationToken)
                .ConfigureAwait(false))
            {
                await output.WriteAsync(item!, cancellationToken).ConfigureAwait(false);
                context.RecordProcessed(Name);
            }

            output.TryComplete();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            output.TryComplete();
            throw;
        }
        catch (Exception error)
        {
            var failure = new PipelineStageException(Name, error);
            context.RecordFailure(failure);
            output.TryComplete(failure);
            throw failure;
        }
    }
}
