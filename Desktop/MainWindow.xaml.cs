using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Data;
namespace BESkit.Desktop;
public partial class MainWindow : Window {
    record OperationInfo(string Section,string Category,string Name,string Description,string[]? Fields);
    record Entry(string Name,string FullPath,long? Bytes,DateTime Modified,bool Folder);
    OperationInfo[] catalog=[]; OperationInfo? current; string root=Environment.CurrentDirectory; CancellationTokenSource? scan, preview;
    readonly List<TextBox> inputs=[];
    string Cli=>Path.Combine(AppContext.BaseDirectory,"beskit.exe");
    public MainWindow(){InitializeComponent(); Loaded+=async (_,_)=>await UpdateService.CheckAsync(false); Loaded+=async (_,_)=>{var args=Environment.GetCommandLineArgs(); if(args.Length>1)root=args[1]; await LoadFolder(root); try {catalog=JsonSerializer.Deserialize<OperationInfo[]>(await Capture(["--gui-catalog"],CancellationToken.None))??[]; BuildTree();}catch(Exception e){Status.Text=e.Message;}};}
    ProcessStartInfo StartInfo(IEnumerable<string> args,bool capture){var p=new ProcessStartInfo(Cli){UseShellExecute=false,WorkingDirectory=root,CreateNoWindow=capture,RedirectStandardOutput=capture,RedirectStandardError=capture,RedirectStandardInput=capture};foreach(var a in args)p.ArgumentList.Add(a);return p;}
    async Task<string> Capture(string[] args,CancellationToken ct){using var p=Process.Start(StartInfo(args,true))??throw new IOException("Cannot launch CLI");p.StandardInput.Close();using var reg=ct.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch{}});var stdout=p.StandardOutput.ReadToEndAsync(ct);var stderr=p.StandardError.ReadToEndAsync(ct);await p.WaitForExitAsync(ct);var result=await stdout;var error=await stderr;if(p.ExitCode!=0)throw new IOException(error+result);return result;}
    async Task LoadFolder(string path){scan?.Cancel();var token=(scan=new()).Token;try{path=Path.GetFullPath(path);if(!Directory.Exists(path))throw new IOException("Folder not found");Status.Text="Scanning…";var rows=await Task.Run(()=>{var list=new List<Entry>();foreach(var f in new DirectoryInfo(path).EnumerateFileSystemInfos("*",new EnumerationOptions{IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint})){token.ThrowIfCancellationRequested();if(f.Name is ".git" or ".beskit-recovery")continue;list.Add(new(f.Name,f.FullName,f is FileInfo fi?fi.Length:null,f.LastWriteTime,f is DirectoryInfo));}return list.OrderByDescending(x=>x.Folder).ThenBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToArray();},token);if(token.IsCancellationRequested)return;root=path;PathBox.Text=root;Files.ItemsSource=rows;SearchFiles(this,null!);Status.Text=$"{rows.Length:N0} entries";}catch(OperationCanceledException){}catch(Exception e){Status.Text=e.Message;}}
    void BuildTree(){Catalog.Items.Clear();foreach(var section in catalog.Where(x=>(x.Name+" "+x.Description).Contains(CommandSearch.Text,StringComparison.OrdinalIgnoreCase)).GroupBy(x=>x.Section)){var s=new TreeViewItem{Header=section.Key,IsExpanded=CommandSearch.Text.Length>0||section.Key=="Files and folders"};foreach(var category in section.GroupBy(x=>x.Category)){var c=new TreeViewItem{Header=category.Key,IsExpanded=CommandSearch.Text.Length>0};foreach(var op in category)c.Items.Add(new TreeViewItem{Header=op.Name,Tag=op});s.Items.Add(c);}Catalog.Items.Add(s);}}
    void SearchCommands(object s,TextChangedEventArgs e){if(Catalog!=null)BuildTree();}
    void SearchFiles(object s,TextChangedEventArgs e){if(Files?.ItemsSource==null)return;CollectionViewSource.GetDefaultView(Files.ItemsSource).Filter=x=>x is Entry entry&&entry.Name.Contains(FileSearch.Text,StringComparison.OrdinalIgnoreCase);}
    void ChooseCommand(object s,RoutedPropertyChangedEventArgs<object> e){if(e.NewValue is not TreeViewItem {Tag:OperationInfo op})return;current=op;Operation.Text=op.Name;Description.Text=op.Description;Fields.Children.Clear();inputs.Clear();foreach(var field in op.Fields??[]){Fields.Children.Add(new TextBlock{Text=field});var box=new TextBox{Text=field=="Pattern"?"*":""};inputs.Add(box);Fields.Children.Add(box);}if(op.Fields==null)Fields.Children.Add(new TextBlock{Text="This operation uses console prompts.",TextWrapping=TextWrapping.Wrap});}
    string[] Args(bool dry){if(current==null)throw new InvalidOperationException("Select an operation");var args=new List<string>{current.Name};args.AddRange(inputs.Select(x=>x.Text));args.AddRange(["--path",root]);if(RootOnly.IsChecked==true)args.AddRange(["--depth","0"]);if(dry)args.Add("--dry-run");return args.ToArray();}
    // Only explicitly reviewed commands are allowed to run with redirected input in preview.
    static readonly HashSet<string> Previewable=["rename-prefix","rename-suffix","rename-number","rename-regex","rename-spaces","change-extension","rename-template","rename-trim","bulk-copy","bulk-move","flatten-copy","flatten-move","copy-managed","copy-replace","bulk-remove","remove-zero","remove-old","remove-duplicates","list-pattern","hash-list"];
    async void Preview_Click(object s,RoutedEventArgs e){if(current==null||!Previewable.Contains(current.Name)){Output.Text="Preview not available for this operation. Use console.";return;}preview?.Cancel();var ct=(preview=new()).Token;Preview.IsEnabled=false;try{Output.Text="Planning…";var result=await Capture(Args(true),ct);Output.Text=result;}catch(OperationCanceledException){Output.Text="Preview cancelled";}catch(Exception ex){Output.Text=ex.Message;}finally{Preview.IsEnabled=true;}}
    async void Updates_Click(object s,RoutedEventArgs e)=>await UpdateService.CheckAsync(true);
    void Cancel_Click(object s,RoutedEventArgs e)=>preview?.Cancel();
    void Terminal_Click(object s,RoutedEventArgs e){try{var args=Args(false);if(current?.Fields==null)args=[current!.Name,"--path",root];Process.Start(StartInfo(args,false));Status.Text="Operation opened in console; confirm with y when prompted.";}catch(Exception ex){Status.Text=ex.Message;}}
    async void Open_Click(object s,RoutedEventArgs e)=>await LoadFolder(PathBox.Text);
    async void Up_Click(object s,RoutedEventArgs e)=>await LoadFolder(Path.GetDirectoryName(root)??root);
    async void Path_KeyDown(object s,KeyEventArgs e){if(e.Key==Key.Enter)await LoadFolder(PathBox.Text);}
    async void Browse_Click(object s,RoutedEventArgs e){var dialog=new Microsoft.Win32.OpenFolderDialog{InitialDirectory=root};if(dialog.ShowDialog()==true)await LoadFolder(dialog.FolderName);}
    async void OpenEntry(object s,MouseButtonEventArgs e){if(Files.SelectedItem is Entry {Folder:true} entry)await LoadFolder(entry.FullPath);}
}
