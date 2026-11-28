# TAR Archive Index for SkyCD

Open an archive as a read-only file and folder catalog. SkyCD builds the index without extracting the files from the archive.

## Install and use

In SkyCD 3, open **Options → Plugins → Browse**, search for **TAR Archive Index**, and install it. Restart SkyCD, then open the source file in SkyCD.

## Supported formats

- [.tar archive format](https://www.gnu.org/software/tar/manual/html_node/Standard.html)
- [.tar.gz and .tgz compressed TAR archives](https://www.gnu.org/software/tar/manual/html_node/gzip.html)

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.FileFormat.Tar.Tests/SkyCD.Plugin.FileFormat.Tar.Tests.csproj -c Release

## License

[MIT](LICENSE). See the [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) for the extracted code.
