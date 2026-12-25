using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

static class SearchBasicCommands {
    static string Arg(string[] a,int i,string prompt) { if(i<a.Length) return a[i]; if(Console.IsInputRedirected) throw new ArgumentException("Missing argument: "+prompt); return FileUi.Prompt(prompt); }
    static string Required(string s) => string.IsNullOrWhiteSpace(s)?throw new ArgumentException("Value required"):s;
    public static IEnumerable<ICommand> Create(){
yield return new Command("find","Search | Find files by name",(c,a)=> { var q=Required(Arg(a,0,"Name contains")); foreach(var f in c.Files().Where(x=>Path.GetFileName(x).Contains(q,StringComparison.OrdinalIgnoreCase))) Console.WriteLine(f); });
yield return new Command("grep","Search | Find text in files",(c,a)=> { var q=Required(Arg(a,0,"Text")); var ext=Required(Arg(a,1,"Extension (e.g. .cs)")); foreach(var f in c.Files().Where(x=>Path.GetExtension(x).Equals(ext,StringComparison.OrdinalIgnoreCase))) { try { int n=0; foreach(var line in File.ReadLines(f)) { n++; if(line.Contains(q,StringComparison.OrdinalIgnoreCase)) Console.WriteLine($"{f}:{n}: {line}"); } } catch(IOException e) { Console.WriteLine(e.Message); } } });
}
}
