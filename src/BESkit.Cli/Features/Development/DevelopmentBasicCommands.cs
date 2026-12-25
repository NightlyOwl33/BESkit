using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

static class DevelopmentBasicCommands {
    static string Arg(string[] a,int i,string prompt) { if(i<a.Length) return a[i]; if(Console.IsInputRedirected) throw new ArgumentException("Missing argument: "+prompt); return FileUi.Prompt(prompt); }
    static string Required(string s) => string.IsNullOrWhiteSpace(s)?throw new ArgumentException("Value required"):s;
    public static IEnumerable<ICommand> Create(){
yield return new Command("projects","Development | Find .NET projects",(c,a)=> { foreach(var f in c.Files().Where(x=>new[]{".sln",".slnx",".csproj"}.Contains(Path.GetExtension(x),StringComparer.OrdinalIgnoreCase))) Console.WriteLine(f); });
yield return new Command("clean","Development | Clean build artifacts",(c,a)=> { var names=a.Length>0?a:new[]{"bin","obj",".vs","TestResults"}; var allowed=new[]{"bin","obj",".vs","TestResults","node_modules"}; if(names.Any(x=>!allowed.Contains(x,StringComparer.OrdinalIgnoreCase))) throw new ArgumentException("Unsupported folder name"); var candidates=c.Dirs().Where(d=>names.Contains(Path.GetFileName(d),StringComparer.OrdinalIgnoreCase)).OrderBy(d=>d.Length).ToArray(); var ds=new List<string>(); foreach(var d in candidates) if(!ds.Any(parent=>d.StartsWith(parent+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))) ds.Add(d); foreach(var d in ds) Console.WriteLine(d); Console.WriteLine($"{ds.Count} folders"); Recovery.Quarantine(c,"clean",ds); });
}
}
