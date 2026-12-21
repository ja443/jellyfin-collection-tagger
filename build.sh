#!/usr/bin/env bash
# Builds the plugin and the listing Jellyfin reads: manifest.json plus one zip per Jellyfin generation in releases/.
# Raise `release` before publishing a change, or servers will not see an update.
set -euo pipefail
cd "$(dirname "$0")"

release=1.0.0
changelog="First release."
base_url=${BASE_URL:-https://raw.githubusercontent.com/ja443/jellyfin-collection-tagger/main}
project=Jellyfin.Plugin.CollectionTagger
entries=()

rm -rf releases
mkdir releases

# The last version number is the Jellyfin generation. Jellyfin 12 accepts plugins built for 10.11 too and
# installs the highest version, so its own build has to have the higher number.
package() {
  local framework=$1 abi=$2 generation=$3
  local version="$release.$generation"
  local zip="releases/collection-tagger_$version.zip"
  dotnet build "$project" -c Release -f "$framework" -p:Version="$version"
  zip -qj "$zip" "$project/bin/Release/$framework/$project.dll"
  entries+=("    {
      \"version\": \"$version\",
      \"changelog\": \"$changelog\",
      \"targetAbi\": \"$abi\",
      \"sourceUrl\": \"$base_url/$zip\",
      \"checksum\": \"$(md5sum "$zip" | cut -d' ' -f1)\",
      \"timestamp\": \"$(date -u +%Y-%m-%dT%H:%M:%SZ)\"
    }")
}

package net10.0 12.0.0.0 12
package net9.0 10.11.0.0 10

cat > manifest.json <<JSON
[{
  "guid": "6b0f6a5e-3c0c-4c0e-9a53-0d1f6c1f7f42",
  "name": "Collection Tagger",
  "overview": "Tags titles by collection",
  "description": "Tags the movies and series in the collections you choose.",
  "owner": "ja443",
  "category": "Metadata",
  "versions": [
${entries[0]},
${entries[1]}
  ]
}]
JSON
