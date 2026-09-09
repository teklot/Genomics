using System;
using System.Collections.Generic;

namespace Genomics.IO.Bam;

/// <summary>
/// Bidirectional mapping between reference sequence names (strings) and
/// BAM reference IDs (tid integers). Built from the BAM header's reference
/// sequence dictionary. The unmapped placeholder <c>*</c> maps to tid −1.
/// </summary>
internal sealed class ReferenceNameMap
{
    private readonly Dictionary<string, int> _nameToTid;
    private readonly string[] _tidToName;

    /// <summary>
    /// Initializes a new <see cref="ReferenceNameMap"/>.
    /// </summary>
    /// <param name="sequences">The reference sequence dictionary in file order.</param>
    /// <param name="unmappedName">
    /// The name to treat as unmapped (maps to tid −1), typically <c>*</c> or <c>=</c>.
    /// When null, no special unmapped name is registered.
    /// </param>
    public ReferenceNameMap(IReadOnlyList<ReferenceSequence> sequences, string? unmappedName = "*")
    {
        _nameToTid = new Dictionary<string, int>(sequences.Count, StringComparer.Ordinal);
        _tidToName = new string[sequences.Count];

        for (var i = 0; i < sequences.Count; i++)
        {
            _nameToTid[sequences[i].Name] = i;
            _tidToName[i] = sequences[i].Name;
        }

        if (unmappedName is not null)
        {
            _nameToTid[unmappedName] = -1;
        }

        _nameToTid["="] = -2;
    }

    /// <summary>
    /// Gets the BAM tid for the given reference name.
    /// </summary>
    /// <param name="name">The reference name, or <c>*</c>/<c>=</c> for unmapped.</param>
    /// <returns>The tid, −1 for <c>*</c>, −2 for <c>=</c>, or −1 for unknown names.</returns>
    public int GetTid(string name)
    {
        if (name is null)
        {
            return -1;
        }

        if (_nameToTid.TryGetValue(name, out var tid))
        {
            return tid;
        }

        return -1;
    }

    /// <summary>Gets the reference name for the given tid.</summary>
    /// <param name="tid">The BAM reference id.</param>
    /// <returns>The reference name, or <c>*</c> for tid −1.</returns>
    public string GetName(int tid)
    {
        if (tid < 0)
        {
            return "*";
        }

        if (tid < _tidToName.Length)
        {
            return _tidToName[tid];
        }

        return "*";
    }

    /// <summary>
    /// Resolves the mate reference name from the stored reference names and
    /// the flag/mate-tid. Returns <c>=</c> when the mate is on the same
    /// reference as the read, <c>*</c> for unmapped, otherwise the name.
    /// </summary>
    /// <param name="tid">The mate reference id.</param>
    /// <param name="isMateUnmapped">Whether the mate is unmapped.</param>
    /// <returns>The mate reference name for SAM output.</returns>
    public string ResolveMateName(int tid, bool isMateUnmapped)
    {
        if (isMateUnmapped && tid < 0)
        {
            return "*";
        }

        return GetName(tid);
    }
}
