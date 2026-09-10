using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.IO.Bam.Indexing;

/// <summary>
/// Reads and writes BAI index files (sidecar <c>.bai</c> files) for a BAM path.
/// </summary>
public static class BamIndexFile
{
    /// <summary>
    /// Gets the conventional sidecar index path for a BAM file path.
    /// </summary>
    /// <param name="bamPath">The path of the BAM file.</param>
    /// <returns>The BAM path with a <c>.bai</c> extension appended.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="bamPath"/> is null.</exception>
    public static string GetIndexPath(string bamPath)
    {
        if (bamPath is null)
        {
            throw new ArgumentNullException(nameof(bamPath));
        }

        return bamPath + ".bai";
    }

    /// <summary>
    /// Writes the index to the sidecar <c>.bai</c> file for the given BAM path.
    /// </summary>
    /// <param name="bamPath">The path of the BAM file the index belongs to.</param>
    /// <param name="index">The index to write.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="bamPath"/> or <paramref name="index"/> is null.</exception>
    public static async Task WriteAsync(string bamPath, BamIndex index, CancellationToken cancellationToken = default)
    {
        if (bamPath is null)
        {
            throw new ArgumentNullException(nameof(bamPath));
        }

        if (index is null)
        {
            throw new ArgumentNullException(nameof(index));
        }

        using var buffer = new MemoryStream();
        BamIndexCodec.Write(buffer, index);
        var bytes = buffer.ToArray();

        using var file = new FileStream(
            GetIndexPath(bamPath),
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            Math.Max(bytes.Length, 1 << 16));
        await file.WriteAsync(bytes, 0, bytes.Length, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads the sidecar <c>.bai</c> file for the given BAM path.
    /// </summary>
    /// <param name="bamPath">The path of the BAM file the index belongs to.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>The index.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="bamPath"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When no sidecar index exists for the BAM path.</exception>
    /// <exception cref="GenomicsIndexException">When the sidecar index is malformed.</exception>
    public static async Task<BamIndex> ReadAsync(string bamPath, CancellationToken cancellationToken = default)
    {
        if (bamPath is null)
        {
            throw new ArgumentNullException(nameof(bamPath));
        }

        var indexPath = GetIndexPath(bamPath);
        var bytes = await ReadIndexBytesAsync(indexPath, bamPath, cancellationToken).ConfigureAwait(false);
        using var stream = new MemoryStream(bytes);
        return BamIndexCodec.Read(stream);
    }

    private static async Task<byte[]> ReadIndexBytesAsync(string indexPath, string bamPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(indexPath))
        {
            throw new FileNotFoundException(
                $"BAM index file '{indexPath}' does not exist for BAM file '{bamPath}'.",
                indexPath);
        }

        using var file = new FileStream(indexPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        var bytes = new byte[file.Length];
        var read = 0;
        while (read < bytes.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var n = await file.ReadAsync(bytes, read, bytes.Length - read, cancellationToken).ConfigureAwait(false);
            if (n == 0)
            {
                break;
            }

            read += n;
        }

        if (read != bytes.Length)
        {
            throw new GenomicsIndexException($"BAM index file '{indexPath}' was truncated while reading.");
        }

        return bytes;
    }
}