using System.Diagnostics;
using System.Text.Json;
using System.Net;
using System.Net.Sockets;
static class SystemIntegrationCommands {
 static string Arg(string[] a,int i,string label){if(i<a.Length&&!string.IsNullOrWhiteSpace(a[i]))return a[i];if(Console.IsInputRedirected)throw new ArgumentException(label);Console.Write(label+": ");var s=Console.ReadLine();return string.IsNullOrWhiteSpace(s)?throw new ArgumentException(label):s;}
 static string PathArg(Context c,string[] a,int i,string label)=>Path.GetFullPath(Arg(a,i,label),c.Root);
 static string Source(Context c,string[] a,int i){var f=PathArg(c,a,i,"Input file");if(!File.Exists(f))throw new FileNotFoundException(f);return f;}
 static string Output(Context c,string[] a,int i){var f=PathArg(c,a,i,"New output file");if(File.Exists(f)||Directory.Exists(f))throw new IOException("Output exists: "+f);return f;}
 static void Run(Context c,string exe,params string[] args){Console.WriteLine(exe+" "+string.Join(" ",args.Select(x=>JsonSerializer.Serialize(x))));if(!c.Confirm())return;var psi=new ProcessStartInfo(exe){WorkingDirectory=c.Root,UseShellExecute=false};foreach(var x in args)psi.ArgumentList.Add(x);using var p=Process.Start(psi)??throw new IOException("Cannot start "+exe);p.WaitForExit();if(p.ExitCode!=0)throw new IOException(exe+" exited "+p.ExitCode);}
 public static IEnumerable<ICommand> Create(){
yield return new Command("system-info","System | System information",(c,a)=>{Console.WriteLine($"{Environment.OSVersion}\nCPU threads: {Environment.ProcessorCount}\n64 bit: {Environment.Is64BitOperatingSystem}\n.NET: {Environment.Version}");foreach(var d in DriveInfo.GetDrives().Where(d=>d.IsReady))Console.WriteLine($"{d.Name} {d.AvailableFreeSpace/1073741824.0:F1} GiB free");});
yield return new Command("doctor","System | Check optional dependencies",(c,a)=>{foreach(var exe in new[]{"git","dotnet","ffmpeg","qpdf","soffice"}){var found=(Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator).Select(d=>Path.Combine(d.Trim('"'),exe+".exe")).FirstOrDefault(File.Exists);if(exe=="soffice"&&found==null){var f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"LibreOffice","program","soffice.com");if(File.Exists(f))found=f;}Console.WriteLine(exe+": "+(found??"not found"));}});
}
}
