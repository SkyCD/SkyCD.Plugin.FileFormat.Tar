using SkyCD.SDK.Services;
using System;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.FileFormat.Tar;

public sealed class TarTranslations : IPluginCapability
{
    public TarTranslations(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(TarTranslations).Assembly,
            "SkyCD.Plugin.FileFormat.Tar.Translations."));
    }
}
