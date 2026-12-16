using System.Diagnostics;
using Rhino;
using Rhino.Commands;
using Rhino.DocObjects;
using Rhino.Input;
using Rhino.UI;
using PlinthRhino.Logic;

namespace PlinthRhino.Commands;

/// <summary>Sends the selected objects to Plinth as a .3dm and opens the result in the browser.</summary>
public class PlinthSendCommand : Command
{
    public override string EnglishName => "PlinthSend";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        var picked = RhinoGet.GetMultipleObjects("Select objects to send to Plinth", true, ObjectType.AnyObject, out ObjRef[] refs);
        if (picked != Result.Success || refs.Length == 0) return picked;

        Uri origin;
        try { origin = PlinthSettings.ResolveOrigin(System.Environment.GetEnvironmentVariable("PLINTH_URL")); }
        catch (ArgumentException e) { RhinoApp.WriteLine(e.Message); return Result.Failure; }

        var temp = Path.Combine(Path.GetTempPath(), $"plinth-{Guid.NewGuid():N}.3dm");
        try
        {
            if (!doc.ExportSelected(temp) || !File.Exists(temp)) { RhinoApp.WriteLine("Plinth: could not export the selection."); return Result.Failure; }
            var name = (string.IsNullOrEmpty(doc.Name) ? "Rhino model" : Path.GetFileNameWithoutExtension(doc.Name)) + ".3dm";
            var size = new FileInfo(temp).Length;
            var ok = Dialogs.ShowMessage(Consent.Text(origin, refs.Length, name, size), "Send to Plinth",
                ShowMessageButton.OKCancel, ShowMessageIcon.Question);
            if (ok != ShowMessageResult.OK) return Result.Cancel;

            var task = Task.Run(() => Send(origin, temp, name));
            while (!task.IsCompleted) { RhinoApp.Wait(); Thread.Sleep(30); }
            return Report(task);
        }
        finally { try { File.Delete(temp); } catch (IOException) { /* temp file; the OS cleans it up */ } }
    }

    static async Task<Uri> Send(Uri origin, string file, string name)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd(PlinthInfo.UserAgent(
            typeof(PlinthSendCommand).Assembly.GetName().Version?.ToString(3) ?? "0", RhinoApp.Version.ToString(2)));
        var token = await new PlinthSignIn(http, origin).GetTokenAsync(Open, TimeSpan.FromMinutes(3), CancellationToken.None);
        var progress = new Progress<string>(step => RhinoApp.WriteLine($"Plinth: {step}..."));
        return await new PlinthClient(http, origin).SendAsync(file, name, token, progress, CancellationToken.None);
    }

    static Task Open(Uri url)
    {
        Process.Start(new ProcessStartInfo(url.ToString()) { UseShellExecute = true });
        return Task.CompletedTask;
    }

    static Result Report(Task<Uri> task)
    {
        if (task.IsCompletedSuccessfully)
        {
            RhinoApp.WriteLine($"Plinth: opened {task.Result}");
            Open(task.Result).GetAwaiter().GetResult();
            return Result.Success;
        }
        var error = task.Exception?.GetBaseException();
        RhinoApp.WriteLine("Plinth: " + (error?.Message ?? "failed."));
        if (error is PlinthApiException { UpgradePath: { } plan }) RhinoApp.WriteLine("Plinth: see plans at " + new Uri(PlinthSettings.ResolveOrigin(System.Environment.GetEnvironmentVariable("PLINTH_URL")), plan));
        return Result.Failure;
    }
}
