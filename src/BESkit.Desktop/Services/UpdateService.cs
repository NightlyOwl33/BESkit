using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
namespace BESkit.Desktop;
internal static class UpdateService {
 static int checking;
 static readonly HttpClient Http = new(){Timeout=TimeSpan.FromMinutes(5)};
 static UpdateService(){Http.DefaultRequestHeaders.UserAgent.ParseAdd("BESkit/"+typeof(UpdateService).Assembly.GetName().Version!.ToString(3));}
 internal static async Task CheckAsync(bool manual){
  if(Interlocked.Exchange(ref checking,1)!=0)return;
  try {
   var config=Path.Combine(AppContext.BaseDirectory,"release-repository.txt");
   if(!File.Exists(config)){if(manual)MessageBox.Show("Release repository is not configured.","BESkit");return;}
   var repo=(await File.ReadAllTextAsync(config)).Trim();
   if(!Regex.IsMatch(repo,@"\A[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+\z"))throw new IOException("Invalid release repository");
   using var doc=JsonDocument.Parse(await Http.GetStringAsync($"https://api.github.com/repos/{repo}/releases/latest"));
   var release=doc.RootElement;
   if(!Version.TryParse(release.GetProperty("tag_name").GetString()?.TrimStart('v'),out var version)||version<=new Version(typeof(UpdateService).Assembly.GetName().Version!.ToString(3))){if(manual)MessageBox.Show("No newer stable release found.","BESkit");return;}
   const string name="BESkit-Setup-win-x64.exe";
   string Asset(string n){foreach(var a in release.GetProperty("assets").EnumerateArray())if(a.GetProperty("name").GetString()==n){var url=a.GetProperty("browser_download_url").GetString()!;if(!url.StartsWith($"https://github.com/{repo}/releases/download/",StringComparison.OrdinalIgnoreCase))throw new IOException("Unexpected download URL");return url;}throw new IOException("Missing asset: "+n);}
   var installer=Asset(name);var checksum=Asset(name+".sha256");
   if(MessageBox.Show($"BESkit {version} is available. Download and install? Close other BESkit windows first.","BESkit update",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   var hash=(await Http.GetStringAsync(checksum)).Trim();if(!Regex.IsMatch(hash,@"\A[0-9a-fA-F]{64}\z"))throw new IOException("Invalid checksum");
   var folder=Path.Combine(Path.GetTempPath(),"BESkit-update-"+Guid.NewGuid());Directory.CreateDirectory(folder);var file=Path.Combine(folder,name);
   try {using(var input=await Http.GetStreamAsync(installer))using(var output=File.Create(file))await input.CopyToAsync(output);using(var stream=File.OpenRead(file)){if(!Convert.ToHexString(await SHA256.HashDataAsync(stream)).Equals(hash,StringComparison.OrdinalIgnoreCase))throw new IOException("Checksum mismatch");}Process.Start(new ProcessStartInfo(file){UseShellExecute=true});Application.Current.Shutdown();}catch{Directory.Delete(folder,true);throw;}
  }catch(Exception ex){if(manual)MessageBox.Show(ex.Message,"BESkit update");} finally { Interlocked.Exchange(ref checking,0); }
 }
}
