using System;
using SkyCD.SDK.Database.Catalog.Items;
using System.Formats.Tar;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.Tar.Exceptions;

using SkyCD.SDK.FileFormats.Reading;
using SkyCD.SDK.FileFormats.Writing;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using SkyCD.Testing;
using Xunit;

namespace SkyCD.Plugin.FileFormat.Tar.Tests;

public class TarArchiveIndexPluginTests
{
    [Fact]
    public void OpenFormats_IncludeTarVariants_ButSaveFormatsDoNot()
    {
        IFileReaderCapability reader = new TarArchiveIndexPlugin();
        var format = reader.SupportedFormat;

        Assert.Equal("skycd-tar", format.FormatId);
        Assert.True(format.CanRead);
        Assert.False(format.CanWrite);
        Assert.Equal([".tar", ".tar.gz", ".tgz"], format.Extensions);
        Assert.False(reader is IFileWriterCapability);
        Assert.False(reader is IMetadataGathererCapability);
    }

    [Theory]
    [InlineData("sample.tar")]
    [InlineData("sample.tar.gz")]
    [InlineData("sample.tgz")]
    public async Task ReadAsync_IndexesTarVariantsWithTimestampAndSize(string fileName)
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Tar");
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Directory.FullName, fileName);
        var fixture = fileName == "sample.tgz" ? "sample.tar.gz" : fileName;
        File.Copy(Path.Combine(fixtures, fixture), path);

        var records = await ReadRecordsAsync(path);

        Assert.Equal(["root", "root/deep", "root/deep/įrašas.txt"], records.Select(record => record.Path));
        Assert.Equal([CatalogItemKind.Folder, CatalogItemKind.Folder, CatalogItemKind.File],
            records.Select(record => record.Kind));
        Assert.All(records, record => Assert.False(string.IsNullOrWhiteSpace(record.Id)));
        Assert.Null(records[0].ParentId);
        Assert.Equal(records[0].Id, records[1].ParentId);
        Assert.Equal(records[1].Id, records[2].ParentId);
        Assert.Equal("įrašas.txt", records[^1].Name);
        Assert.Equal(5, records[^1].Size);
        Assert.Equal("2026-05-13T18:51:19.3648512Z", records[^1].Properties["modifiedUtc"]);
    }

    [Fact]
    public async Task ReadAsync_ProducesIndependentCaseDistinctRoots()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Directory.FullName, "roots.tar");
        using (var stream = File.Create(path))
        using (var writer = new TarWriter(stream))
        {
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "./Library/x.txt"));
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "LIbrary/x.txt"));
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "top.txt"));
        }

        var records = await ReadRecordsAsync(path);
        var first = Assert.Single(records, record => record.Name == "Library");
        var second = Assert.Single(records, record => record.Name == "LIbrary");
        Assert.Null(first.ParentId);
        Assert.Null(second.ParentId);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(first.Id, Assert.Single(records, record => record.Path == "Library/x.txt").ParentId);
        Assert.Equal(second.Id, Assert.Single(records, record => record.Path == "LIbrary/x.txt").ParentId);
        Assert.Null(Assert.Single(records, record => record.Name == "top.txt").ParentId);
    }

    [Fact]
    public async Task ReadAsync_DeduplicatesExplicitAndImplicitFoldersAndSortsPaths()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Directory.FullName, "unordered.tar");
        var firstEntryTime = new DateTimeOffset(2020, 3, 5, 6, 7, 8, TimeSpan.Zero);
        using (var stream = File.Create(path))
        using (var writer = new TarWriter(stream))
        {
            using var contents = new MemoryStream([1, 2, 3]);
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, @"root\deep\z.txt")
            {
                DataStream = contents,
                ModificationTime = firstEntryTime
            });
            writer.WriteEntry(new PaxTarEntry(TarEntryType.Directory, "root/deep/"));
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "root/deep/a.txt"));
        }

        var records = await ReadRecordsAsync(path);

        Assert.Equal(["root", "root/deep", "root/deep/a.txt", "root/deep/z.txt"], records.Select(record => record.Path));
        Assert.Equal("2020-03-05T06:07:08.0000000Z", records[1].Properties["modifiedUtc"]);
        Assert.Equal(3, records[^1].Size);
    }

    [Fact]
    public async Task ReadAsync_WrapsCorruptGzipDataAndKeepsTheDecoderFailure()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllBytesAsync(path, [0x1f, 0x8b, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff]);
            var reader = new TarArchiveIndexPlugin();

            using var catalog = new InMemoryCatalogRepository();
            var failure = await Assert.ThrowsAsync<TarInvalidArchiveException>(() =>
                reader.ReadAsync(path, catalog));

            Assert.IsType<InvalidDataException>(failure.InnerException);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReadAsync_ObservesCancellationBeforeOpeningTheSource()
    {
        var reader = new TarArchiveIndexPlugin();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            reader.ReadAsync("missing.tar", new InMemoryCatalogRepository(),
                cancellationToken: new CancellationToken(canceled: true)));
    }

    private static async Task<CatalogItem[]> ReadRecordsAsync(string path)
    {
        using var catalog = new InMemoryCatalogRepository();
        await new TarArchiveIndexPlugin().ReadAsync(path, catalog);
        Assert.Empty(catalog.Properties);
        return catalog.Items.ToArray();
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public DirectoryInfo Directory { get; } = System.IO.Directory.CreateTempSubdirectory("skycd-tar-tests-");

        public void Dispose() => Directory.Delete(recursive: true);
    }
}
