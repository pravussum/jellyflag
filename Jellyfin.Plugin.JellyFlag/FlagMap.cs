using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.JellyFlag;

/// <summary>Maps language codes (ISO 639-1/2) to the country code of the flag to show.</summary>
public static class FlagMap
{
    private static readonly Dictionary<string, string> Defaults = new(StringComparer.OrdinalIgnoreCase)
    {
        ["de"] = "de", ["deu"] = "de", ["ger"] = "de",
        ["en"] = "gb", ["eng"] = "gb",
        ["fr"] = "fr", ["fra"] = "fr", ["fre"] = "fr",
        ["es"] = "es", ["spa"] = "es",
        ["it"] = "it", ["ita"] = "it",
        ["pt"] = "pt", ["por"] = "pt",
        ["nl"] = "nl", ["nld"] = "nl", ["dut"] = "nl",
        ["sv"] = "se", ["swe"] = "se",
        ["da"] = "dk", ["dan"] = "dk",
        ["no"] = "no", ["nb"] = "no", ["nor"] = "no",
        ["fi"] = "fi", ["fin"] = "fi",
        ["pl"] = "pl", ["pol"] = "pl",
        ["cs"] = "cz", ["cze"] = "cz", ["ces"] = "cz",
        ["sk"] = "sk", ["slk"] = "sk",
        ["hu"] = "hu", ["hun"] = "hu",
        ["ro"] = "ro", ["ron"] = "ro",
        ["bg"] = "bg", ["bul"] = "bg",
        ["el"] = "gr", ["gre"] = "gr", ["ell"] = "gr",
        ["tr"] = "tr", ["tur"] = "tr",
        ["ru"] = "ru", ["rus"] = "ru",
        ["uk"] = "ua", ["ukr"] = "ua",
        ["ja"] = "jp", ["jpn"] = "jp",
        ["ko"] = "kr", ["kor"] = "kr",
        ["zh"] = "cn", ["chi"] = "cn", ["zho"] = "cn",
        ["ar"] = "sa", ["ara"] = "sa",
        ["he"] = "il", ["heb"] = "il",
        ["hi"] = "in", ["hin"] = "in",
        ["th"] = "th", ["tha"] = "th",
        ["vi"] = "vn", ["vie"] = "vn",
        ["id"] = "id", ["ind"] = "id",
        ["hr"] = "hr", ["hrv"] = "hr",
        ["sr"] = "rs", ["srp"] = "rs",
        ["sl"] = "si", ["slv"] = "si",
        ["lt"] = "lt", ["lit"] = "lt",
        ["lv"] = "lv", ["lav"] = "lv",
        ["et"] = "ee", ["est"] = "ee",
    };

    /// <summary>Resolves the flag country code for a language, applying overrides first.</summary>
    /// <param name="language">Language code.</param>
    /// <param name="overrides">Optional user overrides (language to country).</param>
    /// <returns>Lower-case country code, or null when unknown.</returns>
    public static string? Resolve(string language, IEnumerable<(string Language, string Country)>? overrides = null)
    {
        if (overrides is not null)
        {
            foreach (var (lang, country) in overrides)
            {
                if (string.Equals(lang, language, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(country))
                {
                    return country.Trim().ToLowerInvariant();
                }
            }
        }

        return Defaults.TryGetValue(language, out var cc) ? cc : null;
    }
}
