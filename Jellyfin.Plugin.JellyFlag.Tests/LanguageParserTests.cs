using Jellyfin.Plugin.JellyFlag;
using Xunit;

namespace Jellyfin.Plugin.JellyFlag.Tests;

public class LanguageParserTests
{
    private static readonly string Movie = LanguageParser.GetPresetPattern(LanguageParser.MovieSuffix)!;
    private static readonly string Tv = LanguageParser.GetPresetPattern(LanguageParser.TvBeforeEpisode)!;

    [Theory]
    [InlineData("Fear and Loathing in Las Vegas (1998) - de en.mp4", "de,en")]
    [InlineData("/media/Movies/Fear and Loathing in Las Vegas (1998)/Fear and Loathing in Las Vegas (1998) - de en.mp4", "de,en")]
    [InlineData("Alien (1979) - EN.mkv", "en")]
    [InlineData("Alien (1979) - de en fr.mkv", "de,en,fr")]
    [InlineData("Alien (1979).mkv", "")]
    [InlineData("Mission - Impossible (1996).mp4", "")]
    [InlineData("Amélie (2001) - fr de.mp4", "fr,de")]
    public void Movie_preset(string file, string expected)
        => Assert.Equal(expected, string.Join(",", LanguageParser.Parse(file, Movie)));

    [Theory]
    [InlineData("Babylon Berlin de S01E02.mp4", "de")]
    [InlineData("Babylon Berlin de en S01E02.mkv", "de,en")]
    [InlineData("Babylon Berlin S01E02.mp4", "")]
    [InlineData("Das Boot de S02E10.mp4", "de")]
    public void Tv_preset(string file, string expected)
        => Assert.Equal(expected, string.Join(",", LanguageParser.Parse(file, Tv)));

    [Fact]
    public void Duplicates_are_removed() =>
        Assert.Equal("de", string.Join(",", LanguageParser.Parse("X (2000) - de DE.mp4", Movie)));

    [Fact]
    public void Custom_regex_works() =>
        Assert.Equal("de,en", string.Join(",", LanguageParser.Parse("[de en] Film.mp4", @"^\[(?<langs>[a-z ]+)\]")));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("(")]
    [InlineData("no group here")]
    public void Invalid_patterns_are_rejected(string? pattern)
    {
        Assert.False(LanguageParser.TryValidate(pattern, out var error));
        Assert.False(string.IsNullOrEmpty(error));
        Assert.Empty(LanguageParser.Parse("A - de.mp4", pattern));
    }

    [Fact]
    public void Preset_patterns_are_valid()
    {
        Assert.True(LanguageParser.TryValidate(Movie, out _));
        Assert.True(LanguageParser.TryValidate(Tv, out _));
    }

    [Fact]
    public void Flag_map_resolves_and_overrides()
    {
        Assert.Equal("gb", FlagMap.Resolve("en"));
        Assert.Equal("de", FlagMap.Resolve("DE"));
        Assert.Null(FlagMap.Resolve("xx"));
        Assert.Equal("us", FlagMap.Resolve("en", new[] { ("en", "us") }));
    }
}
