using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Jellyfin.Plugin.JellyFlag.Configuration;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.JellyFlag.Api;

/// <summary>One language of an item and the flag to show for it.</summary>
/// <param name="Language">Language code from the file name.</param>
/// <param name="Flag">Flag country code (flag file name without extension).</param>
public record LanguageFlag(string Language, string Flag);

/// <summary>Result of the pattern test endpoint.</summary>
/// <param name="Ok">Whether the pattern is valid.</param>
/// <param name="Error">Validation error.</param>
/// <param name="Languages">Parsed languages.</param>
public record PatternTestResult(bool Ok, string? Error, IReadOnlyList<LanguageFlag> Languages);

/// <summary>JellyFlag HTTP API and static assets.</summary>
[ApiController]
[Route("JellyFlag")]
public class JellyFlagController : ControllerBase
{
    private static readonly Regex FlagName = new("^[a-z]{2}$", RegexOptions.Compiled);
    private static readonly Assembly Asm = typeof(JellyFlagController).Assembly;
    private readonly ILibraryManager _libraryManager;

    /// <summary>Initializes a new instance of the <see cref="JellyFlagController"/> class.</summary>
    /// <param name="libraryManager">Library manager.</param>
    public JellyFlagController(ILibraryManager libraryManager)
    {
        _libraryManager = libraryManager;
    }

    /// <summary>Gets the languages parsed from the file names of the given items.</summary>
    /// <param name="ids">Comma separated item ids.</param>
    /// <returns>Map of item id to languages (items without languages are omitted).</returns>
    [HttpGet("Languages")]
    [Authorize]
    public ActionResult<Dictionary<string, LanguageFlag[]>> GetLanguages([FromQuery] string ids)
    {
        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        var overrides = config.FlagOverrides.Select(o => (o.Language, o.Country)).ToList();
        var folders = _libraryManager.GetVirtualFolders();
        var result = new Dictionary<string, LanguageFlag[]>();

        foreach (var raw in (ids ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(200))
        {
            if (!Guid.TryParse(raw, out var id))
            {
                continue;
            }

            var item = _libraryManager.GetItemById(id);
            if (item is null || string.IsNullOrEmpty(item.Path))
            {
                continue;
            }

            var pattern = ResolveRulePattern(config, folders, item);
            var flags = LanguageParser.Parse(item.Path, pattern)
                .Select(l => (Lang: l, Flag: FlagMap.Resolve(l, overrides)))
                .Where(x => x.Flag is not null)
                .Select(x => new LanguageFlag(x.Lang, x.Flag!))
                .ToArray();
            if (flags.Length > 0)
            {
                result[id.ToString("N")] = flags;
            }
        }

        return result;
    }

    /// <summary>Tests a preset or custom pattern against a file name (admin only).</summary>
    /// <param name="preset">Preset name.</param>
    /// <param name="customRegex">Custom regex.</param>
    /// <param name="fileName">Sample file name.</param>
    /// <returns>Validation and parse result.</returns>
    [HttpGet("Test")]
    [Authorize(Policy = "RequiresElevation")]
    public ActionResult<PatternTestResult> Test([FromQuery] string preset, [FromQuery] string? customRegex, [FromQuery] string fileName)
    {
        var pattern = LanguageParser.ResolvePattern(preset, customRegex);
        if (!LanguageParser.TryValidate(pattern, out var error))
        {
            return new PatternTestResult(false, error, []);
        }

        var overrides = (Plugin.Instance?.Configuration.FlagOverrides ?? []).Select(o => (o.Language, o.Country)).ToList();
        var langs = LanguageParser.Parse(fileName, pattern)
            .Select(l => new LanguageFlag(l, FlagMap.Resolve(l, overrides) ?? string.Empty))
            .ToArray();
        return new PatternTestResult(true, null, langs);
    }

    /// <summary>Serves the client script.</summary>
    /// <returns>The script.</returns>
    [HttpGet("jellyflag.js")]
    [AllowAnonymous]
    [Produces("application/javascript")]
    public ActionResult GetScript() => Embedded("Web/jellyflag.js", "application/javascript");

    /// <summary>Serves a flag svg.</summary>
    /// <param name="cc">Two letter country code.</param>
    /// <returns>The svg.</returns>
    [HttpGet("flags/{cc}.svg")]
    [AllowAnonymous]
    public ActionResult GetFlag([FromRoute] string cc)
        => FlagName.IsMatch(cc) ? Embedded($"Web/flags/{cc}.svg", "image/svg+xml") : NotFound();

    private static string? ResolveRulePattern(PluginConfiguration config, IEnumerable<MediaBrowser.Model.Entities.VirtualFolderInfo> folders, MediaBrowser.Controller.Entities.BaseItem item)
    {
        // Find the library whose root location contains the item path.
        foreach (var folder in folders)
        {
            var inLibrary = folder.Locations?.Any(l => item.Path.StartsWith(l.TrimEnd('/', '\\') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) == true;
            if (!inLibrary)
            {
                continue;
            }

            var rule = config.Rules.FirstOrDefault(r => string.Equals(r.LibraryId, folder.ItemId, StringComparison.OrdinalIgnoreCase));
            if (rule is not null)
            {
                return rule.Enabled ? LanguageParser.ResolvePattern(rule.Preset, rule.CustomRegex) : null;
            }

            // No explicit rule: sensible default by library type.
            return folder.CollectionType?.ToString().ToLowerInvariant() switch
            {
                "movies" => LanguageParser.GetPresetPattern(LanguageParser.MovieSuffix),
                "tvshows" => LanguageParser.GetPresetPattern(LanguageParser.TvBeforeEpisode),
                _ => null,
            };
        }

        return null;
    }

    private ActionResult Embedded(string resource, string contentType)
    {
        var stream = Asm.GetManifestResourceStream(resource);
        if (stream is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=3600";
        return File(stream, contentType);
    }
}
