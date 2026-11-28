using System.Reflection;
using SkyCD.Testing;
using Xunit;

namespace SkyCD.Plugin.FileFormat.Tar.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var metadata = PluginAssemblyMetadata.Inspect(Assembly.Load("SkyCD.Plugin.FileFormat.Tar"));

        Assert.NotEmpty(metadata.CapabilityTypes);
    }
}
