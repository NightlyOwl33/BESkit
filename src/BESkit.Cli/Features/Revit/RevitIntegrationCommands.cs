using System.Diagnostics;
using System.Text.Json;
using System.Net;
using System.Net.Sockets;
static class RevitIntegrationCommands {
 static string Arg(string[] a,int i,string label){if(i<a.Length&&!string.IsNullOrWhiteSpace(a[i]))return a[i];if(Console.IsInputRedirected)throw new ArgumentException(label);Console.Write(label+": ");var s=Console.ReadLine();return string.IsNullOrWhiteSpace(s)?throw new ArgumentException(label):s;}
 static string PathArg(Context c,string[] a,int i,string label)=>Path.GetFullPath(Arg(a,i,label),c.Root);
 static string Source(Context c,string[] a,int i){var f=PathArg(c,a,i,"Input file");if(!File.Exists(f))throw new FileNotFoundException(f);return f;}
 static string Output(Context c,string[] a,int i){var f=PathArg(c,a,i,"New output file");if(File.Exists(f)||Directory.Exists(f))throw new IOException("Output exists: "+f);return f;}
 static void Run(Context c,string exe,params string[] args){Console.WriteLine(exe+" "+string.Join(" ",args.Select(x=>JsonSerializer.Serialize(x))));if(!c.Confirm())return;var psi=new ProcessStartInfo(exe){WorkingDirectory=c.Root,UseShellExecute=false};foreach(var x in args)psi.ArgumentList.Add(x);using var p=Process.Start(psi)??throw new IOException("Cannot start "+exe);p.WaitForExit();if(p.ExitCode!=0)throw new IOException(exe+" exited "+p.ExitCode);}
 public static IEnumerable<ICommand> Create(){
yield return new Command("revit-cache","Revit | Inspect collaboration cache size",(c,a)=>{var year=Arg(a,0,"Revit year");if(!System.Text.RegularExpressions.Regex.IsMatch(year,@"^20\d{2}$"))throw new ArgumentException("Invalid year");var d=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Autodesk","Revit","Autodesk Revit "+year,"CollaborationCache");Console.WriteLine(d);if(Directory.Exists(d))Console.WriteLine($"{new Context(d,true).Files().Sum(f=>new FileInfo(f).Length)/1048576.0:F1} MiB");});
}
}
