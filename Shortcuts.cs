using System.Text.Json;
static class Shortcuts {
 record Entry(string Name,string[] Args,string Root,bool Dry);
 record Preset(string Name,string Command,string[] Args);
 static string Store=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BESkit","shortcuts");
 static List<T> Load<T>(string name){var p=Path.Combine(Store,name+".json");return File.Exists(p)?JsonSerializer.Deserialize<List<T>>(File.ReadAllText(p))??new():new();}
 static void Save<T>(string name,List<T> items){Directory.CreateDirectory(Store);var p=Path.Combine(Store,name+".json");var tmp=p+Guid.NewGuid().ToString("N");try{File.WriteAllText(tmp,JsonSerializer.Serialize(items));File.Move(tmp,p,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
 static List<ICommand> commands=new();
 public static void Init(List<ICommand> list)=>commands=list;
 static ICommand Resolve(string name)=>commands.FirstOrDefault(x=>x.Name==name&&!IsShortcut(x.Name))??throw new ArgumentException("Unknown or unsupported command: "+name);
 static bool IsShortcut(string name)=>name.StartsWith("favorite-")||name.StartsWith("preset-")||name is "recent" or "repeat-last";
 // Do not persist arbitrary command arguments automatically: they may contain private text.
 public static void Record(ICommand cmd,Context c,string[] args){if(c.Dry||IsShortcut(cmd.Name))return;try{var list=Load<Entry>("recent");list.Insert(0,new(cmd.Name,Array.Empty<string>(),c.Root,c.Dry));Save("recent",list.Take(30).ToList());}catch(Exception e){Console.Error.WriteLine("Recent history unavailable: "+e.Message);}}
 static string Arg(string[] a,int i,string label)=>i<a.Length?a[i]:Console.IsInputRedirected?throw new ArgumentException("Missing "+label):FileUi.Prompt(label);
 static void Run(string name,Context c,string[] args){var cmd=Resolve(name);cmd.Run(c,args);Record(cmd,c,args);}
 static string? Pick(string title,Context c,string[] names){if(Console.IsInputRedirected)throw new InvalidOperationException("Interactive terminal required");var i=Menu.Choose(title,c.Root,names);return i<0?null:names[i];}
 public static IEnumerable<ICommand> Create(){
 yield return new Command("favorite-add","Automation | Add favorite command",(c,a)=>{var n=Arg(a,0,"Command");Resolve(n);var list=Load<string>("favorites");if(!list.Contains(n)&&!c.Dry){list.Add(n);Save("favorites",list);}});
 yield return new Command("favorite-remove","Automation | Remove favorite command",(c,a)=>{var n=Arg(a,0,"Command");var list=Load<string>("favorites");if(!c.Dry&&list.Remove(n))Save("favorites",list);});
 yield return new Command("favorite-list","Automation | List favorite commands",(c,a)=>{foreach(var n in Load<string>("favorites"))Console.WriteLine(n);});
 yield return new Command("favorite-run","Automation | Launch favorite command",(c,a)=>{var n=a.Length>0?a[0]:Pick("Favorites",c,Load<string>("favorites").ToArray());if(n!=null){if(!Load<string>("favorites").Contains(n))throw new ArgumentException("Not a favorite");Run(n,c,a.Skip(1).ToArray());}});
 yield return new Command("recent","Automation | Recent command launches",(c,a)=>{foreach(var e in Load<Entry>("recent"))Console.WriteLine(e.Name+" | "+e.Root);});
 yield return new Command("repeat-last","Automation | Reopen last command",(c,a)=>{var e=Load<Entry>("recent").FirstOrDefault()??throw new InvalidOperationException("No recent command");Console.WriteLine("Reopen "+e.Name+" in "+c.Root+"; enter parameters again.");Run(e.Name,c,a);});
 yield return new Command("preset-save","Automation | Save explicit command arguments",(c,a)=>{var n=Arg(a,0,"Preset name");var cmd=Arg(a,1,"Command");Resolve(cmd);var parameters=a.Length>=2?a.Skip(2).ToArray():Array.Empty<string>();if(a.Length<2)Console.WriteLine("Interactive preset saves command only; use CLI to save arguments.");Console.WriteLine("Preset arguments are stored as plain text. Do not include secrets.");var list=Load<Preset>("presets");if(list.Any(x=>x.Name==n))throw new ArgumentException("Preset already exists");if(c.Confirm()){list.Add(new(n,cmd,parameters));Save("presets",list);}});
 yield return new Command("preset-list","Automation | List saved presets",(c,a)=>{foreach(var p in Load<Preset>("presets"))Console.WriteLine(p.Name+" | "+p.Command);});
 yield return new Command("preset-run","Automation | Run saved preset",(c,a)=>{var list=Load<Preset>("presets");var n=a.Length>0?a[0]:Pick("Presets",c,list.Select(x=>x.Name).ToArray());if(n==null)return;var p=list.FirstOrDefault(x=>x.Name==n)??throw new ArgumentException("Unknown preset");Console.WriteLine("Run "+p.Command+" in "+c.Root);Run(p.Command,c,p.Args);});
 yield return new Command("preset-remove","Automation | Remove saved preset",(c,a)=>{var n=Arg(a,0,"Preset name");var list=Load<Preset>("presets");if(c.Confirm()){list.RemoveAll(x=>x.Name==n);Save("presets",list);}});
 }
}
