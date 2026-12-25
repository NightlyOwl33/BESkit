using System.IO.Enumeration;
using System.Globalization;

sealed class FileFilter {
 public string? Include, Exclude, ExtensionCommands;
 public long Min=0, Max=long.MaxValue;
 public DateTime? After, Before;
 public int Depth=int.MaxValue;
 public bool Active;
 public static FileFilter Parse(List<string> args){
  var f=new FileFilter();
  for(int i=0;i<args.Count;){
   var key=args[i];
   if(key=="--"){args.RemoveAt(i);break;}
   if(key is not ("--include" or "--exclude" or "--ext" or "--min-bytes" or "--max-bytes" or "--after" or "--before" or "--depth")){i++;continue;}
   if(i+1>=args.Count)throw new ArgumentException("Missing value for "+key);
   var v=args[i+1]; if(string.IsNullOrWhiteSpace(v))throw new ArgumentException("Empty filter: "+key);
   switch(key){case "--include":f.Include=v;break;case "--exclude":f.Exclude=v;break;case "--ext":f.ExtensionCommands=v;break;case "--min-bytes":f.Min=long.Parse(v,CultureInfo.InvariantCulture);break;case "--max-bytes":f.Max=long.Parse(v,CultureInfo.InvariantCulture);break;case "--depth":f.Depth=int.Parse(v,CultureInfo.InvariantCulture);break;case "--after":f.After=DateTime.ParseExact(v,"yyyy-MM-dd",CultureInfo.InvariantCulture);break;case "--before":f.Before=DateTime.ParseExact(v,"yyyy-MM-dd",CultureInfo.InvariantCulture);break;}
   f.Active=true;args.RemoveRange(i,2);
  }
  if(f.Min<0||f.Max<f.Min||f.Depth<0||(f.After.HasValue&&f.Before.HasValue&&f.After.Value>f.Before.Value))throw new ArgumentException("Invalid filter range");return f;
 }
 static bool Matches(string patterns,string name)=>patterns.Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Any(p=>FileSystemName.MatchesSimpleExpression(p,name,true));
 public bool Accept(string path){var name=Path.GetFileName(path);if(Include!=null&&!Matches(Include,name)||Exclude!=null&&Matches(Exclude,name))return false;
 if(ExtensionCommands!=null&&!ExtensionCommands.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Any(e=>Path.GetExtension(path).Equals("."+e.TrimStart('.'),StringComparison.OrdinalIgnoreCase)))return false;
 var info=new FileInfo(path);return info.Length>=Min&&info.Length<=Max&&(!After.HasValue||info.LastWriteTime.Date>=After.Value)&&(!Before.HasValue||info.LastWriteTime.Date<=Before.Value);}
 public static readonly HashSet<string> Supported=new("find size list-pattern hash-list inventory grep replace rename rename-prefix rename-suffix rename-number rename-regex rename-spaces change-extension rename-template rename-trim rename-case bulk-copy bulk-move flatten-copy flatten-move bulk-remove remove-zero remove-old copy-managed copy-replace sync-changed duplicate-files find-by-size find-by-date extension-stats verify-readable".Split(' '),StringComparer.Ordinal);
}
