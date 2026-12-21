using Jellyfin.Data.Enums;
using Jellyfin.Plugin.CollectionTagger.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CollectionTagger;

/// <summary>Brings item tags in line with the configured collection rules.</summary>
public class CollectionTagger(ILibraryManager libraryManager, TagLedger ledger, ILogger<CollectionTagger> logger)
{
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task SyncAsync(IProgress<double>? progress, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await SyncCoreAsync(progress, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task SyncCoreAsync(IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance!.Configuration;
        var wanted = new Dictionary<Guid, HashSet<string>>();
        var unresolvedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rule in config.Rules.Where(r => !string.IsNullOrWhiteSpace(r.Tag)))
        {
            var tag = rule.Tag.Trim();
            var collection = FindCollection(rule);
            if (collection is null)
            {
                logger.LogWarning("Collection {Name} was not found; leaving its {Tag} tags as they are", rule.CollectionName, tag);
                unresolvedTags.Add(tag);
                continue;
            }

            foreach (var item in GetTitles(collection, []))
            {
                if (!wanted.TryGetValue(item.Id, out var tags))
                {
                    wanted[item.Id] = tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                }

                tags.Add(tag);
            }
        }

        var applied = ledger.Load().ToLookup(a => a.ItemId, a => a.Tag);
        var itemIds = wanted.Keys.Union(applied.Select(g => g.Key)).ToList();
        var newLedger = applied.ToDictionary(g => g.Key, g => g.ToHashSet(StringComparer.OrdinalIgnoreCase));
        var added = 0;
        var removed = 0;

        try
        {
            for (var i = 0; i < itemIds.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(100.0 * i / itemIds.Count);

                var id = itemIds[i];
                if (libraryManager.GetItemById(id) is not { } item)
                {
                    newLedger.Remove(id);
                    continue;
                }

                var ours = newLedger.GetValueOrDefault(id) ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var want = wanted.GetValueOrDefault(id) ?? [];
                var toAdd = want.Where(t => !item.Tags.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList();
                var stale = config.RemoveStaleTags
                    ? ours.Where(t => !want.Contains(t) && !unresolvedTags.Contains(t)).ToList()
                    : [];
                var toRemove = item.Tags.Where(t => stale.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList();

                if (toAdd.Count > 0 || toRemove.Count > 0)
                {
                    item.Tags = [.. item.Tags.Except(toRemove), .. toAdd];
                    await item.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
                    added += toAdd.Count;
                    removed += toRemove.Count;
                }

                ours.UnionWith(toAdd);
                ours.ExceptWith(stale);
                if (ours.Count > 0)
                {
                    newLedger[id] = ours;
                }
                else
                {
                    newLedger.Remove(id);
                }
            }
        }
        finally
        {
            ledger.Save(newLedger.SelectMany(e => e.Value.Select(t => new AppliedTag(e.Key, t))));
        }

        logger.LogInformation("Collection tags synced: {Added} added, {Removed} removed", added, removed);
    }

    private BoxSet? FindCollection(TagRule rule)
    {
        if (libraryManager.GetItemById(rule.CollectionId) is BoxSet byId)
        {
            return byId;
        }

        return libraryManager
            .GetItemList(new InternalItemsQuery { IncludeItemTypes = [BaseItemKind.BoxSet], Recursive = true })
            .OfType<BoxSet>()
            .FirstOrDefault(b => string.Equals(b.Name, rule.CollectionName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Lists the movies and series in a collection, including those in collections nested inside it.</summary>
    private static IEnumerable<BaseItem> GetTitles(BoxSet collection, HashSet<Guid> visited)
    {
        if (!visited.Add(collection.Id))
        {
            return [];
        }

        return collection.GetLinkedChildren().SelectMany(child => child switch
        {
            BoxSet nested => GetTitles(nested, visited),
            Movie or Series => [child],
            _ => Enumerable.Empty<BaseItem>()
        });
    }
}
