using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// Internal line source shared by header and record parsing: reads one line at
/// a time, tracks 1-based line numbers for diagnostics, and rejects control
/// characters (anything below space except tab) on every line like the other
/// format readers. Not part of the public API.
/// </summary>
internal sealed class VcfLineReader
{
    private readonly TextReader _reader;
    private long _lineNumber;

    public VcfLineReader(TextReader reader)
    {
        _reader = reader;
    }

    /// <summary>Gets the number of the most recently read line, or the line currently being read.</summary>
    public long LineNumber => _lineNumber;

    /// <summary>
    /// Reads the next line, validating control characters. Returns null at end
    /// of the input.
    /// </summary>
    public async Task<string?> ReadLineAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var line = await _reader.ReadLineAsync().ConfigureAwait(false);
        if (line is null)
        {
            return null;
        }

        _lineNumber++;

        foreach (var c in line)
        {
            if (c < ' ' && c != '\t')
            {
                throw new GenomicsFormatException($"VCF file contains an invalid control character on line {_lineNumber}.");
            }
        }

        return line;
    }
}