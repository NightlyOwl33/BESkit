using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

record Context(string Root,bool Dry,FileFilter? Filter=null) {
    public IEnumerable<string> Dirs() {
        var pending=new Stack<string>(); pending.Push(Root);
        while(pending.Count>0){var dir=pending.Pop();foreach(var d in Directory.EnumerateDirectories(dir,"*",new EnumerationOptions{AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false})){
            if(new[]{".beskit-recovery",".git"}.Contains(Path.GetFileName(d),StringComparer.OrdinalIgnoreCase))continue;
            if(Filter!=null && Path.GetRelativePath(Root,d).Split(Path.DirectorySeparatorChar).Length>Filter.Depth)continue;
            yield return d;pending.Push(d);
        }}
    }
    public IEnumerable<string> Files() => new[]{Root}.Concat(Dirs()).SelectMany(d=>Directory.EnumerateFiles(d,"*",new EnumerationOptions{AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false})).Where(f=>Filter==null||Filter.Accept(f));
    public bool Confirm() {
        if (Dry || Console.IsInputRedirected) return false;
        Console.Write("Apply changes? [y/N]: ");
        var key = Console.ReadKey(true);
        bool accepted = key.KeyChar is 'y' or 'Y';
        Console.WriteLine(accepted ? "y" : "n");
        return accepted;
    }
}
interface ICommand { string Name {get;} string Description {get;} void Run(Context c,string[] a); }
record Command(string Name,string Description,Action<Context,string[]> Action):ICommand { public void Run(Context c,string[] a)=>Action(c,a); }
static class Modules {
    static string Arg(string[] a,int i,string prompt) { if(i<a.Length) return a[i]; if(Console.IsInputRedirected) throw new ArgumentException("Missing argument: "+prompt); return FileUi.Prompt(prompt); }
    static string Required(string s) => string.IsNullOrWhiteSpace(s)?throw new ArgumentException("Value required"):s;
    public static List<ICommand> Create()=>new() {
        new Command("tree","Files | Directory tree",(c,a)=> { foreach(var d in c.Dirs()) Console.WriteLine(Path.GetRelativePath(c.Root,d)); }),
        new Command("size","Files | Largest files",(c,a)=> { foreach(var f in c.Files().Select(x=>new FileInfo(x)).OrderByDescending(x=>x.Length).Take(30)) Console.WriteLine($"{f.Length/1048576.0,10:F2} MB  {f.FullName}"); }),
        new Command("duplicates","Files | Find duplicates",(c,a)=> { foreach(var g in c.Files().Select(x=>new FileInfo(x)).GroupBy(x=>x.Length).Where(x=>x.Count()>1)) { var hashes=new List<(string Hash,string Path)>(); foreach(var f in g) { try { using var s=f.OpenRead(); hashes.Add((Convert.ToHexString(SHA256.HashData(s)),f.FullName)); } catch(IOException e) { Console.WriteLine(e.Message); } } foreach(var h in hashes.GroupBy(x=>x.Hash).Where(x=>x.Count()>1)) { Console.WriteLine("Duplicate group:"); foreach(var f in h) Console.WriteLine(f.Path); } } }),
        new Command("empty","Files | Remove empty folders",(c,a)=> { var ds=c.Dirs().Where(d=>!Directory.EnumerateFileSystemEntries(d).Any()).ToArray(); foreach(var d in ds) Console.WriteLine(d); Recovery.Quarantine(c,"empty",ds); }),
        new Command("find","Search | Find files by name",(c,a)=> { var q=Required(Arg(a,0,"Name contains")); foreach(var f in c.Files().Where(x=>Path.GetFileName(x).Contains(q,StringComparison.OrdinalIgnoreCase))) Console.WriteLine(f); }),
        new Command("grep","Search | Find text in files",(c,a)=> { var q=Required(Arg(a,0,"Text")); var ext=Required(Arg(a,1,"Extension (e.g. .cs)")); foreach(var f in c.Files().Where(x=>Path.GetExtension(x).Equals(ext,StringComparison.OrdinalIgnoreCase))) { try { int n=0; foreach(var line in File.ReadLines(f)) { n++; if(line.Contains(q,StringComparison.OrdinalIgnoreCase)) Console.WriteLine($"{f}:{n}: {line}"); } } catch(IOException e) { Console.WriteLine(e.Message); } } }),
        new Command("projects","Development | Find .NET projects",(c,a)=> { foreach(var f in c.Files().Where(x=>new[]{".sln",".slnx",".csproj"}.Contains(Path.GetExtension(x),StringComparer.OrdinalIgnoreCase))) Console.WriteLine(f); }),
        new Command("clean","Development | Clean build artifacts",(c,a)=> { var names=a.Length>0?a:new[]{"bin","obj",".vs","TestResults"}; var allowed=new[]{"bin","obj",".vs","TestResults","node_modules"}; if(names.Any(x=>!allowed.Contains(x,StringComparer.OrdinalIgnoreCase))) throw new ArgumentException("Unsupported folder name"); var candidates=c.Dirs().Where(d=>names.Contains(Path.GetFileName(d),StringComparer.OrdinalIgnoreCase)).OrderBy(d=>d.Length).ToArray(); var ds=new List<string>(); foreach(var d in candidates) if(!ds.Any(parent=>d.StartsWith(parent+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))) ds.Add(d); foreach(var d in ds) Console.WriteLine(d); Console.WriteLine($"{ds.Count} folders"); Recovery.Quarantine(c,"clean",ds); }),
        new Command("git-status","Git | Repository status",(c,a)=> { var repos=c.Dirs().Where(d=>Directory.Exists(Path.Combine(d,".git"))||File.Exists(Path.Combine(d,".git"))).ToList(); if(Directory.Exists(Path.Combine(c.Root,".git"))) repos.Insert(0,c.Root); foreach(var r in repos) { Console.WriteLine(r); var psi=new ProcessStartInfo("git") { WorkingDirectory=r,UseShellExecute=false }; psi.ArgumentList.Add("status"); psi.ArgumentList.Add("--short"); psi.ArgumentList.Add("--branch"); using var proc=Process.Start(psi); proc?.WaitForExit(); } }),
        new Command("zip","Archives | Create ZIP",(c,a)=> { var dest=Path.GetFullPath(Required(Arg(a,0,"Output ZIP path")),c.Root); if(dest.StartsWith(c.Root.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Output must be outside source directory"); Console.WriteLine($"{c.Root} -> {dest}"); if(File.Exists(dest)) throw new IOException("Output already exists"); if(c.Confirm()) { using var z=ZipFile.Open(dest,ZipArchiveMode.Create); foreach(var f in c.Files()) z.CreateEntryFromFile(f,Path.GetRelativePath(c.Root,f)); } }),
        new Command("processes","System | Running processes",(c,a)=> { foreach(var p in Process.GetProcesses().OrderBy(x=>x.ProcessName)) { using(p) Console.WriteLine($"{p.Id,7} {p.ProcessName}"); } })
    };
}
