namespace PlinthRhino.Logic;

public static class PlinthSettings
{
    // Production address today; change here when the Plinth domain cutover happens.
    public const string DefaultOrigin = "https://formyra.agenttoolkit.ai";

    /// <summary>The Plinth server to talk to. PLINTH_URL overrides it for testing; plain http is accepted only on this machine.</summary>
    public static Uri ResolveOrigin(string? overrideValue)
    {
        var text = string.IsNullOrWhiteSpace(overrideValue) ? DefaultOrigin : overrideValue.Trim();
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
            throw new ArgumentException("PLINTH_URL must be an https address, or http on this machine.");
        return new Uri(uri.GetLeftPart(UriPartial.Authority));
    }
}
