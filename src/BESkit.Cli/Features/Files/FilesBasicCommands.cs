using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

static class FilesBasicCommands {
    static string Arg(string[] a,int i,string prompt) { if(i<a.Length) return a[i]; if(Console.IsInputRedirected) throw new ArgumentException("Missing argument: "+prompt); return FileUi.Prompt(prompt); }
    static string Required(string s) => string.IsNullOrWhiteSpace(s)?throw new ArgumentException("Value required"):s;
    public static IEnumerable<ICommand> Create(){
yield return new Command("tree","Files | Directory tree",(c,a)=> { foreach(var d in c.Dirs()) Console.WriteLine(Path.GetRelativePath(c.Root,d)); });
yield return new Command("size","Files | Largest files",(c,a)=> { foreach(var f in c.Files().Select(x=>new FileInfo(x)).OrderByDescending(x=>x.Length).Take(30)) Console.WriteLine($"{f.Length/1048576.0,10:F2} MB  {f.FullName}"); });
yield return new Command("duplicates","Files | Find duplicates",(c,a)=> { foreach(var g in c.Files().Select(x=>new FileInfo(x)).GroupBy(x=>x.Length).Where(x=>x.Count()>1)) { var hashes=new List<(string Hash,string Path)>(); foreach(var f in g) { try { using var s=f.OpenRead(); hashes.Add((Convert.ToHexString(SHA256.HashData(s)),f.FullName)); } catch(IOException e) { Console.WriteLine(e.Message); } } foreach(var h in hashes.GroupBy(x=>x.Hash).Where(x=>x.Count()>1)) { Console.WriteLine("Duplicate group:"); foreach(var f in h) Console.WriteLine(f.Path); } } });
yield return new Command("empty","Files | Remove empty folders",(c,a)=> { var ds=c.Dirs().Where(d=>!Directory.EnumerateFileSystemEntries(d).Any()).ToArray(); foreach(var d in ds) Console.WriteLine(d); Recovery.Quarantine(c,"empty",ds); });
}
}
