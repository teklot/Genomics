namespace Genomics.Console;

internal sealed class DemoContext
{
    public DemoContext(Output output, DemoData data, CancellationToken cancellationToken)
    {
        Output = output;
        Data = data;
        CancellationToken = cancellationToken;
    }

    public Output Output { get; }

    public DemoData Data { get; }

    public CancellationToken CancellationToken { get; }
}
