using System.IO.Enumeration;
using System.Security.Cryptography;
using System.Text.Json;
static class ManagedCopyCommands {
    record Item(string Path,string Hash);
    record Batch(string Id,List<Item> Items);
    static string Home=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BESkit","copies");
    static string Arg(string[] a,int i,string label)=>i<a.Length?a[i]:Console.IsInputRedirected?throw new ArgumentException("Missing "+label):FileUi.Prompt(label);
    static string Hash(string f){using var s=File.OpenRead(f);return Convert.ToHexString(SHA256.HashData(s));}
    static bool Inside(string a,string b)=>a.Equals(b,StringComparison.OrdinalIgnoreCase)||a.StartsWith(Path.TrimEndingDirectorySeparator(b)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
    static void Save(Batch b){var f=Path.Combine(Home,b.Id+".json");File.WriteAllText(f+".tmp",JsonSerializer.Serialize(b));File.Move(f+".tmp",f,true);}
    static string[] Select(Context c,string pattern)=>c.Files().Where(f=>FileSystemName.MatchesSimpleExpression(pattern,Path.GetFileName(f),true)).OrderBy(f=>f,StringComparer.OrdinalIgnoreCase).ToArray();
    static void Copy(Context c,IEnumerable<(string From,string To)> candidates,string policy){
        if(policy is not ("stop" or "skip" or "rename"))throw new ArgumentException("Policy: stop, skip, rename");
        var plan=new List<(string From,string To)>();var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool Exists(string p)=>used.Contains(p)||File.Exists(p)||Directory.Exists(p);
        foreach(var x in candidates){FileOrganizationCommands.CheckParents(x.From);FileOrganizationCommands.CheckParents(x.To);var t=x.To;
            if(Exists(t)){if(policy=="stop")throw new IOException("Conflict: "+t);if(policy=="skip"){Console.WriteLine("SKIP "+t);continue;}int i=1;do{t=Path.Combine(Path.GetDirectoryName(x.To)!,Path.GetFileNameWithoutExtension(x.To)+" ("+(i++)+ ")"+Path.GetExtension(x.To));}while(Exists(t));}
            used.Add(t);plan.Add((x.From,t));}
        FileUi.Preview("Managed copy",plan.Count);foreach(var x in plan)Console.WriteLine(x.From+" -> "+x.To);
        if(plan.Count==0||!c.Confirm())return;
        Directory.CreateDirectory(Home);var b=new Batch(Guid.NewGuid().ToString("N"),new());Save(b);Console.WriteLine("Copy recovery ID: "+b.Id);
        foreach(var x in plan){FileOrganizationCommands.CheckParents(x.From);FileOrganizationCommands.CheckParents(x.To);Directory.CreateDirectory(Path.GetDirectoryName(x.To)!);var hash=Hash(x.From);File.Copy(x.From,x.To,false);if(Hash(x.To)!=hash)throw new IOException("Source changed during copy: "+x.To);b.Items.Add(new Item(x.To,hash));Save(b);FileUi.Progress(b.Items.Count,plan.Count);}FileUi.Result(b.Items.Count);
    }
    public static IEnumerable<ICommand> Create(){
        yield return new Command("copy-managed","Copy | Copy with conflict policy and recovery",(c,a)=>{var fs=Select(c,Arg(a,0,"Pattern"));var d=Path.GetFullPath(Arg(a,1,"Destination"),c.Root);if(Inside(d,c.Root)||Inside(c.Root,d))throw new IOException("Folders must not overlap");var p=Arg(a,2,"Conflict policy (stop/skip/rename)");Copy(c,fs.Select(f=>(f,Path.Combine(d,Path.GetRelativePath(c.Root,f)))),p);});
        yield return new Command("duplicate-files","Copy | Create numbered copies next to originals",(c,a)=>{var fs=Select(c,Arg(a,0,"Pattern"));var n=int.Parse(Arg(a,1,"Copies per file"));if(n<1||n>100)throw new ArgumentException("Copies must be 1-100");Copy(c,fs.SelectMany(f=>Enumerable.Range(1,n).Select(i=>(f,Path.Combine(Path.GetDirectoryName(f)!,Path.GetFileNameWithoutExtension(f)+"_copy"+i+Path.GetExtension(f))))),"rename");});
        yield return new Command("copy-history","Recovery | List managed copy batches",(c,a)=>{if(!Directory.Exists(Home))return;foreach(var f in Directory.GetFiles(Home,"*.json")){var b=JsonSerializer.Deserialize<Batch>(File.ReadAllText(f));if(b!=null)Console.WriteLine(b.Id+" | "+b.Items.Count+" copies");}});
        yield return new Command("copy-undo","Recovery | Quarantine unchanged copies by ID",(c,a)=>{var id=Arg(a,0,"Copy recovery ID");if(!Guid.TryParseExact(id,"N",out _))throw new ArgumentException("Invalid ID");var b=JsonSerializer.Deserialize<Batch>(File.ReadAllText(Path.Combine(Home,id+".json")))??throw new IOException("Invalid manifest");var plan=new List<(string From,string To)>();foreach(var x in b.Items){FileOrganizationCommands.CheckParents(x.Path);if(!File.Exists(x.Path))continue;if(Hash(x.Path)!=x.Hash)throw new IOException("Copy modified: "+x.Path);plan.Add((x.Path,Path.Combine(Path.GetDirectoryName(x.Path)!,".beskit-recovery",id,Path.GetFileName(x.Path))));}Recovery.Move(c,"copy-undo",plan);});
        yield return new Command("find-by-size","File analysis | Find files within byte range",(c,a)=>{var min=long.Parse(Arg(a,0,"Minimum bytes"));var max=long.Parse(Arg(a,1,"Maximum bytes"));if(min<0||max<min)throw new ArgumentException("Invalid range");foreach(var f in c.Files().Select(f=>new FileInfo(f)).Where(f=>f.Length>=min&&f.Length<=max).OrderByDescending(f=>f.Length))Console.WriteLine($"{f.Length,14:N0}  {f.FullName}");});
        yield return new Command("find-by-date","File analysis | Find files modified within UTC date range",(c,a)=>{var from=DateOnly.ParseExact(Arg(a,0,"From yyyy-MM-dd"),"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);var to=DateOnly.ParseExact(Arg(a,1,"To yyyy-MM-dd"),"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);if(to<from)throw new ArgumentException("Invalid range");foreach(var f in c.Files().Select(f=>new FileInfo(f)).Where(f=>DateOnly.FromDateTime(f.LastWriteTimeUtc)>=from&&DateOnly.FromDateTime(f.LastWriteTimeUtc)<=to))Console.WriteLine($"{f.LastWriteTimeUtc:u}  {f.FullName}");});
    }
}
