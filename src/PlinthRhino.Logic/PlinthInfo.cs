namespace PlinthRhino.Logic;

/// <summary>Identity strings the plugin sends to Plinth.</summary>
public static class PlinthInfo
{
    public const string Name = "Plinth for Rhino";

    /// <summary>User-Agent for Plinth API calls; carries versions only, no user data.</summary>
    public static string UserAgent(string pluginVersion, string rhinoVersion)
    {
        if (string.IsNullOrWhiteSpace(pluginVersion)) throw new ArgumentException("Plugin version is required.", nameof(pluginVersion));
        if (string.IsNullOrWhiteSpace(rhinoVersion)) throw new ArgumentException("Rhino version is required.", nameof(rhinoVersion));
        return $"PlinthForRhino/{pluginVersion.Trim()} Rhino/{rhinoVersion.Trim()}";
    }
}
