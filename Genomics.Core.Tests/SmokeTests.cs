using System.Reflection;

public class SmokeTests
{
    [Fact]
    public void CoreAssemblyIsDeployable()
    {
        var core = Assembly.Load("Genomics.Core");

        Assert.NotNull(core);
        Assert.Equal("0.1.0.0", core.GetName().Version?.ToString());
    }
}