[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.Tar?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.Tar?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Tar/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.Tar/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Tar/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.Tar/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Tar/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# TAR Archive Index

This plugin lets SkyCD open a TAR archive and show what is inside it as an ordinary catalog. A TAR
file is one file that bundles many folders and files together, a format common for software
releases and backups, and the `.tar.gz` and `.tgz` versions are the same bundle compressed. With
the plugin installed you can browse the archive's folders, search its entries by name, and check
each entry's size and modification time without unpacking anything first. Importing is read-only:
SkyCD never changes the archive and cannot write this format.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "TAR Archive Index" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.Tar.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Tar/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the files from `lib/net10.0/` (the plugin
   assembly and its `.deps.json`) into a new folder under your SkyCD plugin folder (set under
   **Options → Plugins → Plugin folder**). The plugin needs no extra libraries, and the package
   carries no copy of the SkyCD SDK assembly because SkyCD provides that one itself.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The same package is published to the SkyCD GitHub Packages feed, and the marketplace feed lists
every released version, so the marketplace route is the simplest one.

## Opening an archive

Choose **File → Open…** (`Ctrl+O`), set the file type list to **TAR Archive Index** or
**All supported files**, and pick a file, for example `backup.tar.gz`. SkyCD loads the archive as
a catalog and lists its folders and files. The plugin adds no settings page and no window of its
own.

## What this plugin supports

- **File types**: plain `.tar` archives, and `.tar.gz` or `.tgz` archives, which are the same
  listing compressed with [gzip](https://www.gnu.org/software/gzip/).
- **Folders and files**: every folder the archive names becomes a folder, every file becomes a file
  entry, and a stored path such as `root/deep/notes.txt` appears as three levels you can step
  through. Paths written with backslashes are read as folder separators too, and a leading `./` is
  ignored.
- **Folders that only appear inside a file's path** get their own entry, and a folder the archive
  names more than once appears once.
- **Details on Properties** (`Alt+Enter`): the path the entry has inside the archive, its size in
  bytes, and `modifiedUtc`, the modification time the archive recorded as UTC text, for example
  `2026-05-13T18:51:19.3648512Z`. Folders report a size of 0.
- **Names kept as written**: entries keep the capital letters the archive used, so `Library` and
  `LIbrary` stay two separate folders, and the listing is sorted by path.
- **No copying out**: SkyCD reads the names and sizes stored in the archive and never extracts file
  contents, so opening a large archive does not fill your disk with copies of its files.

## Not supported

- **Saving back**: SkyCD cannot create, write or export TAR files. An archive is only read.
- **Other compression**: a TAR bundle compressed by another program, for example `.tar.bz2` or
  `.tar.xz`, is not among the file types this plugin adds, so SkyCD does not offer it for opening.
- **Other entry details**: a TAR entry can also record the file owner, group and permissions. Those
  are not imported; the modification time is the only extra detail an entry carries.
- **Links**: an entry that is a link or another special kind of entry is listed as an ordinary file
  with the size the archive records. SkyCD does not follow it or extract it.
- **Damaged archives**: a file whose entry list cannot be read, for example a truncated archive or
  compressed data that is corrupt, produces the message "The TAR archive is invalid or incomplete."
  instead of a catalog that stops halfway.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Tar/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK, at the version pinned in `global.json`. The plugin and
  its tests build from the published `SkyCD.SDK` and `SkyCD.Testing` packages, so no SkyCD checkout
  is needed. Restore needs access to the SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test. The repository has no solution file, so build the projects directly:

      dotnet build src/SkyCD.Plugin.FileFormat.Tar/SkyCD.Plugin.FileFormat.Tar.csproj -c Release
      dotnet test tests/SkyCD.Plugin.FileFormat.Tar.Tests/SkyCD.Plugin.FileFormat.Tar.Tests.csproj -c Release

  The tests use the small archives bundled under `tests/.../Fixtures/Tar` and write their own
  synthetic ones, so running them needs no TAR tool installed.

Licensed under [MIT](LICENSE). The package bundles no third-party code, artwork or native libraries.