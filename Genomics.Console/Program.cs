namespace Genomics.Console;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        ConsoleOptions options;
        try
        {
            options = ConsoleOptions.Parse(args);
        }
        catch (ConsoleUsageException exception)
        {
            System.Console.Error.WriteLine($"error: {exception.Message}");
            System.Console.Error.WriteLine();
            WriteUsage(System.Console.Error);
            return 2;
        }

        if (options.ShowHelp)
        {
            WriteUsage(System.Console.Out);
            return 0;
        }

        if (options.ShowList)
        {
            WriteScenarioList(System.Console.Out);
            return 0;
        }

        using var cancellation = new CancellationTokenSource();
        System.Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        var workDirectory = options.DataDirectory ?? Path.Combine(Path.GetTempPath(), "genomics-console", Guid.NewGuid().ToString("N"));
        var output = new Output(System.Console.Out, options.Quiet, options.Explain);

        try
        {
            output.Line($"Preparing synthetic data in {workDirectory}");
            var data = await SyntheticData.CreateAsync(workDirectory, options.Seed, cancellation.Token);
            var context = new DemoContext(output, data, cancellation.Token);

            if (options.Verify)
            {
                return await RunAllAsync(context) ? 0 : 1;
            }

            var command = options.Command;
            return command is null
                ? await RunInteractiveAsync(context)
                : await RunCommandAsync(command, context);
        }
        catch (OperationCanceledException)
        {
            System.Console.Error.WriteLine("Cancelled.");
            return 1;
        }
        finally
        {
            if (!options.Keep && options.DataDirectory is null)
            {
                TryDelete(workDirectory);
            }
        }
    }

    private static async Task<int> RunCommandAsync(string command, DemoContext context)
    {
        if (string.Equals(command, "all", StringComparison.OrdinalIgnoreCase))
        {
            return await RunAllAsync(context) ? 0 : 1;
        }

        var scenario = ScenarioRegistry.Find(command);
        if (scenario is null)
        {
            System.Console.Error.WriteLine($"error: unknown command '{command}'");
            System.Console.Error.WriteLine();
            WriteScenarioList(System.Console.Error);
            return 2;
        }

        var result = await scenario.RunAsync(context);
        return result.Passed ? 0 : 1;
    }

    private static async Task<int> RunInteractiveAsync(DemoContext context)
    {
        while (true)
        {
            WriteScenarioList(System.Console.Out);
            System.Console.Out.Write("scenario (name, 'all', 'verify', or 'q'): ");
            var answer = System.Console.ReadLine();
            if (answer is null)
            {
                return 0;
            }

            var choice = answer.Trim().ToLowerInvariant();
            if (choice is "q" or "quit" or "exit")
            {
                return 0;
            }

            if (choice is "")
            {
                continue;
            }

            if (choice is "all" or "verify")
            {
                await RunAllAsync(context);
                continue;
            }

            var scenario = ScenarioRegistry.Find(choice);
            if (scenario is null)
            {
                System.Console.Error.WriteLine($"unknown scenario '{choice}'");
                continue;
            }

            await scenario.RunAsync(context);
        }
    }

    private static async Task<bool> RunAllAsync(DemoContext context)
    {
        var passed = 0;
        foreach (var scenario in ScenarioRegistry.All)
        {
            var result = await scenario.RunAsync(context);
            if (result.Passed)
            {
                passed++;
            }
        }

        var total = ScenarioRegistry.All.Count;
        context.Output.Line();
        context.Output.Line($"all: {passed}/{total} scenarios passed");
        return passed == total;
    }

    private static void WriteScenarioList(TextWriter writer)
    {
        writer.WriteLine("Scenarios:");
        foreach (var scenario in ScenarioRegistry.All)
        {
            writer.WriteLine($"  {scenario.Name,-12} {scenario.Title}");
        }

        writer.WriteLine();
    }

    private static void WriteUsage(TextWriter writer)
    {
        writer.WriteLine("genomics-console - a hands-on tour of the Genomics platform");
        writer.WriteLine();
        writer.WriteLine("Usage:");
        writer.WriteLine("  genomics-console [command] [options]");
        writer.WriteLine();
        writer.WriteLine("Commands:");
        writer.WriteLine("  coordinates   Coordinates, intervals, and regions");
        writer.WriteLine("  algorithms    Sequence algorithms (v1.1)");
        writer.WriteLine("  align         Pairwise alignment (v1.2)");
        writer.WriteLine("  pipeline      Streaming pipelines (v1.3)");
        writer.WriteLine("  fasta         Reading and writing FASTA");
        writer.WriteLine("  fastq         FASTQ reads, gzip, and quality control");
        writer.WriteLine("  vcf           Inspecting variants in VCF");
        writer.WriteLine("  sam           Alignments in SAM");
        writer.WriteLine("  bam           Binary alignments in BAM");
        writer.WriteLine("  bai           Indexed region queries with BAI");
        writer.WriteLine("  all           Run every scenario");
        writer.WriteLine("  verify        Run every scenario and assert its checks");
        writer.WriteLine("  list          List the available scenarios");
        writer.WriteLine();
        writer.WriteLine("Options:");
        writer.WriteLine("  --data <dir>    Use this directory for the synthetic files (kept)");
        writer.WriteLine("  --seed <n>      Seed for the synthetic data (default 42)");
        writer.WriteLine("  --keep          Keep the temporary data directory");
        writer.WriteLine("  --quiet         Print only scenario results");
        writer.WriteLine("  --no-explain    Hide the explanatory notes and code samples");
        writer.WriteLine("  -h, --help      Show this help");
        writer.WriteLine();
        writer.WriteLine("With no command, an interactive menu is shown.");
    }

    private static void TryDelete(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
