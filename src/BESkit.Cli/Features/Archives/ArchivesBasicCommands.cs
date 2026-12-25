using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

static class ArchivesBasicCommands {
    static string Arg(string[] a,int i,string prompt) { if(i<a.Length) return a[i]; if(Console.IsInputRedirected) throw new ArgumentException("Missing argument: "+prompt); return FileUi.Prompt(prompt); }
    static string Required(string s) => string.IsNullOrWhiteSpace(s)?throw new ArgumentException("Value required"):s;
    public static IEnumerable<ICommand> Create(){
yield return new Command("zip","Archives | Create ZIP",(c,a)=> { var dest=Path.GetFullPath(Required(Arg(a,0,"Output ZIP path")),c.Root); if(dest.StartsWith(c.Root.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Output must be outside source directory"); Console.WriteLine($"{c.Root} -> {dest}"); if(File.Exists(dest)) throw new IOException("Output already exists"); if(c.Confirm()) { using var z=ZipFile.Open(dest,ZipArchiveMode.Create); foreach(var f in c.Files()) z.CreateEntryFromFile(f,Path.GetRelativePath(c.Root,f)); } });
}
}
