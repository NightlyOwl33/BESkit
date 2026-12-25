using System.Diagnostics;
using System.Security.Cryptography;
using System.IO.Compression;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
try {
    var a = args.ToList();
    if(a.Count>0 && a[0]=="gui") { var exe=Path.Combine(AppContext.BaseDirectory,"BESkit.Desktop.exe"); var psi=new ProcessStartInfo(exe){UseShellExecute=false}; foreach(var arg in a.Skip(1))psi.ArgumentList.Add(arg); Process.Start(psi); return 0; }
    bool dry = a.Remove("--dry-run");
    string root = Environment.CurrentDirectory;
    int p = a.IndexOf("--path");
    if(p >= 0) { if(p+1 >= a.Count) throw new ArgumentException("Missing path"); root = a[p+1]; a.RemoveRange(p,2); }
    if(a.Count == 1 && Directory.Exists(a[0])) { root = a[0]; a.Clear(); }
    root = Path.GetFullPath(root);
    if(root.Split(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Any(x=>x.Equals(".beskit-recovery",StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("Recovery storage is not a working directory");
    if(!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
    for(string? check=root;check!=null;check=Path.GetDirectoryName(check)) if(File.GetAttributes(check).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked working directory: "+check);
    var commands = Modules.Create();
    commands.AddRange(ExtraModules.Create());
    commands.AddRange(Recovery.Create());
    commands.AddRange(FinalModules.Create());
    commands.AddRange(Settings.Create());
    commands.AddRange(Extensions.Create());
    commands.AddRange(BulkFiles.Create());
    commands.AddRange(AdvancedFiles.Create());
    commands.AddRange(MoreFiles.Create());
    commands.AddRange(SyncFiles.Create());
    commands.AddRange(ManagedCopy.Create());
    commands.AddRange(SafeSync.Create());
    commands.AddRange(FileExtras.Create());
    commands.AddRange(Shortcuts.Create());
    commands.AddRange(TerminalUi.Create());
    Shortcuts.Init(commands);
    TerminalUi.Register("rename-prefix",new[]{"Pattern","Prefix"});
    TerminalUi.Register("rename-suffix",new[]{"Pattern","Suffix"});
    TerminalUi.Register("rename-number",new[]{"Pattern","Base name","Start number"});
    TerminalUi.Register("rename-regex",new[]{"Pattern","Regex","Replacement"});
    TerminalUi.Register("rename-spaces",new[]{"Pattern","Replacement"});
    TerminalUi.Register("change-extension",new[]{"Pattern","New extension"});
    TerminalUi.Register("rename-folders",new[]{"Folder pattern","Old text","New text"});
    TerminalUi.Register("rename-template",new[]{"Pattern","Template"});
    TerminalUi.Register("rename-trim",new[]{"Pattern","First N","Last N"});
    TerminalUi.Register("bulk-copy",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("bulk-move",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("flatten-copy",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("flatten-move",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("sort-date",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("sort-size",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("sort-type",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("copy-replace",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("sync-changed",new[]{"Pattern","Destination directory"});
    TerminalUi.Register("copy-managed",new[]{"Pattern","Destination","Conflict policy (stop/skip/rename)"});
    TerminalUi.Register("duplicate-files",new[]{"Pattern","Copies per file"});
    TerminalUi.Register("bulk-remove",new[]{"Pattern"});
    TerminalUi.Register("remove-zero",new[]{"Pattern"});
    TerminalUi.Register("remove-old",new[]{"Pattern","Days"});
    TerminalUi.Register("remove-duplicates",new[]{"Pattern"});
    TerminalUi.Register("list-pattern",new[]{"Pattern"});
    TerminalUi.Register("mkdir-list",new[]{"List file"});
    TerminalUi.Register("mkdir-number",new[]{"Prefix","Count"});
    TerminalUi.Register("folder-per-file",new[]{"Pattern"});
    TerminalUi.Register("split-folders",new[]{"Pattern","Files per folder","New folder name"});
    TerminalUi.Register("long-paths",new[]{"Length"});
    TerminalUi.Register("verify-readable",new[]{"Pattern"});
    TerminalUi.Register("attributes",new[]{"Pattern","readonly/hidden","set/clear"});
    TerminalUi.Register("touch-date",new[]{"Pattern","created/modified","ISO date with timezone"});
    TerminalUi.Register("backup-new",new[]{"Destination","Pattern"});
    TerminalUi.Register("sync-missing",new[]{"Other folder","Pattern"});
    TerminalUi.Register("backup-versioned",new[]{"Backup folder","Pattern"});
    TerminalUi.Register("merge-folders",new[]{"Destination","Pattern"});
    TerminalUi.Register("unzip-batch",new[]{"Destination"});
    TerminalUi.Register("find-by-size",new[]{"Minimum bytes","Maximum bytes"});
    TerminalUi.Register("find-by-date",new[]{"From yyyy-MM-dd","To yyyy-MM-dd"});
    TerminalUi.Register("hash-list",new[]{"Pattern"});
    if(a.Count==1 && a[0]=="--gui-catalog") { Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(Menu.Catalog(commands).Select(x=>new {x.Section,x.Category,x.Command.Name,x.Command.Description,Fields=TerminalUi.GetFields(x.Command.Name)}))); return 0; }
    var filter = FileFilter.Parse(a);
    if(filter.Active && (a.Count==0 || !FileFilter.Supported.Contains(a[0]))) throw new ArgumentException("Filters require a supported direct file command. See --filter-help.");
    var ctx = new Context(root,dry,filter.Active?filter:null);
    if(a.Count > 0) {
        if(a[0] == "--filter-help") { Console.WriteLine("--include MASK[;MASK] --exclude MASK[;MASK] --ext pdf,txt --min-bytes N --max-bytes N --after yyyy-MM-dd --before yyyy-MM-dd --depth N (0 = root only)"); foreach(var name in FileFilter.Supported.Order()) Console.WriteLine(name); return 0; }
        if(a[0] == "--catalog") { foreach(var x in Menu.Catalog(commands)) Console.WriteLine($"{x.Section} | {x.Category} | {x.Command.Name}"); return 0; }
        if(a[0] == "--commands") { foreach(var c in commands) Console.WriteLine(c.Name); return 0; }
        if(a[0] is "--help" or "help") { foreach(var c in commands) Console.WriteLine($"{c.Name,-16} {c.Description}"); Console.WriteLine("beskit [command] [arguments] [--path DIRECTORY] [--dry-run]"); return 0; }
        if(a[0] == "--version") { Console.WriteLine("4.3.0"); return 0; }
        var cmd = commands.FirstOrDefault(c => c.Name == a[0]) ?? throw new ArgumentException("Unknown command. Use beskit help");
        cmd.Run(ctx,a.Skip(1).ToArray()); Shortcuts.Record(cmd,ctx,a.Skip(1).ToArray()); return 0;
    }
    if(Console.IsInputRedirected) throw new InvalidOperationException("Use a command in non-interactive mode.");
    int category=0,selected=0;
    while(true) {
        var command=Menu.Dashboard(root,commands,dry,ref category,ref selected);
        if(command==null)return 0;
        Menu.Operation(command,root,dry);
        try { var operationContext = ctx; if(FileFilter.Supported.Contains(command.Name)) { var chosen = FilterForm.Read(); if(chosen == null) continue; operationContext = ctx with { Filter = chosen.Active ? chosen : null }; } var parameters=TerminalUi.Parameters(command.Name,root); if(parameters==null)continue; Menu.Operation(command,root,dry); command.Run(operationContext,parameters); Shortcuts.Record(command,operationContext,parameters); } catch(Exception e) { Console.ForegroundColor=ConsoleColor.Red; Console.WriteLine(e.Message); Console.ResetColor(); }
        Console.WriteLine(); Console.WriteLine(Settings.Label("Press any key to return...")); Console.ReadKey(true);
    }
} catch(Exception e) { Console.Error.WriteLine(e.Message); return 1; }
