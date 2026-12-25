using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Net.NetworkInformation;
static class RevitAdditionalCommands {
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
yield return new Command("revit-backups","Revit | Find numbered backup files",(c,a)=>{foreach(var f in c.Files().Where(f=>Regex.IsMatch(Path.GetFileName(f),@"\.\d{4}\.(rvt|rfa)$",RegexOptions.IgnoreCase)))Console.WriteLine(f);});
yield return new Command("revit-addins","Revit | List installed add-in manifests",(c,a)=>{var year=Arg(a,0,"Revit year (e.g. 2025)");if(!Regex.IsMatch(year,@"^20\d{2}$"))throw new ArgumentException("Invalid year");foreach(var baseDir in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)}){var dir=Path.Combine(baseDir,"Autodesk","Revit","Addins",year);Console.WriteLine(dir);if(Directory.Exists(dir))foreach(var f in Directory.EnumerateFiles(dir,"*.addin"))Console.WriteLine(f);}});
yield return new Command("revit-journals","Revit | List recent journals",(c,a)=>{var year=Arg(a,0,"Revit year");if(!Regex.IsMatch(year,@"^20\d{2}$"))throw new ArgumentException("Invalid year");var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Autodesk","Revit","Autodesk Revit "+year,"Journals");if(Directory.Exists(dir))foreach(var f in new DirectoryInfo(dir).GetFiles("journal*.txt").OrderByDescending(f=>f.LastWriteTime).Take(20))Console.WriteLine($"{f.LastWriteTime:g} {f.FullName}");else Console.WriteLine("Not found: "+dir);});
}
}
