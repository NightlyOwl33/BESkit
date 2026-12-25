using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Net.NetworkInformation;
static class ExtraModules {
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
    public static IEnumerable<ICommand> Create() {
        yield return new Command("rename","Files | Rename files by literal replacement",(c,a)=>{
            var old=Arg(a,0,"Old text"); var replacement=Arg(a,1,"New text (empty allowed)",true);
            var plan=c.Files().Where(f=>Path.GetFileNameWithoutExtension(f).Contains(old,StringComparison.Ordinal)).Select(f=>(From:f,Name:Path.GetFileNameWithoutExtension(f).Replace(old,replacement)+Path.GetExtension(f))).ToArray();
            var targets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var x in plan) { if(string.IsNullOrWhiteSpace(x.Name)||x.Name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||x.Name.EndsWith('.')||x.Name.EndsWith(' ')) throw new Exception("Invalid name: "+x.Name); var dest=Path.Combine(Path.GetDirectoryName(x.From)!,x.Name); if(!targets.Add(dest)||File.Exists(dest)||Directory.Exists(dest)) throw new Exception("Collision: "+dest); Console.WriteLine(x.From+" -> "+dest); }
            Recovery.Move(c,"rename",plan.Select(x=>(x.From,Path.Combine(Path.GetDirectoryName(x.From)!,x.Name))));
        });
        yield return new Command("replace","Search | Replace text in UTF-8 files",(c,a)=>{
            var old=Arg(a,0,"Old text");var replacement=Arg(a,1,"New text",true);var ext=Arg(a,2,"Extension (e.g. .cs)");
            if(ext=="*"||!ext.StartsWith('.')) throw new ArgumentException("Specify a single extension");
            var encoding=new UTF8Encoding(false,true); var plan=new List<(string File,byte[] Original,byte[] Updated)>();
            foreach(var f in c.Files().Where(f=>Match(f,ext))) { var bytes=File.ReadAllBytes(f); bool bom=bytes.AsSpan().StartsWith(new byte[]{239,187,191}); string text; try {text=encoding.GetString(bytes,bom?3:0,bytes.Length-(bom?3:0));} catch(DecoderFallbackException){Console.WriteLine("Skipped non UTF-8: "+f);continue;} if(text.Contains('\0')||!text.Contains(old))continue; var updated=encoding.GetBytes(text.Replace(old,replacement)); if(bom)updated=new byte[]{239,187,191}.Concat(updated).ToArray();plan.Add((f,bytes,updated));Console.WriteLine(f); }
            if(plan.Count==0||!c.Confirm())return;
            Recovery.Replace(plan);
        });
        yield return new Command("lines","Development | Count source lines",(c,a)=>{var ext=Arg(a,0,"Extension (e.g. .cs)");long total=0;int count=0;foreach(var f in c.Files().Where(f=>Match(f,ext))){long n=File.ReadLines(f).LongCount();total+=n;count++;}Console.WriteLine($"{count} files; {total} lines");});
        yield return new Command("build","Development | Build .NET project",(c,a)=>{var file=Path.GetFullPath(Arg(a,0,"Project or solution path"),c.Root);if(!File.Exists(file))throw new FileNotFoundException(file);Console.WriteLine("dotnet build "+file);if(!c.Dry)Run("dotnet",c.Root,"build",file);});
        yield return new Command("git-fetch","Git | Fetch repository",(c,a)=>{Console.WriteLine("git fetch --all");if(c.Confirm())Run("git",c.Root,"fetch","--all");});
        yield return new Command("git-pull","Git | Fast-forward pull",(c,a)=>{Console.WriteLine("git pull --ff-only");if(c.Confirm())Run("git",c.Root,"pull","--ff-only");});
        yield return new Command("revit-backups","Revit | Find numbered backup files",(c,a)=>{foreach(var f in c.Files().Where(f=>Regex.IsMatch(Path.GetFileName(f),@"\.\d{4}\.(rvt|rfa)$",RegexOptions.IgnoreCase)))Console.WriteLine(f);});
        yield return new Command("revit-addins","Revit | List installed add-in manifests",(c,a)=>{var year=Arg(a,0,"Revit year (e.g. 2025)");if(!Regex.IsMatch(year,@"^20\d{2}$"))throw new ArgumentException("Invalid year");foreach(var baseDir in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)}){var dir=Path.Combine(baseDir,"Autodesk","Revit","Addins",year);Console.WriteLine(dir);if(Directory.Exists(dir))foreach(var f in Directory.EnumerateFiles(dir,"*.addin"))Console.WriteLine(f);}});
        yield return new Command("revit-journals","Revit | List recent journals",(c,a)=>{var year=Arg(a,0,"Revit year");if(!Regex.IsMatch(year,@"^20\d{2}$"))throw new ArgumentException("Invalid year");var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Autodesk","Revit","Autodesk Revit "+year,"Journals");if(Directory.Exists(dir))foreach(var f in new DirectoryInfo(dir).GetFiles("journal*.txt").OrderByDescending(f=>f.LastWriteTime).Take(20))Console.WriteLine($"{f.LastWriteTime:g} {f.FullName}");else Console.WriteLine("Not found: "+dir);});
        yield return new Command("ports","Network | Listening TCP ports",(c,a)=>{foreach(var ep in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().OrderBy(x=>x.Port))Console.WriteLine(ep);});
        yield return new Command("unzip","Archives | Extract ZIP to new folder",(c,a)=>{var source=Path.GetFullPath(Arg(a,0,"ZIP file"),c.Root);var dest=Path.GetFullPath(Arg(a,1,"New output folder"),c.Root);if(!File.Exists(source))throw new FileNotFoundException(source);if(Directory.Exists(dest)||File.Exists(dest))throw new IOException("Output must not exist");Console.WriteLine(source+" -> "+dest);if(c.Confirm())ZipFile.ExtractToDirectory(source,dest);});
    }
}
