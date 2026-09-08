using System;

namespace Genomics.Sequences;

/// <summary>
/// Internal helpers shared by the sequence types. Not part of the public API.
/// </summary>
internal static class SequenceOps
{
    internal static void Validate(ReadOnlySpan<Nucleotide> span, Func<char, bool> isAllowed, string paramName, string message)
    {
        foreach (var base_ in span)
        {
            if (!isAllowed(base_.Symbol))
            {
                throw new GenomicsValidationException(message, paramName);
            }
        }
    }

    internal static string ToString(ReadOnlyMemory<Nucleotide> memory)
    {
        var chars = new char[memory.Length];
        var span = memory.Span;
        for (var i = 0; i < span.Length; i++)
        {
            chars[i] = span[i].Symbol;
        }

        return new string(chars);
    }

    internal static int GetHashCode(ReadOnlySpan<Nucleotide> span)
    {
        unchecked
        {
            var hash = 17;
            for (var i = 0; i < span.Length; i++)
            {
                hash = (hash * 31) + span[i].Symbol;
            }

            return hash;
        }
    }

    internal static bool AreEqual(ReadOnlySpan<Nucleotide> left, ReadOnlySpan<Nucleotide> right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var i = 0; i < left.Length; i++)
        {
            if (left[i] != right[i])
            {
                return false;
            }
        }

        return true;
    }

    internal static int IndexOf(ReadOnlySpan<Nucleotide> span, ReadOnlySpan<Nucleotide> pattern)
    {
        if (pattern.Length == 0)
        {
            return 0;
        }

        if (span.Length < pattern.Length)
        {
            return -1;
        }

        for (var i = 0; i <= span.Length - pattern.Length; i++)
        {
            var match = true;
            for (var j = 0; j < pattern.Length; j++)
            {
                if (span[i + j] != pattern[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                return i;
            }
        }

        return -1;
    }

    internal static bool StartsWith(ReadOnlySpan<Nucleotide> span, ReadOnlySpan<Nucleotide> prefix)
    {
        if (prefix.Length > span.Length)
        {
            return false;
        }

        for (var i = 0; i < prefix.Length; i++)
        {
            if (span[i] != prefix[i])
            {
                return false;
            }
        }

        return true;
    }

    internal static bool EndsWith(ReadOnlySpan<Nucleotide> span, ReadOnlySpan<Nucleotide> suffix)
    {
        if (suffix.Length > span.Length)
        {
            return false;
        }

        var offset = span.Length - suffix.Length;
        for (var i = 0; i < suffix.Length; i++)
        {
            if (span[offset + i] != suffix[i])
            {
                return false;
            }
        }

        return true;
    }

    internal static Nucleotide[] Reverse(ReadOnlySpan<Nucleotide> span)
    {
        var result = new Nucleotide[span.Length];
        for (var i = 0; i < span.Length; i++)
        {
            result[span.Length - 1 - i] = span[i];
        }

        return result;
    }

    internal static Nucleotide[] ReverseComplement(ReadOnlySpan<Nucleotide> span)
    {
        var result = new Nucleotide[span.Length];
        for (var i = 0; i < span.Length; i++)
        {
            result[span.Length - 1 - i] = Complement(span[i]);
        }

        return result;
    }

    internal static Nucleotide[] Transcribe(ReadOnlySpan<Nucleotide> span)
    {
        var result = new Nucleotide[span.Length];
        for (var i = 0; i < span.Length; i++)
        {
            var symbol = span[i].Symbol;
            result[i] = symbol == 'T'
                ? Nucleotide.U
                : Nucleotide.FromSymbol(symbol);
        }

        return result;
    }

    internal static Nucleotide[] Translate(ReadOnlySpan<Nucleotide> span)
    {
        var capacity = span.Length / 3;
        var residues = new Nucleotide[capacity];
        var count = 0;

        for (var i = 0; i + 2 < span.Length; i += 3)
        {
            var a = span[i].Symbol;
            var b = span[i + 1].Symbol;
            var c = span[i + 2].Symbol;

            if (GeneticCode.TryTranslate(a, b, c, out var aminoAcid))
            {
                residues[count++] = Nucleotide.FromSymbol(aminoAcid);
            }
            else
            {
                break;
            }
        }

        if (count == residues.Length)
        {
            return residues;
        }

        var trimmed = new Nucleotide[count];
        Array.Copy(residues, trimmed, count);
        return trimmed;
    }

    private static Nucleotide Complement(Nucleotide base_)
    {
        switch (base_.Symbol)
        {
            case 'A':
                return Nucleotide.T;
            case 'T':
                return Nucleotide.A;
            case 'C':
                return Nucleotide.G;
            case 'G':
                return Nucleotide.C;
            default:
                return base_;
        }
    }
}