using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.JellyFlag.Configuration;

/// <summary>Naming rule for one library.</summary>
public class LibraryRule
{
    /// <summary>Gets or sets the library (virtual folder) item id.</summary>
    public string LibraryId { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether flags are shown for this library.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Gets or sets the preset: MovieSuffix, TvBeforeEpisode or Custom.</summary>
    public string Preset { get; set; } = LanguageParser.MovieSuffix;

    /// <summary>Gets or sets the custom regex (needs a (?&lt;langs&gt;...) group).</summary>
    public string CustomRegex { get; set; } = string.Empty;
}

/// <summary>Overrides which flag is shown for a language.</summary>
public class FlagOverride
{
    /// <summary>Gets or sets the language code, e.g. "en".</summary>
    public string Language { get; set; } = string.Empty;

    /// <summary>Gets or sets the flag country code, e.g. "us".</summary>
    public string Country { get; set; } = string.Empty;
}

/// <summary>Plugin configuration.</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Gets or sets the per-library rules.</summary>
    public LibraryRule[] Rules { get; set; } = [];

    /// <summary>Gets or sets the flag overrides.</summary>
    public FlagOverride[] FlagOverrides { get; set; } = [];
}
