# JellyFlag

Jellyfin plugin that shows small language flags in the **upper-left corner of poster cards**
(library grids, collections, favorites, search, home rows). Languages are parsed from the file name:

| Library type | Example file name | Preset |
|---|---|---|
| Movies | `Fear and Loathing in Las Vegas (1998) - de en.mp4` | `MovieSuffix` |
| TV | `Babylon Berlin de S01E02.mp4` | `TvBeforeEpisode` |
| Anything else | your own .NET regex with a `(?<langs>…)` group | `Custom` |

The preset is configurable **per library** (Dashboard → Plugins → JellyFlag), including a live "test with file name" box and flag overrides (e.g. `en=us`).
Movie and TV libraries are enabled by default with the matching preset.

Tested with Jellyfin **12.4** (`net10.0`). Series/season posters have no file, so they get no flags; episodes do.

## Requirements
[File Transformation](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation) plugin (repo: `https://www.iamparadox.dev/jellyfin/plugins/manifest.json`),
used to add the script tag to `index.html` without modifying the web files.

## Install
```bash
./build.sh                      # needs podman; produces dist/JellyFlag_1.0.0.0.zip
sudo mkdir -p /var/lib/jellyfin/plugins/JellyFlag_1.0.0.0
sudo unzip -o dist/JellyFlag_1.0.0.0.zip -d /var/lib/jellyfin/plugins/JellyFlag_1.0.0.0
sudo chown -R jellyfin: /var/lib/jellyfin/plugins/JellyFlag_1.0.0.0
sudo systemctl restart jellyfin
```
Hard-refresh the browser afterwards. If File Transformation is missing, the Jellyfin log says so and no flags are shown.

## Development
- Tests: `podman run --rm -v "$PWD":/src:Z -w /src/Jellyfin.Plugin.JellyFlag.Tests mcr.microsoft.com/dotnet/sdk:10.0 dotnet test`
- Server: `Plugin.cs`, `InjectionService.cs` (registers the index.html transformation by reflection), `Api/JellyFlagController.cs` (`/JellyFlag/Languages`, script and flag assets), `LanguageParser.cs`, `FlagMap.cs`.
- Client: `Web/jellyflag.js` (MutationObserver over `.card[data-id]`, badge appended to `.cardScalable`).

Flag SVGs are from [flag-icons](https://github.com/lipis/flag-icons) (MIT, see `Web/flags/LICENSE-flag-icons.txt`).
