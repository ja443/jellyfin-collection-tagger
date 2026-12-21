using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.CollectionTagger.Configuration;

/// <summary>Maps one collection to the tag its titles should carry.</summary>
public class TagRule
{
    public Guid CollectionId { get; set; }

    /// <summary>Gets or sets the collection's name, used to find it again if it is recreated with a new id.</summary>
    public string CollectionName { get; set; } = string.Empty;

    public string Tag { get; set; } = string.Empty;
}

public class PluginConfiguration : BasePluginConfiguration
{
    public TagRule[] Rules { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether tags this plugin added are removed once no rule calls for them.</summary>
    public bool RemoveStaleTags { get; set; } = true;
}
