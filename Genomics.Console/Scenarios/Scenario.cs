namespace Genomics.Console;

internal abstract class Scenario
{
    public abstract string Name { get; }

    public abstract string Title { get; }

    public abstract string Summary { get; }

    public async Task<ScenarioResult> RunAsync(DemoContext context)
    {
        context.Output.Heading($"{Title} ({Name})");
        context.Output.Note(Summary);
        var checks = new CheckList(context.Output);
        await ExecuteAsync(context, checks);
        var result = new ScenarioResult(Name, checks.Items);
        context.Output.Result(result);
        return result;
    }

    protected abstract Task ExecuteAsync(DemoContext context, CheckList checks);
}
