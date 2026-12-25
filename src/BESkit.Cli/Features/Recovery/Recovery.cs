using System.Text.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
static class Recovery {
    record Entry(string Original,string Stored,string? UpdatedHash=null);
    record Batch(string Id,DateTime Created,string Operation,List<Entry> Entries);
    static string Home=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BESkit","recovery");
    static string Arg(string[] a,int i,string prompt){if(i<a.Length)return a[i];if(Console.IsInputRedirected)throw new ArgumentException("Missing "+prompt);return FileUi.Prompt(prompt);}
    static string Hash(string f){using var s=File.OpenRead(f);return Convert.ToHexString(SHA256.HashData(s));}
    static void Save(string path,Batch b){var tmp=path+".tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(b,new JsonSerializerOptions{WriteIndented=true}));File.Move(tmp,path,true);}
    public static void Move(Context c,string operation,IEnumerable<(string From,string To)> items){
        var plan=items.ToArray();var targets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        FileUi.Preview(operation,plan.Length);
        foreach(var x in plan){FileOrganizationCommands.CheckParents(x.From);FileOrganizationCommands.CheckParents(x.To);if((!File.Exists(x.From)&&!Directory.Exists(x.From))||File.Exists(x.To)||Directory.Exists(x.To)||!targets.Add(x.To))throw new IOException("Invalid or conflicting move: "+x.To);Console.WriteLine(x.From+" -> "+x.To);}
        if(plan.Length==0||!c.Confirm())return;
        var id=Guid.NewGuid().ToString("N");var dir=Path.Combine(Home,id);Directory.CreateDirectory(dir);var manifest=Path.Combine(dir,"manifest.json");var b=new Batch(id,DateTime.UtcNow,operation,plan.Select(x=>new Entry(x.From,x.To)).ToList());Save(manifest,b);
        int completed=0; foreach(var x in plan){Directory.CreateDirectory(Path.GetDirectoryName(x.To)!);Transfer(x.From,x.To);FileUi.Progress(++completed,plan.Length);}
        FileUi.Result(completed);
        Console.WriteLine("Recovery ID: "+id);
    }
    public static void Replace(List<(string File,byte[] Original,byte[] Updated)> plan){
        var id=Guid.NewGuid().ToString("N");var dir=Path.Combine(Home,id);Directory.CreateDirectory(dir);
        var entries=new List<Entry>();
        for(int i=0;i<plan.Count;i++){
            var x=plan[i];if(!File.ReadAllBytes(x.File).SequenceEqual(x.Original))throw new IOException("File changed: "+x.File);
            var backup=Path.Combine(dir,i+".bak");File.WriteAllBytes(backup,x.Original);
            entries.Add(new Entry(x.File,backup,Convert.ToHexString(SHA256.HashData(x.Updated))));
        }
        Save(Path.Combine(dir,"manifest.json"),new Batch(id,DateTime.UtcNow,"replace",entries));
        Console.WriteLine("Recovery ID: "+id);
        foreach(var x in plan){if(!File.ReadAllBytes(x.File).SequenceEqual(x.Original))throw new IOException("File changed: "+x.File);AtomicWrite(x.File,x.Updated);}
    }
    static void AtomicWrite(string file,byte[] bytes){var tmp=Path.Combine(Path.GetDirectoryName(file)!,Guid.NewGuid().ToString("N")+".tmp");try{File.WriteAllBytes(tmp,bytes);File.Replace(tmp,file,null);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
    static void RestoreReplacement(Context c,Batch b){
        var pending=new List<Entry>();
        foreach(var x in b.Entries){if(!File.Exists(x.Stored)||!File.Exists(x.Original))throw new IOException("Missing file: "+x.Original);var current=Hash(x.Original);if(current==Hash(x.Stored))continue;if(current!=x.UpdatedHash)throw new IOException("File modified since replacement: "+x.Original);pending.Add(x);Console.WriteLine("Restore: "+x.Original);}
        if(pending.Count==0||!c.Confirm())return;
        foreach(var x in pending){if(Hash(x.Original)!=x.UpdatedHash)throw new IOException("File changed: "+x.Original);AtomicWrite(x.Original,File.ReadAllBytes(x.Stored));}
    }
    static void Transfer(string from,string to){
        if(Directory.Exists(from)) Directory.Move(from,to); else File.Move(from,to);
    }
    public static void Quarantine(Context c,string operation,IEnumerable<string> paths){
        // Keep directory moves on the same volume, with a dedicated sibling storage directory.
        var dest=Path.Combine(c.Root,".beskit-recovery",Guid.NewGuid().ToString("N"));
        Move(c,operation,paths.Select(f=>(f,Path.Combine(dest,Path.GetRelativePath(c.Root,f)))));
    }
    static IEnumerable<Batch> History(){if(!Directory.Exists(Home))yield break;foreach(var f in Directory.EnumerateFiles(Home,"manifest.json",SearchOption.AllDirectories)){var b=JsonSerializer.Deserialize<Batch>(File.ReadAllText(f));if(b!=null)yield return b;}}
    public static IEnumerable<ICommand> Create(){
        yield return new Command("history","Recovery | List recoverable operations",(c,a)=>{foreach(var b in History().OrderByDescending(x=>x.Created))Console.WriteLine($"{b.Id} {b.Created:u} {b.Operation} ({b.Entries.Count} files)");});
        yield return new Command("undo","Recovery | Restore files by operation ID",(c,a)=>{var id=Arg(a,0,"Operation ID");var b=History().SingleOrDefault(x=>x.Id==id)??throw new ArgumentException("Unknown ID");if(b.Operation=="replace"){RestoreReplacement(c,b);return;}var pending=b.Entries.Where(x=>(File.Exists(x.Stored)||Directory.Exists(x.Stored))).ToArray();foreach(var x in pending){if(File.Exists(x.Original)||Directory.Exists(x.Original))throw new IOException("Restore collision: "+x.Original);Console.WriteLine(x.Stored+" -> "+x.Original);}if(pending.Length==0||!c.Confirm())return;foreach(var x in pending){Directory.CreateDirectory(Path.GetDirectoryName(x.Original)!);Transfer(x.Stored,x.Original);}});
        yield return new Command("quarantine","Files | Move matching files to recovery storage",(c,a)=>{var ext=Arg(a,0,"Extension (e.g. .bak)");if(!Regex.IsMatch(ext,@"^\.[a-zA-Z0-9]+$"))throw new ArgumentException("Specify one extension");Quarantine(c,"quarantine",c.Files().Where(f=>Path.GetExtension(f).Equals(ext,StringComparison.OrdinalIgnoreCase)));});
        yield return new Command("sort","Files | Sort top-level files by extension",(c,a)=>{var files=Directory.EnumerateFiles(c.Root,"*",new EnumerationOptions{AttributesToSkip=FileAttributes.ReparsePoint}).ToArray();Move(c,"sort",files.Select(f=>(f,Path.Combine(c.Root,"Sorted",string.IsNullOrEmpty(Path.GetExtension(f))?"no-extension":Path.GetExtension(f).TrimStart('.').ToLowerInvariant(),Path.GetFileName(f)))));});
        yield return new Command("checksum","Files | SHA-256 checksum",(c,a)=>{var f=Path.GetFullPath(Arg(a,0,"File"),c.Root);Console.WriteLine(Hash(f)+"  "+f);});
        yield return new Command("compare","Files | Compare two directories by content",(c,a)=>{var other=Path.GetFullPath(Arg(a,0,"Other directory"),c.Root);var left=c.Files().ToDictionary(f=>Path.GetRelativePath(c.Root,f),StringComparer.OrdinalIgnoreCase);var right=new Context(other,true).Files().ToDictionary(f=>Path.GetRelativePath(other,f),StringComparer.OrdinalIgnoreCase);foreach(var k in left.Keys.Union(right.Keys,StringComparer.OrdinalIgnoreCase).OrderBy(x=>x)){if(!left.TryGetValue(k,out var l))Console.WriteLine("RIGHT ONLY "+k);else if(!right.TryGetValue(k,out var r))Console.WriteLine("LEFT ONLY  "+k);else if(new FileInfo(l).Length!=new FileInfo(r).Length||Hash(l)!=Hash(r))Console.WriteLine("DIFFERENT  "+k);}});
        foreach(var enable in new[]{false,true})yield return new Command(enable?"revit-enable":"revit-disable",enable?"Revit | Enable add-in":"Revit | Disable add-in",(c,a)=>{var year=Arg(a,0,"Revit year");var name=Arg(a,1,"Manifest filename (e.g. Plugin.addin)");if(!Regex.IsMatch(year,@"^20\d{2}$")||Path.GetFileName(name)!=name||!name.EndsWith(".addin",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Invalid year or manifest name");if(System.Diagnostics.Process.GetProcessesByName("Revit").Length>0)throw new InvalidOperationException("Close Revit first");var f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Autodesk","Revit","Addins",year,name);Move(c,enable?"revit-enable":"revit-disable",new[]{enable?(f+".disabled",f):(f,f+".disabled")});});
    }
}
