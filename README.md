# Collection Tagger

A Jellyfin plugin that tags every movie and series in the collections you choose. Lineup Guide puts a title on a channel's On Demand page when it carries the tag `channel:<channel name>`, so one collection per channel keeps that page filled.

## Install

1. In Jellyfin, open Dashboard > Plugins, then Manage Repositories.
2. Add a repository with this URL:

   ```
   https://raw.githubusercontent.com/ja443/jellyfin-collection-tagger/main/manifest.json
   ```

3. Find Collection Tagger in the plugin list and install it.
4. Restart Jellyfin.
5. Open Dashboard > Plugins > Collection Tagger > Settings, add a collection, check the tag and save.

Works with Jellyfin 10.11 and 12. Jellyfin picks the right build by itself. This repository has to be public, because Jellyfin downloads plugins without signing in.

## How it behaves

- Syncs a few seconds after a collection or the settings change, at startup, and every hour (Scheduled Tasks > Sync collection tags).
- Removes a tag when the title leaves the collection or the rule is deleted, unless you turn that off. It only removes tags it added itself.
- If a collection is deleted while its rule remains, its tags stay until you remove the rule.

## Build

`./build.sh` needs the .NET 10 SDK and `zip`. It writes `manifest.json` and `releases/`, which are committed because Jellyfin downloads them from here. Raise `release` in the script before publishing a change.
