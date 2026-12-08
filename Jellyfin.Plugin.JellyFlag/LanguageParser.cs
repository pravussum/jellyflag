using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.JellyFlag;

/// <summary>Extracts language codes from a media file name using a per-library regex.</summary>
public static class LanguageParser
{
    /// <summary>Preset for movies: "Title (1998) - de en.mp4".</summary>
    public const string MovieSuffix = "MovieSuffix";

    /// <summary>Preset for TV: "Show Name de en S01E02.mp4".</summary>
    public const string TvBeforeEpisode = "TvBeforeEpisode";

    /// <summary>Custom user-supplied regex.</summary>
    public const string Custom = "Custom";

    private const string Langs = @"(?<langs>[a-z]{2,3}(?:\s+[a-z]{2,3})*)";

    private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(250);

    /// <summary>Gets the regex source for a preset, or null if the preset is unknown/custom.</summary>
    /// <param name="preset">Preset name.</param>
    /// <returns>Regex pattern or null.</returns>
    public static string? GetPresetPattern(string? preset) => preset switch
    {
        MovieSuffix => @"\s-\s" + Langs + "$",
        TvBeforeEpisode => @"\s" + Langs + @"\sS\d+E\d+",
        _ => null,
    };

    /// <summary>Validates a pattern: it must compile and contain a "langs" group.</summary>
    /// <param name="pattern">The regex source.</param>
    /// <param name="error">Error message if invalid.</param>
    /// <returns>True when valid.</returns>
    public static bool TryValidate(string? pattern, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(pattern))
        {
            error = "Pattern is empty.";
            return false;
        }

        try
        {
            var regex = new Regex(pattern, Options, MatchTimeout);
            if (Array.IndexOf(regex.GetGroupNames(), "langs") < 0)
            {
                error = "Pattern must contain a named group (?<langs>...).";
                return false;
            }

            return true;
        }
        catch (ArgumentException ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Resolves the effective regex source for a preset and custom pattern.</summary>
    /// <param name="preset">Preset name.</param>
    /// <param name="customRegex">Custom pattern, used when preset is Custom.</param>
    /// <returns>Pattern or null.</returns>
    public static string? ResolvePattern(string? preset, string? customRegex)
        => string.Equals(preset, Custom, StringComparison.OrdinalIgnoreCase) ? customRegex : GetPresetPattern(preset);

    /// <summary>Parses language codes (lower-case, in file order, de-duplicated) from a file path or name.</summary>
    /// <param name="pathOrName">File path or file name.</param>
    /// <param name="pattern">Regex source with a "langs" group.</param>
    /// <returns>Language codes; empty when nothing matches or the pattern is invalid.</returns>
    public static IReadOnlyList<string> Parse(string? pathOrName, string? pattern)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(pathOrName) || string.IsNullOrWhiteSpace(pattern))
        {
            return result;
        }

        var name = Path.GetFileNameWithoutExtension(pathOrName);
        try
        {
            var match = new Regex(pattern, Options, MatchTimeout).Match(name);
            var group = match.Groups["langs"];
            if (!match.Success || !group.Success)
            {
                return result;
            }

            foreach (var token in group.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                var code = token.ToLowerInvariant();
                if (!result.Contains(code))
                {
                    result.Add(code);
                }
            }
        }
        catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
        {
            result.Clear();
        }

        return result;
    }

    private static RegexOptions Options => RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
}
