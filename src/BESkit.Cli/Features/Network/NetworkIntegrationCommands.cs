using System.Diagnostics;
using System.Text.Json;
using System.Net;
using System.Net.Sockets;
static class NetworkIntegrationCommands {
 static string Arg(string[] a,int i,string label){if(i<a.Length&&!string.IsNullOrWhiteSpace(a[i]))return a[i];if(Console.IsInputRedirected)throw new ArgumentException(label);Console.Write(label+": ");var s=Console.ReadLine();return string.IsNullOrWhiteSpace(s)?throw new ArgumentException(label):s;}
 static string PathArg(Context c,string[] a,int i,string label)=>Path.GetFullPath(Arg(a,i,label),c.Root);
 static string Source(Context c,string[] a,int i){var f=PathArg(c,a,i,"Input file");if(!File.Exists(f))throw new FileNotFoundException(f);return f;}
 static string Output(Context c,string[] a,int i){var f=PathArg(c,a,i,"New output file");if(File.Exists(f)||Directory.Exists(f))throw new IOException("Output exists: "+f);return f;}
 static void Run(Context c,string exe,params string[] args){Console.WriteLine(exe+" "+string.Join(" ",args.Select(x=>JsonSerializer.Serialize(x))));if(!c.Confirm())return;var psi=new ProcessStartInfo(exe){WorkingDirectory=c.Root,UseShellExecute=false};foreach(var x in args)psi.ArgumentList.Add(x);using var p=Process.Start(psi)??throw new IOException("Cannot start "+exe);p.WaitForExit();if(p.ExitCode!=0)throw new IOException(exe+" exited "+p.ExitCode);}
 public static IEnumerable<ICommand> Create(){
yield return new Command("dns","Network | Resolve hostname",(c,a)=>{foreach(var ip in Dns.GetHostAddresses(Arg(a,0,"Hostname")))Console.WriteLine(ip);});
yield return new Command("tcp-test","Network | Test TCP connection",(c,a)=>{var host=Arg(a,0,"Hostname");if(!int.TryParse(Arg(a,1,"Port"),out var port)||port<1||port>65535)throw new ArgumentException("Invalid port");using var client=new TcpClient();using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(5));client.ConnectAsync(host,port,timeout.Token).AsTask().GetAwaiter().GetResult();Console.WriteLine("Connected");});
}
}
