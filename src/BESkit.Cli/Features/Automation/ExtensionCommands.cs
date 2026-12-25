using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
static class ExtensionCommands {
 static string Home => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BESkit","modules");
 static readonly Dictionary<string,string> Packages = new(StringComparer.OrdinalIgnoreCase) { ["git"]="Git.Git", ["ffmpeg"]="Gyan.FFmpeg", ["qpdf"]="QPDF.QPDF", ["libreoffice"]="TheDocumentFoundation.LibreOffice" };
 static string Arg(string[] a,int i,string prompt) { if(i<a.Length)return a[i]; if(Console.IsInputRedirected)throw new ArgumentException(prompt); Console.Write(prompt+": "); return Console.ReadLine()??""; }
 static void Run(Context c,string exe,params string[] args) { Console.WriteLine(exe+" "+JsonSerializer.Serialize(args)); if(!c.Confirm())return; var psi=new ProcessStartInfo(exe){WorkingDirectory=c.Root,UseShellExecute=false}; foreach(var x in args)psi.ArgumentList.Add(x); using var p=Process.Start(psi)??throw new IOException("Cannot start process");p.WaitForExit();if(p.ExitCode!=0)throw new IOException("Exit code: "+p.ExitCode); }
 static string Module(string name) { if(!Regex.IsMatch(name,@"^[a-zA-Z0-9][a-zA-Z0-9_-]{0,63}$"))throw new ArgumentException("Invalid module name");return Path.Combine(Home,name+".ps1"); }
 public static IEnumerable<ICommand> Create(){
 yield return new Command("deps-install","System | Install optional dependency",(c,a)=>{var key=Arg(a,0,"git / ffmpeg / qpdf / libreoffice");if(!Packages.TryGetValue(key,out var id))throw new ArgumentException("Unknown dependency");Run(c,"winget","install","--exact","--id",id,"--source","winget");});
 yield return new Command("module-list","Automation | List installed modules",(c,a)=>{if(Directory.Exists(Home))foreach(var f in Directory.GetFiles(Home,"*.ps1"))Console.WriteLine(Path.GetFileNameWithoutExtension(f));});
 yield return new Command("module-add","Automation | Install trusted local PowerShell module",(c,a)=>{var f=Path.GetFullPath(Arg(a,0,"Local .ps1 file"),c.Root);if(!File.Exists(f)||!Path.GetExtension(f).Equals(".ps1",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Expected .ps1 file");var dest=Module(Path.GetFileNameWithoutExtension(f));Console.WriteLine(f+" -> "+dest+" (only install trusted code)");if(!c.Confirm())return;Directory.CreateDirectory(Home);File.Copy(f,dest,false);});
 yield return new Command("module-run","Automation | Run trusted PowerShell module",(c,a)=>{var f=Module(Arg(a,0,"Module name"));if(!File.Exists(f))throw new FileNotFoundException(f);Run(c,"powershell.exe",new[]{"-NoProfile","-File",f}.Concat(a.Skip(1)).ToArray());});
 yield return new Command("module-remove","Automation | Remove installed module",(c,a)=>{var f=Module(Arg(a,0,"Module name"));Console.WriteLine(f);if(c.Confirm())File.Delete(f);});
 }
}
