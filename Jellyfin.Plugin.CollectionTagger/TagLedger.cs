using System.Text.Json;
using MediaBrowser.Common.Configuration;

namespace Jellyfin.Plugin.CollectionTagger;

/// <summary>One tag this plugin put on one item.</summary>
public record AppliedTag(Guid ItemId, string Tag);

/// <summary>Remembers which tags the plugin added, so tags added by hand are never removed.</summary>
public class TagLedger(IApplicationPaths paths)
{
    private readonly string _file = Path.Combine(paths.PluginConfigurationsPath, "Jellyfin.Plugin.CollectionTagger.applied.json");

    public List<AppliedTag> Load() =>
        File.Exists(_file) ? JsonSerializer.Deserialize<List<AppliedTag>>(File.ReadAllText(_file)) ?? [] : [];

    public void Save(IEnumerable<AppliedTag> applied)
    {
        // Write then swap, so a crash cannot leave a half-written file.
        var temp = _file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(applied));
        File.Move(temp, _file, overwrite: true);
    }
}
