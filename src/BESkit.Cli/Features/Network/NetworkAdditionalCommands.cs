using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Net.NetworkInformation;
static class NetworkAdditionalCommands {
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
yield return new Command("ports","Network | Listening TCP ports",(c,a)=>{foreach(var ep in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().OrderBy(x=>x.Port))Console.WriteLine(ep);});
}
}
