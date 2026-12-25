record Context(string Root,bool Dry,FileFilter? Filter=null) {
    public IEnumerable<string> Dirs() {
        var pending=new Stack<string>(); pending.Push(Root);
        while(pending.Count>0){var dir=pending.Pop();foreach(var d in Directory.EnumerateDirectories(dir,"*",new EnumerationOptions{AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false})){
            if(new[]{".beskit-recovery",".git"}.Contains(Path.GetFileName(d),StringComparer.OrdinalIgnoreCase))continue;
            if(Filter!=null && Path.GetRelativePath(Root,d).Split(Path.DirectorySeparatorChar).Length>Filter.Depth)continue;
            yield return d;pending.Push(d);
        }}
    }
    public IEnumerable<string> Files() => new[]{Root}.Concat(Dirs()).SelectMany(d=>Directory.EnumerateFiles(d,"*",new EnumerationOptions{AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false})).Where(f=>Filter==null||Filter.Accept(f));
    public bool Confirm() {
        if (Dry || Console.IsInputRedirected) return false;
        Console.Write("Apply changes? [y/N]: ");
        var key = Console.ReadKey(true);
        bool accepted = key.KeyChar is 'y' or 'Y';
        Console.WriteLine(accepted ? "y" : "n");
        return accepted;
    }
}
