namespace Genomics.Console;

internal sealed class ConsoleUsageException : Exception
{
    public ConsoleUsageException(string message)
        : base(message)
    {
    }
}

internal sealed class ConsoleOptions
{
    public bool ShowHelp { get; private set; }

    public bool ShowList { get; private set; }

    public bool Verify { get; private set; }

    public bool Keep { get; private set; }

    public bool Quiet { get; private set; }

    public bool Explain { get; private set; } = true;

    public int Seed { get; private set; } = 42;

    public string? DataDirectory { get; private set; }

    public string? Command { get; private set; }

    public static ConsoleOptions Parse(string[] args)
    {
        var options = new ConsoleOptions();
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "-h":
                case "--help":
                case "help":
                    options.ShowHelp = true;
                    break;
                case "--list":
                case "list":
                    options.ShowList = true;
                    break;
                case "--keep":
                    options.Keep = true;
                    break;
                case "--quiet":
                    options.Quiet = true;
                    break;
                case "--no-explain":
                    options.Explain = false;
                    break;
                case "--data":
                    options.DataDirectory = NextValue(args, ref i, "--data");
                    break;
                case "--seed":
                    options.Seed = ParseSeed(NextValue(args, ref i, "--seed"));
                    break;
                default:
                    if (arg.StartsWith("--", StringComparison.Ordinal))
                    {
                        throw new ConsoleUsageException($"unknown option '{arg}'");
                    }

                    if (options.Command is not null)
                    {
                        throw new ConsoleUsageException($"unexpected extra command '{arg}'");
                    }

                    options.Command = arg.ToLowerInvariant();
                    if (options.Command == "verify")
                    {
                        options.Verify = true;
                        options.Command = null;
                    }

                    break;
            }
        }

        return options;
    }

    private static string NextValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length)
        {
            throw new ConsoleUsageException($"{option} requires a value");
        }

        index++;
        return args[index];
    }

    private static int ParseSeed(string value)
    {
        if (!int.TryParse(value, out var seed))
        {
            throw new ConsoleUsageException($"--seed expects an integer, got '{value}'");
        }

        return seed;
    }
}
