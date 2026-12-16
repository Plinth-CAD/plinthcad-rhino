using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino;
using Rhino.Geometry;
using Rhino.FileIO;
using Rhino.UI;
using PlinthRhino.Logic;

namespace PlinthRhino.Grasshopper;

/// <summary>Sends its geometry input to Plinth when Send turns true. Shows the same consent dialog as the PlinthSend command.</summary>
public class PlinthSendComponent : GH_Component
{
    Task<Uri>? _task;
    bool _wasSending;
    string _status = "Idle. Set Send to true to send.";
    string? _url;

    public PlinthSendComponent() : base("Plinth Send", "PlinthSend", "Send geometry to Plinth.", "Params", "Util") { }

    public override Guid ComponentGuid => new("9452bd16-e20d-48ad-ac6e-88932e15f35d");

    protected override void RegisterInputParams(GH_InputParamManager pManager)
    {
        pManager.AddGeometryParameter("Geometry", "G", "Geometry to send.", GH_ParamAccess.list);
        pManager.AddBooleanParameter("Send", "S", "Turn true to send. Sends once per false-to-true change.", GH_ParamAccess.item, false);
    }

    protected override void RegisterOutputParams(GH_OutputParamManager pManager)
    {
        pManager.AddTextParameter("Status", "St", "What happened.", GH_ParamAccess.item);
        pManager.AddTextParameter("URL", "U", "Where the document opened in Plinth.", GH_ParamAccess.item);
    }

    protected override void SolveInstance(IGH_DataAccess da)
    {
        var goo = new List<IGH_GeometricGoo>();
        var send = false;
        da.GetDataList(0, goo);
        da.GetData(1, ref send);

        if (_task is { IsCompleted: true })
        {
            _status = _task.IsCompletedSuccessfully ? "Sent." : (_task.Exception?.GetBaseException().Message ?? "Failed.");
            _url = _task.IsCompletedSuccessfully ? _task.Result.ToString() : null;
            _task = null;
        }
        else if (send && !_wasSending && _task == null) Start(goo);
        _wasSending = send;

        da.SetData(0, _status);
        da.SetData(1, _url);
    }

    static void Add(File3dm file, object value)
    {
        switch (value)
        {
            case Brep brep: file.Objects.AddBrep(brep); break;
            case Extrusion extrusion: file.Objects.AddExtrusion(extrusion); break;
            case Surface surface: file.Objects.AddSurface(surface); break;
            case Mesh mesh: file.Objects.AddMesh(mesh); break;
            case Curve curve: file.Objects.AddCurve(curve); break;
            case Point3d point: file.Objects.AddPoint(point); break;
            case Line line: file.Objects.AddLine(line); break;
            case Circle circle: file.Objects.AddCurve(circle.ToNurbsCurve()); break;
            case Arc arc: file.Objects.AddCurve(arc.ToNurbsCurve()); break;
        }
    }

    void Start(List<IGH_GeometricGoo> goo)
    {
        var geometry = goo.Select(g => g?.ScriptVariable()).Where(g => g != null).ToList();
        if (geometry.Count == 0) { _status = "Nothing to send: connect geometry."; return; }

        Uri origin;
        try { origin = PlinthSettings.ResolveOrigin(System.Environment.GetEnvironmentVariable("PLINTH_URL")); }
        catch (ArgumentException e) { _status = e.Message; return; }

        var temp = Path.Combine(Path.GetTempPath(), $"plinth-{Guid.NewGuid():N}.3dm");
        using (var file = new File3dm())
        {
            foreach (var g in geometry) Add(file, g!);
            file.Write(temp, 8);
        }
        var name = (string.IsNullOrEmpty(OnPingDocument()?.DisplayName) ? "Grasshopper" : OnPingDocument()!.DisplayName) + ".3dm";
        var ok = Dialogs.ShowMessage(Consent.Text(origin, geometry.Count, name, new FileInfo(temp).Length), "Send to Plinth", ShowMessageButton.OKCancel, ShowMessageIcon.Question);
        if (ok != ShowMessageResult.OK) { File.Delete(temp); _status = "Cancelled."; return; }

        _status = "Sending... finish sign-in in your browser.";
        _task = Task.Run(async () =>
        {
            try { return await PlinthSend.RunAsync(origin, temp, name, RhinoApp.Version.ToString(2), PlinthSend.OpenInBrowser, new Progress<string>(s => _status = s + "...")); }
            finally { try { File.Delete(temp); } catch (IOException) { /* temp file */ } }
        });
        _ = _task.ContinueWith(_ => RhinoApp.InvokeOnUiThread(() => ExpireSolution(true)), TaskScheduler.Default);
    }
}
