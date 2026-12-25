using System.Diagnostics;
using System.Text.Json;
using System.Net;
using System.Net.Sockets;
static class MediaIntegrationCommands {
 static string Arg(string[] a,int i,string label){if(i<a.Length&&!string.IsNullOrWhiteSpace(a[i]))return a[i];if(Console.IsInputRedirected)throw new ArgumentException(label);Console.Write(label+": ");var s=Console.ReadLine();return string.IsNullOrWhiteSpace(s)?throw new ArgumentException(label):s;}
 static string PathArg(Context c,string[] a,int i,string label)=>Path.GetFullPath(Arg(a,i,label),c.Root);
 static string Source(Context c,string[] a,int i){var f=PathArg(c,a,i,"Input file");if(!File.Exists(f))throw new FileNotFoundException(f);return f;}
 static string Output(Context c,string[] a,int i){var f=PathArg(c,a,i,"New output file");if(File.Exists(f)||Directory.Exists(f))throw new IOException("Output exists: "+f);return f;}
 static void Run(Context c,string exe,params string[] args){Console.WriteLine(exe+" "+string.Join(" ",args.Select(x=>JsonSerializer.Serialize(x))));if(!c.Confirm())return;var psi=new ProcessStartInfo(exe){WorkingDirectory=c.Root,UseShellExecute=false};foreach(var x in args)psi.ArgumentList.Add(x);using var p=Process.Start(psi)??throw new IOException("Cannot start "+exe);p.WaitForExit();if(p.ExitCode!=0)throw new IOException(exe+" exited "+p.ExitCode);}
 public static IEnumerable<ICommand> Create(){
yield return new Command("media-convert","Media | Convert audio, video or image",(c,a)=>{var f=Source(c,a,0);var o=Output(c,a,1);Run(c,"ffmpeg","-n","-i",f,o);});
yield return new Command("audio-extract","Media | Extract audio",(c,a)=>{var f=Source(c,a,0);var o=Output(c,a,1);Run(c,"ffmpeg","-n","-i",f,"-vn",o);});
yield return new Command("video-compress","Media | Compress video to H.264",(c,a)=>{var f=Source(c,a,0);var o=Output(c,a,1);Run(c,"ffmpeg","-n","-i",f,"-c:v","libx264","-crf","23","-preset","medium","-c:a","aac",o);});
yield return new Command("image-resize","Media | Resize image by width",(c,a)=>{var f=Source(c,a,0);var o=Output(c,a,1);if(!int.TryParse(Arg(a,2,"Width"),out var w)||w<1||w>16000)throw new ArgumentException("Invalid width");Run(c,"ffmpeg","-n","-i",f,"-vf",$"scale={w}:-1","-frames:v","1",o);});
}
}
