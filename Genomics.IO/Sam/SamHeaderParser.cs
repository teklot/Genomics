using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Genomics;

namespace Genomics.IO.Sam;

/// <summary>
/// Internal line source shared by header and record parsing: reads one line at
/// a time, tracks 1-based line numbers for diagnostics, and rejects control
/// characters (anything below space except tab) on every line. Not part of the
/// public API.
/// </summary>
internal sealed class SamLineReader
{
    private readonly TextReader _reader;
    private long _lineNumber;

    public SamLineReader(TextReader reader)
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
                throw new GenomicsFormatException($"SAM file contains an invalid control character on line {_lineNumber}.");
            }
        }

        return line;
    }
}

/// <summary>
/// Internal parser for the SAM header block: the <c>@HD</c>, <c>@SQ</c>,
/// <c>@RG</c>, <c>@PG</c> and <c>@CO</c> lines plus any unrecognized <c>@XX</c>
/// lines, which are preserved verbatim. Stops at the first line that does not
/// start with <c>@</c> and hands it back as the first record line. Not part of
/// the public API.
/// </summary>
internal sealed class SamHeaderParser
{
    /// <summary>
    /// Parses the header block from the given line reader. Returns the parsed
    /// header and the first non-header line, or null when the input ended
    /// inside the header block.
    /// </summary>
    public static async Task<(SamHeader Header, string? FirstRecordLine)> ParseAsync(
        SamLineReader lineReader,
        CancellationToken cancellationToken)
    {
        SamVersion? version = null;
        var sortOrder = SamSortOrder.Unknown;
        var sequences = new List<SamSequence>();
        var readGroups = new List<SamReadGroup>();
        var programs = new List<SamProgram>();
        var comments = new List<string>();
        var customLines = new List<string>();

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = await lineReader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
            {
                return (new SamHeader(version, sortOrder, sequences, readGroups, programs, comments, customLines), null);
            }

            if (line.Length == 0 || line[0] != '@')
            {
                return (new SamHeader(version, sortOrder, sequences, readGroups, programs, comments, customLines), line);
            }

            var lineNumber = lineReader.LineNumber;
            if (line.Length >= 3 && line[1] == 'H' && line[2] == 'D')
            {
                version = null;
                sortOrder = SamSortOrder.Unknown;
                foreach (var field in ParseFields(line, lineNumber))
                {
                    switch (field.Key)
                    {
                        case "VN":
                            version = SamVersion.Parse(field.Value);
                            break;
                        case "SO":
                            sortOrder = ParseSortOrder(field.Value, lineNumber);
                            break;
                    }
                }
            }
            else if (line.Length >= 3 && line[1] == 'S' && line[2] == 'Q')
            {
                sequences.Add(ParseSequence(line, lineNumber));
            }
            else if (line.Length >= 3 && line[1] == 'R' && line[2] == 'G')
            {
                readGroups.Add(new SamReadGroup(ParseFields(line, lineNumber)));
            }
            else if (line.Length >= 3 && line[1] == 'P' && line[2] == 'G')
            {
                programs.Add(new SamProgram(ParseFields(line, lineNumber)));
            }
            else if (line.Length >= 3 && line[1] == 'C' && line[2] == 'O')
            {
                comments.Add(ParseComment(line, lineNumber));
            }
            else
            {
                customLines.Add(line);
            }
        }
    }

    private static List<SamHeaderField> ParseFields(string line, long lineNumber)
    {
        var fields = new List<SamHeaderField>();
        var tab = line.IndexOf('\t');
        var rest = tab < 0 ? string.Empty : line.Substring(tab + 1);

        if (rest.Length == 0)
        {
            return fields;
        }

        foreach (var part in rest.Split('\t'))
        {
            var colon = part.IndexOf(':');
            if (colon <= 0 || colon == part.Length - 1)
            {
                throw new GenomicsFormatException($"SAM header line {lineNumber} has a malformed field '{part}'.");
            }

            fields.Add(new SamHeaderField(part.Substring(0, colon), part.Substring(colon + 1)));
        }

        return fields;
    }

    private static SamSequence ParseSequence(string line, long lineNumber)
    {
        var fields = ParseFields(line, lineNumber);
        if (fields.Count == 0)
        {
            throw new GenomicsFormatException($"SAM @SQ line {lineNumber} has no tags.");
        }

        string? name = null;
        long length = -1;
        var extras = new List<SamHeaderField>();
        foreach (var field in fields)
        {
            if (field.Key == "SN")
            {
                name = field.Value;
            }
            else if (field.Key == "LN")
            {
                if (!long.TryParse(field.Value, NumberStyles.None, CultureInfo.InvariantCulture, out length) || length < 0)
                {
                    throw new GenomicsFormatException($"SAM @SQ line {lineNumber} has an invalid LN '{field.Value}'.");
                }
            }
            else
            {
                extras.Add(field);
            }
        }

        if (name is null)
        {
            throw new GenomicsFormatException($"SAM @SQ line {lineNumber} is missing the required SN tag.");
        }

        if (length < 0)
        {
            throw new GenomicsFormatException($"SAM @SQ line {lineNumber} is missing the required LN tag.");
        }

        return new SamSequence(name, length, extras);
    }

    private static string ParseComment(string line, long lineNumber)
    {
        var prefixLength = "@CO".Length;
        if (line.Length == prefixLength)
        {
            return string.Empty;
        }

        if (line[prefixLength] != '\t' && line[prefixLength] != ' ')
        {
            throw new GenomicsFormatException($"SAM @CO line {lineNumber} must be followed by a tab and the comment text.");
        }

        return line.Substring(prefixLength + 1);
    }

    private static SamSortOrder ParseSortOrder(string value, long lineNumber)
    {
        switch (value)
        {
            case "unknown":
                return SamSortOrder.Unknown;
            case "unsorted":
                return SamSortOrder.Unsorted;
            case "queryname":
                return SamSortOrder.QueryName;
            case "coordinate":
                return SamSortOrder.Coordinate;
            default:
                throw new GenomicsFormatException($"SAM @HD line {lineNumber} has an unknown sort order '{value}'.");
        }
    }
}