namespace Genomics.Console;

internal sealed class Output
{
    private readonly TextWriter _writer;

    public Output(TextWriter writer, bool quiet, bool explain)
    {
        _writer = writer;
        Quiet = quiet;
        Explain = explain;
    }

    public bool Quiet { get; }

    public bool Explain { get; }

    public void Line(string text = "")
    {
        if (!Quiet)
        {
            _writer.WriteLine(text);
        }
    }

    public void Heading(string title)
    {
        if (Quiet)
        {
            return;
        }

        _writer.WriteLine();
        _writer.WriteLine(title);
        _writer.WriteLine(new string('-', title.Length));
    }

    public void Note(string text)
    {
        if (!Quiet && Explain)
        {
            _writer.WriteLine($"  {text}");
        }
    }

    public void Detail(string text)
    {
        if (!Quiet)
        {
            _writer.WriteLine($"  {text}");
        }
    }

    public void Code(params string[] lines)
    {
        if (Quiet || !Explain || lines.Length == 0)
        {
            return;
        }

        const string indent = "      ";
        var width = 0;
        foreach (var line in lines)
        {
            width = Math.Max(width, line.Length);
        }

        var rule = new string('─', width + 2);
        _writer.WriteLine();
        _writer.WriteLine($"{indent}┌{rule}┐");
        foreach (var line in lines)
        {
            _writer.WriteLine($"{indent}│ {line.PadRight(width)} │");
        }

        _writer.WriteLine($"{indent}└{rule}┘");
        _writer.WriteLine();
    }

    public void Check(CheckResult check)
    {
        if (Quiet)
        {
            return;
        }

        var marker = check.Passed ? "[ok]  " : "[FAIL]";
        _writer.WriteLine($"  {marker} {check.Description}");
    }

    public void Result(ScenarioResult result)
    {
        var status = result.Passed ? "PASS" : "FAIL";
        _writer.WriteLine($"  => {status} {result.Scenario}: {result.PassedCount}/{result.TotalCount} checks passed");
    }

    public void Flush() => _writer.Flush();
}
