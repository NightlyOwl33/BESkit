using System.IO.Enumeration;
using System.Security.Cryptography;
static class FileMetadataCommands {
 static string Arg(string[] a,int i,string p)=>i<a.Length?a[i]:Console.IsInputRedirected?throw new ArgumentException("Missing "+p):FileUi.Prompt(p);
 static bool Match(string f,string p)=>FileSystemName.MatchesSimpleExpression(p,Path.GetFileName(f),true);
 static string Hash(string f){using var s=File.OpenRead(f);return Convert.ToHexString(SHA256.HashData(s));}
 public static IEnumerable<ICommand> Create(){
 yield return new Command("rename-case","Rename | Change filename case (upper/lower)",(c,a)=>{
 var p=Arg(a,0,"Pattern");var mode=Arg(a,1,"Case (upper/lower)");if(mode is not ("upper" or "lower"))throw new ArgumentException("Invalid case");
 var plan=c.Files().Where(f=>Match(f,p)).Select(f=>(From:f,To:Path.Combine(Path.GetDirectoryName(f)!,mode=="upper"?Path.GetFileName(f).ToUpperInvariant():Path.GetFileName(f).ToLowerInvariant()))).Where(x=>x.From!=x.To).ToArray();
 var targets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);FileUi.Preview("Change case",plan.Length);
 foreach(var x in plan){FileOrganizationCommands.CheckParents(x.From);if(!targets.Add(x.To)||Directory.Exists(x.To)||Directory.EnumerateFiles(Path.GetDirectoryName(x.From)!).Any(f=>f!=x.From&&f.Equals(x.To,StringComparison.OrdinalIgnoreCase)))throw new IOException("Conflict: "+x.To);Console.WriteLine(x.From+" -> "+x.To);}
 if(plan.Length==0||!c.Confirm())return;int done=0;foreach(var x in plan){var tmp=Path.Combine(Path.GetDirectoryName(x.From)!,Guid.NewGuid().ToString("N")+".beskit-tmp");File.Move(x.From,tmp);try{File.Move(tmp,x.To);}catch{File.Move(tmp,x.From);throw;}FileUi.Progress(++done,plan.Length);}FileUi.Result(done);
 });
 yield return new Command("duplicate-folders","Copy | Duplicate matching top-level folders",(c,a)=>{
 var p=Arg(a,0,"Folder pattern");var n=int.Parse(Arg(a,1,"Copies per folder (1-20)"));if(n<1||n>20)throw new ArgumentException("Invalid count");
 var plan=new List<(string From,string To,string[] Dirs,string[] Files)>();foreach(var d in c.Dirs().Where(d=>Path.GetDirectoryName(d)==c.Root&&Match(d,p)).ToArray()){var sub=new Context(d,true);var ds=sub.Dirs().ToArray();var fs=sub.Files().ToArray();for(int i=1;i<=n;i++){var t=d+"_copy"+i;if(File.Exists(t)||Directory.Exists(t))throw new IOException("Conflict: "+t);plan.Add((d,t,ds,fs));}}
 FileUi.Preview("Duplicate folders",plan.Count);foreach(var x in plan)Console.WriteLine(x.From+" -> "+x.To+" ("+x.Files.Length+" files)");if(plan.Count==0||!c.Confirm())return;int done=0;foreach(var x in plan){FileOrganizationCommands.CheckParents(x.To);if(File.Exists(x.To)||Directory.Exists(x.To))throw new IOException("Conflict: "+x.To);Directory.CreateDirectory(x.To);foreach(var d in x.Dirs){FileOrganizationCommands.CheckParents(d);var t=Path.Combine(x.To,Path.GetRelativePath(x.From,d));FileOrganizationCommands.CheckParents(t);Directory.CreateDirectory(t);}foreach(var f in x.Files){FileOrganizationCommands.CheckParents(f);var t=Path.Combine(x.To,Path.GetRelativePath(x.From,f));FileOrganizationCommands.CheckParents(t);File.Copy(f,t,false);}FileUi.Progress(++done,plan.Count);}FileUi.Result(done);
 });
 yield return new Command("hash-list","File analysis | List SHA-256 for matching files",(c,a)=>{var p=Arg(a,0,"Pattern");foreach(var f in c.Files().Where(f=>Match(f,p)).OrderBy(f=>f))Console.WriteLine(Hash(f)+"  "+Path.GetRelativePath(c.Root,f));});
 yield return new Command("find-readonly","File analysis | Find read-only files",(c,a)=>{foreach(var f in c.Files().Where(f=>File.GetAttributes(f).HasFlag(FileAttributes.ReadOnly)))Console.WriteLine(f);});
 yield return new Command("find-large-folders","File analysis | Find top-level folders above size threshold",(c,a)=>{var min=long.Parse(Arg(a,0,"Minimum bytes"));if(min<0)throw new ArgumentException("Invalid size");foreach(var d in c.Dirs().Where(d=>Path.GetDirectoryName(d)==c.Root)){var size=new Context(d,true).Files().Sum(f=>new FileInfo(f).Length);if(size>=min)Console.WriteLine($"{size,16:N0}  {d}");}});
 }
}
