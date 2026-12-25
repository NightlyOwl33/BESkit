using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Net.NetworkInformation;
static class SearchAdditionalCommands {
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
yield return new Command("replace","Search | Replace text in UTF-8 files",(c,a)=>{
            var old=Arg(a,0,"Old text");var replacement=Arg(a,1,"New text",true);var ext=Arg(a,2,"Extension (e.g. .cs)");
            if(ext=="*"||!ext.StartsWith('.')) throw new ArgumentException("Specify a single extension");
            var encoding=new UTF8Encoding(false,true); var plan=new List<(string File,byte[] Original,byte[] Updated)>();
            foreach(var f in c.Files().Where(f=>Match(f,ext))) { var bytes=File.ReadAllBytes(f); bool bom=bytes.AsSpan().StartsWith(new byte[]{239,187,191}); string text; try {text=encoding.GetString(bytes,bom?3:0,bytes.Length-(bom?3:0));} catch(DecoderFallbackException){Console.WriteLine("Skipped non UTF-8: "+f);continue;} if(text.Contains('\0')||!text.Contains(old))continue; var updated=encoding.GetBytes(text.Replace(old,replacement)); if(bom)updated=new byte[]{239,187,191}.Concat(updated).ToArray();plan.Add((f,bytes,updated));Console.WriteLine(f); }
            if(plan.Count==0||!c.Confirm())return;
            Recovery.Replace(plan);
        });
}
}
