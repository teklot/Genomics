namespace Genomics.Console;

internal readonly record struct CheckResult(string Description, bool Passed);

internal sealed class ScenarioResult
{
    public ScenarioResult(string scenario, IReadOnlyList<CheckResult> checks)
    {
        Scenario = scenario;
        Checks = checks;
    }

    public string Scenario { get; }

    public IReadOnlyList<CheckResult> Checks { get; }

    public bool Passed => Checks.All(check => check.Passed);

    public int PassedCount => Checks.Count(check => check.Passed);

    public int TotalCount => Checks.Count;
}

internal sealed class CheckList
{
    private readonly Output _output;
    private readonly List<CheckResult> _checks = new();

    public CheckList(Output output) => _output = output;

    public IReadOnlyList<CheckResult> Items => _checks;

    public void Add(bool passed, string description)
    {
        var check = new CheckResult(description, passed);
        _checks.Add(check);
        _output.Check(check);
    }
}
