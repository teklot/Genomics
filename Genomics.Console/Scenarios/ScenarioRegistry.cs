namespace Genomics.Console;

internal static class ScenarioRegistry
{
    public static IReadOnlyList<Scenario> All { get; } = new Scenario[]
    {
        new CoordinatesScenario(),
        new AlgorithmsScenario(),
        new AlignScenario(),
        new PipelineScenario(),
        new FastaScenario(),
        new FastqScenario(),
        new VcfScenario(),
        new SamScenario(),
        new BamScenario(),
        new BaiScenario(),
    };

    public static Scenario? Find(string name)
        => All.FirstOrDefault(scenario => string.Equals(scenario.Name, name, StringComparison.OrdinalIgnoreCase));
}
