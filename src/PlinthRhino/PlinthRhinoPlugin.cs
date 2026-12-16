using Rhino.PlugIns;

namespace PlinthRhino;

/// <summary>Plinth for Rhino. Empty shell for now; the PlinthSend command comes next.</summary>
public class PlinthRhinoPlugin : PlugIn
{
    public PlinthRhinoPlugin() => Instance = this;

    public static PlinthRhinoPlugin Instance { get; private set; } = null!;
}
