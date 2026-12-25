static class Menu {
    static string Fit(string s,int n) => n<=0?"":s.Length>n?(n==1?"…":s[..(n-1)]+"…"):s.PadRight(n);
    static void Paint(string s,ConsoleColor fg=ConsoleColor.Gray,ConsoleColor bg=ConsoleColor.Black)=>TerminalUi.Paint(s,fg,bg);
    static readonly (string Section,string Category,string[] Names)[] Layout = {
        ("Files and folders","Rename","rename rename-prefix rename-suffix rename-number rename-regex rename-spaces change-extension rename-folders rename-template rename-trim rename-case".Split(' ')),
        ("Files and folders","Copy and move","bulk-copy bulk-move flatten-copy flatten-move pick-move merge-folders copy-managed copy-replace duplicate-files duplicate-folders".Split(' ')),
        ("Files and folders","Create and organize","mkdir-list mkdir-number folder-per-file split-folders clone-tree sort sort-date sort-size sort-type".Split(' ')),
        ("Files and folders","Cleanup","empty quarantine bulk-remove remove-zero remove-old remove-duplicates pick-remove".Split(' ')),
        ("Files and folders","Find and inspect","browse file-table find list-pattern filter-files tree size duplicates same-name missing-extension long-paths extension-stats folder-sizes inventory checksum verify-readable find-empty-folders find-hidden find-by-size find-by-date hash-list find-readonly find-large-folders".Split(' ')),
        ("Files and folders","Attributes and dates","attributes touch-date".Split(' ')),
        ("Files and folders","Backup and comparison","compare sync-plan backup-new copy-missing sync-missing sync-changed backup-versioned".Split(' ')),
        ("Files and folders","Text content","grep replace".Split(' ')),
        ("Files and folders","Archives","zip unzip zip-folders zip-verify unzip-batch".Split(' ')),
        ("Documents and media","Documents","office-pdf pdf-merge pdf-pages".Split(' ')),
        ("Documents and media","Media","media-convert audio-extract video-compress image-resize".Split(' ')),
        ("Developer tools","Development","projects clean lines build".Split(' ')),
        ("Developer tools","Git","git-status git-fetch git-pull git-branches git-diff".Split(' ')),
        ("Developer tools","Revit","revit-backups revit-addins revit-journals revit-cache revit-enable revit-disable".Split(' ')),
        ("Windows and network","System","processes system-info".Split(' ')),
        ("Windows and network","Network","ports dns tcp-test".Split(' ')),
        ("BESkit tools","Recovery","history undo copy-history copy-undo replace-history replace-undo".Split(' ')),
        ("BESkit tools","Shortcuts","favorite-add favorite-remove favorite-list favorite-run recent repeat-last preset-save preset-list preset-run preset-remove".Split(' ')),
        ("BESkit tools","Automation","workflow module-list module-add module-run module-remove".Split(' ')),
        ("BESkit tools","Settings","language theme doctor deps-install".Split(' ')),
    };
    static string? lastCommand;
    public static IEnumerable<(string Section,string Category,ICommand Command)> Catalog(List<ICommand> commands){
        var used=new HashSet<string>();
        foreach(var group in Layout) foreach(var name in group.Names){var cmd=commands.FirstOrDefault(c=>c.Name==name);if(cmd!=null&&used.Add(name))yield return (group.Section,group.Category,cmd);}
        foreach(var cmd in commands)if(used.Add(cmd.Name))yield return ("BESkit tools","Other",cmd);
    }
    public static ICommand? Dashboard(string root,List<ICommand> commands,bool dry,ref int category,ref int selected){
        var catalog=Catalog(commands).ToArray();var sections=catalog.GroupBy(x=>x.Section).ToArray();
        int section=0,sub=0,op=0,focus=0;bool search=false;string query="";
        if(lastCommand!=null){for(int i=0;i<sections.Length;i++){var cats=sections[i].GroupBy(x=>x.Category).ToArray();for(int j=0;j<cats.Length;j++){int k=Array.FindIndex(cats[j].ToArray(),x=>x.Command.Name==lastCommand);if(k>=0){section=i;sub=j;op=k;focus=2;}}}}
        try{Console.CursorVisible=false;while(true){
            var cats=sections[section].GroupBy(x=>x.Category).ToArray();sub=Math.Clamp(sub,0,cats.Length-1);
            var items=(search?catalog.Where(x=>(x.Command.Name+" "+x.Command.Description+" "+Settings.CommandLabel(x.Command)+" "+Settings.Label(x.Section)+" "+Settings.Label(x.Category)).Contains(query,StringComparison.OrdinalIgnoreCase)):cats[sub]).ToArray();op=Math.Clamp(op,0,Math.Max(0,items.Length-1));
            int w=Math.Max(1,Console.WindowWidth-1),h=Console.WindowHeight;
            Console.Clear();Paint(Fit(" BESkit / 3.3.0  |  "+(dry?"DRY RUN":"READY"),w),ConsoleColor.White,ConsoleColor.DarkBlue);Console.WriteLine();Paint(Fit(" PATH  "+root,w),ConsoleColor.Cyan);Console.WriteLine();
            Paint(Fit(search?" SEARCH: "+query:Settings.Label(sections[section].Key)+" / "+Settings.Label(cats[sub].Key),w),ConsoleColor.Cyan);Console.WriteLine();
            string[][] columns={sections.Select(x=>Settings.Label(x.Key)).ToArray(),cats.Select(x=>Settings.Label(x.Key)).ToArray(),items.Select(x=>Settings.CommandLabel(x.Command)).ToArray()};int[] indices={section,sub,op};
            int rows=Math.Max(1,h-7);bool wide=w>=95&&!search;int first=wide?0:search?2:focus;int last=wide?2:first;int[] widths=wide?new[]{w/4,w/4,w-2*(w/4)-6}:new[]{w,w,w};string[] headers={" SECTIONS"," CATEGORIES"," OPERATIONS"};
            for(int col=first;col<=last;col++){if(col>first)Paint(" │ ",ConsoleColor.DarkGray);Paint(Fit(headers[col],widths[col]),ConsoleColor.Cyan);}Console.WriteLine();
            for(int r=0;r<rows;r++){for(int col=first;col<=last;col++){if(col>first)Paint(" │ ",ConsoleColor.DarkGray);int index=Math.Max(0,indices[col]-rows+1)+r;bool active=index==indices[col]&&index<columns[col].Length;Paint(Fit(index<columns[col].Length?(active?" › ":"   ")+columns[col][index]:"",widths[col]),active?ConsoleColor.White:ConsoleColor.Gray,active?(focus==col||search?ConsoleColor.DarkCyan:ConsoleColor.DarkBlue):ConsoleColor.Black);}Console.WriteLine();}
            Paint(Fit(items.Length>0?" > beskit "+items[op].Command.Name:" No matching commands",w),ConsoleColor.Cyan);Console.WriteLine();Paint(Fit(search?" Type to search | Enter run | Esc close":" ↑↓ Navigate | Tab/←→ Level | Enter Select | / Search | Esc Back",w),ConsoleColor.DarkGray);
            var key=Console.ReadKey(true);
            if(search){if(key.Key==ConsoleKey.Escape){search=false;op=0;}else if(key.Key==ConsoleKey.Backspace){if(query.Length>0)query=query[..^1];op=0;}else if(key.Key==ConsoleKey.Enter&&items.Length>0){lastCommand=items[op].Command.Name;return items[op].Command;}else if(key.Key==ConsoleKey.UpArrow)op--;else if(key.Key==ConsoleKey.DownArrow)op++;else if(!char.IsControl(key.KeyChar)){query+=key.KeyChar;op=0;}continue;}
            switch(key.Key){case ConsoleKey.Escape:if(focus==0)return null;focus--;break;case ConsoleKey.Tab:focus=(focus+1)%3;break;case ConsoleKey.LeftArrow:focus=Math.Max(0,focus-1);break;case ConsoleKey.RightArrow:focus=Math.Min(2,focus+1);break;case ConsoleKey.Enter:if(focus<2)focus++;else if(items.Length>0){lastCommand=items[op].Command.Name;return items[op].Command;}break;case ConsoleKey.UpArrow:case ConsoleKey.DownArrow:int delta=key.Key==ConsoleKey.UpArrow?-1:1;if(focus==0){section=Math.Clamp(section+delta,0,sections.Length-1);sub=op=0;}else if(focus==1){sub=Math.Clamp(sub+delta,0,cats.Length-1);op=0;}else op+=delta;break;default:if(key.KeyChar=='/'){search=true;query="";op=0;}break;}
        }}finally{Console.ResetColor();Console.CursorVisible=true;}
    }
    public static int Choose(string title,string root,string[] options){if(options.Length==0)return -1;int selected=0;while(true){Console.Clear();int w=Math.Max(1,Console.WindowWidth-1);Paint(Fit(" "+title,w),ConsoleColor.White,ConsoleColor.DarkBlue);Console.WriteLine();Paint(Fit(root,w),ConsoleColor.Cyan);Console.WriteLine();int count=Math.Max(1,Console.WindowHeight-5),start=Math.Max(0,selected-count+1);for(int i=start;i<Math.Min(options.Length,start+count);i++){Paint(Fit((i==selected?" › ":"   ")+options[i],w),ConsoleColor.White,i==selected?ConsoleColor.DarkCyan:ConsoleColor.Black);Console.WriteLine();}Console.WriteLine("Up/Down | Enter | Esc");switch(Console.ReadKey(true).Key){case ConsoleKey.Escape:return -1;case ConsoleKey.Enter:return selected;case ConsoleKey.UpArrow:selected=(selected+options.Length-1)%options.Length;break;case ConsoleKey.DownArrow:selected=(selected+1)%options.Length;break;}}}
    public static void Operation(ICommand command,string root,bool dry){Console.Clear();int w=Math.Max(1,Console.WindowWidth-1);Paint(Fit(" BESkit / "+Settings.CommandLabel(command),w),ConsoleColor.White,ConsoleColor.DarkBlue);Console.WriteLine();Paint(Fit(" PATH  "+root,w),ConsoleColor.Cyan);Console.WriteLine();Paint(Fit(" > beskit "+command.Name+(dry?" --dry-run":""),w),ConsoleColor.DarkGray);Console.WriteLine();Console.WriteLine();}
}
