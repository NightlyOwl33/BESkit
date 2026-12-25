using System.Diagnostics;
using System.Text.Json;
using System.Net;
using System.Net.Sockets;
static class ConversionIntegrationCommands {
 static string Arg(string[] a,int i,string label){if(i<a.Length&&!string.IsNullOrWhiteSpace(a[i]))return a[i];if(Console.IsInputRedirected)throw new ArgumentException(label);Console.Write(label+": ");var s=Console.ReadLine();return string.IsNullOrWhiteSpace(s)?throw new ArgumentException(label):s;}
 static string PathArg(Context c,string[] a,int i,string label)=>Path.GetFullPath(Arg(a,i,label),c.Root);
 static string Source(Context c,string[] a,int i){var f=PathArg(c,a,i,"Input file");if(!File.Exists(f))throw new FileNotFoundException(f);return f;}
 static string Output(Context c,string[] a,int i){var f=PathArg(c,a,i,"New output file");if(File.Exists(f)||Directory.Exists(f))throw new IOException("Output exists: "+f);return f;}
 static void Run(Context c,string exe,params string[] args){Console.WriteLine(exe+" "+string.Join(" ",args.Select(x=>JsonSerializer.Serialize(x))));if(!c.Confirm())return;var psi=new ProcessStartInfo(exe){WorkingDirectory=c.Root,UseShellExecute=false};foreach(var x in args)psi.ArgumentList.Add(x);using var p=Process.Start(psi)??throw new IOException("Cannot start "+exe);p.WaitForExit();if(p.ExitCode!=0)throw new IOException(exe+" exited "+p.ExitCode);}
 public static IEnumerable<ICommand> Create(){
yield return new Command("pdf-merge","Conversion | Merge two PDF files",(c,a)=>{var x=Source(c,a,0);var y=Source(c,a,1);var o=Output(c,a,2);Run(c,"qpdf","--empty","--pages",x,y,"--",o);});
yield return new Command("pdf-pages","Conversion | Extract PDF page range",(c,a)=>{var f=Source(c,a,0);var pages=Arg(a,1,"Page range (e.g. 1-3)");if(!System.Text.RegularExpressions.Regex.IsMatch(pages,@"^\d+(-\d+)?(,\d+(-\d+)?)*$"))throw new ArgumentException("Invalid range");var o=Output(c,a,2);Run(c,"qpdf","--empty","--pages",f,pages,"--",o);});
yield return new Command("office-pdf","Conversion | Convert Office document to PDF",(c,a)=>{var f=Source(c,a,0);var d=PathArg(c,a,1,"Existing output directory");if(!Directory.Exists(d))throw new DirectoryNotFoundException(d);if(File.Exists(Path.Combine(d,Path.GetFileNameWithoutExtension(f)+".pdf")))throw new IOException("PDF already exists");var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"LibreOffice","program","soffice.com");Run(c,File.Exists(exe)?exe:"soffice","--headless","--convert-to","pdf","--outdir",d,f);});
}
}
