using System.Runtime.InteropServices;
using Grasshopper.Kernel;

[assembly: Guid("0ec5edbc-295c-4981-b7e9-cf62064e5779")]

namespace PlinthRhino.Grasshopper;

public class PlinthAssemblyInfo : GH_AssemblyInfo
{
    public override string Name => "Plinth for Rhino and Grasshopper";
    public override string Description => "Send geometry from Grasshopper to Plinth.";
    public override Guid Id => new("e361a87d-d1d1-446f-8da4-c578f5f4521a");
    public override string AuthorName => "Plinth CAD";
    public override string AssemblyVersion => "0.1.0";
}
