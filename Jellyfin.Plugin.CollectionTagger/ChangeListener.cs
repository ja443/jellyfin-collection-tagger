using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Plugins;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CollectionTagger;

/// <summary>Runs a sync shortly after a collection or the plugin's settings change.</summary>
public sealed class ChangeListener(
    ICollectionManager collectionManager,
    ILibraryManager libraryManager,
    CollectionTagger tagger,
    ILogger<ChangeListener> logger) : IHostedService, IDisposable
{
    // Bulk edits raise many events, so wait for a quiet moment.
    private static readonly TimeSpan _delay = TimeSpan.FromSeconds(5);

    private readonly CancellationTokenSource _stopping = new();
    private Timer? _timer;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new Timer(_ => _ = RunAsync());
        collectionManager.CollectionCreated += OnCollectionCreated;
        collectionManager.ItemsAddedToCollection += OnCollectionModified;
        collectionManager.ItemsRemovedFromCollection += OnCollectionModified;
        libraryManager.ItemUpdated += OnItemUpdated;
        Plugin.Instance!.ConfigurationChanged += OnConfigurationChanged;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        collectionManager.CollectionCreated -= OnCollectionCreated;
        collectionManager.ItemsAddedToCollection -= OnCollectionModified;
        collectionManager.ItemsRemovedFromCollection -= OnCollectionModified;
        libraryManager.ItemUpdated -= OnItemUpdated;
        Plugin.Instance!.ConfigurationChanged -= OnConfigurationChanged;
        _timer?.Change(Timeout.Infinite, Timeout.Infinite);
        return _stopping.CancelAsync();
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _stopping.Dispose();
    }

    private void OnCollectionCreated(object? sender, CollectionCreatedEventArgs e) => Schedule();

    private void OnCollectionModified(object? sender, CollectionModifiedEventArgs e) => Schedule();

    private void OnConfigurationChanged(object? sender, BasePluginConfiguration e) => Schedule();

    private void OnItemUpdated(object? sender, ItemChangeEventArgs e)
    {
        if (e.Item is BoxSet)
        {
            Schedule();
        }
    }

    private void Schedule() => _timer?.Change(_delay, Timeout.InfiniteTimeSpan);

    private async Task RunAsync()
    {
        try
        {
            await tagger.SyncAsync(null, _stopping.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // The server is shutting down.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Collection tag sync failed");
        }
    }
}
