using System;
using System.IO;

namespace SkyCD.Plugin.FileFormat.Tar.Exceptions;

public sealed class TarInvalidArchiveException(Exception innerException)
    : IOException("The TAR archive is invalid or incomplete.", innerException);
