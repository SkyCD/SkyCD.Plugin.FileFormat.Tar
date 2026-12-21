using SkyCD.SDK.Localization;
using System;
using SkyCD.SDK.Plugins;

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
