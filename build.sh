#!/usr/bin/env bash
# Builds JellyFlag in a .NET 10 container and creates dist/JellyFlag_<version>.zip (DLL + meta.json).
set -euo pipefail
cd "$(dirname "$0")"
VERSION=1.0.0.0
rm -rf out dist && mkdir -p dist
podman run --rm -v "$PWD":/src:Z -w /src/Jellyfin.Plugin.JellyFlag mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet publish -c Release -o /src/out
cp meta.json out/meta.json
(cd out && zip -j "../dist/JellyFlag_${VERSION}.zip" Jellyfin.Plugin.JellyFlag.dll meta.json)
md5sum "dist/JellyFlag_${VERSION}.zip"
