#!/usr/bin/env bash
# Adds (or replaces) a version entry in manifest.json.
# Usage: scripts/update-manifest.sh <version> <zip-file> <download-url> [targetAbi] [changelog]
set -euo pipefail
VERSION=$1; ZIP=$2; URL=$3; ABI=${4:-12.4.0.0}; CHANGELOG=${5:-"Release $VERSION"}
cd "$(dirname "$0")/.."
CHECKSUM=$(md5sum "$ZIP" | cut -d' ' -f1)
TS=$(date -u +%Y-%m-%dT%H:%M:%SZ)
jq --arg v "$VERSION" --arg url "$URL" --arg abi "$ABI" --arg cl "$CHANGELOG" --arg sum "$CHECKSUM" --arg ts "$TS" '
  .[0].versions = ([{version:$v, changelog:$cl, targetAbi:$abi, sourceUrl:$url, checksum:$sum, timestamp:$ts}]
                   + (.[0].versions | map(select(.version != $v))))' manifest.json > manifest.json.tmp
mv manifest.json.tmp manifest.json
echo "manifest.json: $VERSION md5=$CHECKSUM"
