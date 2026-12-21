using SkyCD.Plugin.FileFormat.Tar.Exceptions;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;

using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Reading;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Formats.Tar;
using System.IO.Compression;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System;

namespace SkyCD.Plugin.FileFormat.Tar;

/// <summary>
/// Read-only TAR archive plugin. Lists archive entries as a catalog hierarchy. Archive entries are offered to
/// metadata providers by the separate <c>SkyCD.Plugin.Metadata.Archives</c> plugin.
/// </summary>
public sealed class TarArchiveIndexPlugin : IFileReaderCapability
{
    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "skycd-tar",
            DisplayName: "TAR Archive Index",
            Extensions: [".tar", ".tar.gz", ".tgz"],
            MimeTypes: ["application/x-tar", "application/gzip"],
            CanRead: true,
            CanWrite: false);

    public async Task ReadAsync(string sourcePath, ICatalog catalog, CancellationToken cancellationToken = default)
    {
        await catalog.Items.ReplaceAsync(ReadRecordsAsync(sourcePath, cancellationToken), cancellationToken);
    }

    private async IAsyncEnumerable<CatalogItem> ReadRecordsAsync(string sourcePath,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 4096, useAsync: true);
        var header = new byte[2];
        var read = await source.ReadAtLeastAsync(header, header.Length, false, cancellationToken);
        source.Position = 0;
        var isGzip = read == header.Length && header[0] == 0x1F && header[1] == 0x8B;
        await using var gzip = isGzip ? new GZipStream(source, CompressionMode.Decompress, leaveOpen: true) : null;
        await using var reader = new TarReader(gzip ?? (Stream)source, leaveOpen: true);

        // Sort the index by path without copying entry contents out of the archive stream.
        var records = new List<CatalogItem>();
        var seenDirectories = new HashSet<string>(StringComparer.Ordinal);
        while (await ReadNextEntryAsync(reader, cancellationToken) is { } entry)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var normalizedPath = entry.Name.Replace('\\', '/').TrimEnd('/');
            if (string.IsNullOrWhiteSpace(normalizedPath))
            {
                continue;
            }

            var parts = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Where(part => part != ".").ToArray();
            if (parts.Length == 0)
            {
                continue;
            }

            normalizedPath = string.Join('/', parts);
            var modified = entry.ModificationTime.UtcDateTime.ToString("O");
            for (var index = 0; index < parts.Length - 1; index++)
            {
                var directoryPath = string.Join("/", parts, 0, index + 1);
                if (seenDirectories.Add(directoryPath))
                {
                    records.Add(CreateRecord(parts[index], directoryPath, CatalogItemKind.Folder, 0, modified));
                }
            }

            var leafName = parts[^1];
            if (entry.EntryType == TarEntryType.Directory)
            {
                if (seenDirectories.Add(normalizedPath))
                {
                    records.Add(CreateRecord(leafName, normalizedPath, CatalogItemKind.Folder, 0, modified));
                }
            }
            else
            {
                records.Add(CreateRecord(leafName, normalizedPath, CatalogItemKind.File, entry.Length, modified));
            }
        }

        foreach (var record in records.OrderBy(record => record.Path, StringComparer.Ordinal).ThenBy(record => record.Kind))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return record;
        }

    }

    private static async ValueTask<TarEntry?> ReadNextEntryAsync(TarReader reader, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.GetNextEntryAsync(copyData: false, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
        {
            throw new TarInvalidArchiveException(exception);
        }
    }

    private static CatalogItem CreateRecord(string name, string path, CatalogItemKind kind, long size, string modified) =>
        new(CreateId(path), name, kind)
        {
            ParentId = path.LastIndexOf('/') is var separator && separator >= 0
                ? CreateId(path[..separator]) : null,
            Path = path,
            Size = size,
            Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection { ["modifiedUtc"] = modified }
        };

    private static string CreateId(string path) =>
        "tar:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path)));
}
