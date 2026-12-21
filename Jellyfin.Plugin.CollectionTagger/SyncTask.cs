using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.CollectionTagger;

/// <summary>Catches anything the change listener missed, such as tags wiped by a full metadata refresh.</summary>
public class SyncTask(CollectionTagger tagger) : IScheduledTask
{
    public string Name => "Sync collection tags";

    public string Key => "CollectionTaggerSync";

    public string Description => "Tags titles in the collections set up in Collection Tagger.";

    public string Category => "Collection Tagger";

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken) =>
        tagger.SyncAsync(progress, cancellationToken);

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() =>
    [
        new TaskTriggerInfo { Type = TaskTriggerInfoType.StartupTrigger },
        new TaskTriggerInfo { Type = TaskTriggerInfoType.IntervalTrigger, IntervalTicks = TimeSpan.FromHours(1).Ticks }
    ];
}
