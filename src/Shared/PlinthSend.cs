using System.Diagnostics;
using PlinthRhino.Logic;

namespace PlinthRhino;

/// <summary>Host-side glue shared by the Rhino command and the Grasshopper component (compiled into both). Logic and tests live in PlinthRhino.Logic.</summary>
internal static class PlinthSend
{
    public static Task OpenInBrowser(Uri url)
    {
        Process.Start(new ProcessStartInfo(url.ToString()) { UseShellExecute = true });
        return Task.CompletedTask;
    }

    /// <summary>Signs in, uploads the .3dm and returns where the new document opens.</summary>
    public static async Task<Uri> RunAsync(Uri origin, string file, string name, string rhinoVersion, Func<Uri, Task> openBrowser, IProgress<string> progress)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd(PlinthInfo.UserAgent(typeof(PlinthSend).Assembly.GetName().Version?.ToString(3) ?? "0", rhinoVersion));
        var token = await new PlinthSignIn(http, origin).GetTokenAsync(openBrowser, TimeSpan.FromMinutes(3), CancellationToken.None);
        return await new PlinthClient(http, origin).SendAsync(file, name, token, progress, CancellationToken.None);
    }
}
