using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Net.NetworkInformation;
static class ArchivesAdditionalCommands {
    static string Arg(string[] a,int i,string label,bool empty=false) {
        string v;
        if(i<a.Length) v=a[i]; else { if(Console.IsInputRedirected) throw new ArgumentException("Missing "+label); Console.Write(label+": "); v=Console.ReadLine()??""; }
        if(!empty && string.IsNullOrWhiteSpace(v)) throw new ArgumentException("Missing "+label); return v;
    }
    static bool Match(string f,string ext)=>ext=="*" || Path.GetExtension(f).Equals(ext,StringComparison.OrdinalIgnoreCase);
    static void Run(string exe,string dir,params string[] args) {
        var psi=new ProcessStartInfo(exe){WorkingDirectory=dir,UseShellExecute=false}; foreach(var a in args) psi.ArgumentList.Add(a);
        using var p=Process.Start(psi)??throw new InvalidOperationException("Cannot start "+exe); p.WaitForExit(); if(p.ExitCode!=0) throw new Exception($"{exe} exit code {p.ExitCode}");
    }
    public static IEnumerable<ICommand> Create(){
yield return new Command("unzip","Archives | Extract ZIP to new folder",(c,a)=>{var source=Path.GetFullPath(Arg(a,0,"ZIP file"),c.Root);var dest=Path.GetFullPath(Arg(a,1,"New output folder"),c.Root);if(!File.Exists(source))throw new FileNotFoundException(source);if(Directory.Exists(dest)||File.Exists(dest))throw new IOException("Output must not exist");Console.WriteLine(source+" -> "+dest);if(c.Confirm())ZipFile.ExtractToDirectory(source,dest);});
}
}
