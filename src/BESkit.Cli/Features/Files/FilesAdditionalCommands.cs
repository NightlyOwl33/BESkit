using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Net.NetworkInformation;
static class FilesAdditionalCommands {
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
yield return new Command("rename","Files | Rename files by literal replacement",(c,a)=>{
            var old=Arg(a,0,"Old text"); var replacement=Arg(a,1,"New text (empty allowed)",true);
            var plan=c.Files().Where(f=>Path.GetFileNameWithoutExtension(f).Contains(old,StringComparison.Ordinal)).Select(f=>(From:f,Name:Path.GetFileNameWithoutExtension(f).Replace(old,replacement)+Path.GetExtension(f))).ToArray();
            var targets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var x in plan) { if(string.IsNullOrWhiteSpace(x.Name)||x.Name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||x.Name.EndsWith('.')||x.Name.EndsWith(' ')) throw new Exception("Invalid name: "+x.Name); var dest=Path.Combine(Path.GetDirectoryName(x.From)!,x.Name); if(!targets.Add(dest)||File.Exists(dest)||Directory.Exists(dest)) throw new Exception("Collision: "+dest); Console.WriteLine(x.From+" -> "+dest); }
            Recovery.Move(c,"rename",plan.Select(x=>(x.From,Path.Combine(Path.GetDirectoryName(x.From)!,x.Name))));
        });
}
}
