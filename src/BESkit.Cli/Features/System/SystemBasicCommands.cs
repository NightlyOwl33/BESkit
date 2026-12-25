using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

static class SystemBasicCommands {
    static string Arg(string[] a,int i,string prompt) { if(i<a.Length) return a[i]; if(Console.IsInputRedirected) throw new ArgumentException("Missing argument: "+prompt); return FileUi.Prompt(prompt); }
    static string Required(string s) => string.IsNullOrWhiteSpace(s)?throw new ArgumentException("Value required"):s;
    public static IEnumerable<ICommand> Create(){
yield return new Command("processes","System | Running processes",(c,a)=> { foreach(var p in Process.GetProcesses().OrderBy(x=>x.ProcessName)) { using(p) Console.WriteLine($"{p.Id,7} {p.ProcessName}"); } });
}
}
