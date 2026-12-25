using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

static class GitBasicCommands {
    static string Arg(string[] a,int i,string prompt) { if(i<a.Length) return a[i]; if(Console.IsInputRedirected) throw new ArgumentException("Missing argument: "+prompt); return FileUi.Prompt(prompt); }
    static string Required(string s) => string.IsNullOrWhiteSpace(s)?throw new ArgumentException("Value required"):s;
    public static IEnumerable<ICommand> Create(){
yield return new Command("git-status","Git | Repository status",(c,a)=> { var repos=c.Dirs().Where(d=>Directory.Exists(Path.Combine(d,".git"))||File.Exists(Path.Combine(d,".git"))).ToList(); if(Directory.Exists(Path.Combine(c.Root,".git"))) repos.Insert(0,c.Root); foreach(var r in repos) { Console.WriteLine(r); var psi=new ProcessStartInfo("git") { WorkingDirectory=r,UseShellExecute=false }; psi.ArgumentList.Add("status"); psi.ArgumentList.Add("--short"); psi.ArgumentList.Add("--branch"); using var proc=Process.Start(psi); proc?.WaitForExit(); } });
}
}
