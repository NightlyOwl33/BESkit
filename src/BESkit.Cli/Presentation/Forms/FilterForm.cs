static class FilterForm {
    static readonly (string Label,string Flag)[] Fields = {
        ("Include masks (; separated)","--include"),("Exclude masks (; separated)","--exclude"),
        ("ExtensionCommands (comma separated)","--ext"),("Minimum bytes","--min-bytes"),("Maximum bytes","--max-bytes"),
        ("Modified on or after (yyyy-MM-dd)","--after"),("Modified on or before (yyyy-MM-dd)","--before"),("Maximum depth (0 = current folder)","--depth")
    };
    public static FileFilter? Read(){
        var values=new string[Fields.Length]; Array.Fill(values, "");
        while(true){
            var options=new[]{"Continue to operation"}.Concat(Fields.Select((f,i)=>f.Label+": "+(values[i].Length==0?"(any)":values[i]))).Concat(new[]{"Reset filters","Cancel"}).ToArray();
            int choice=Menu.Choose("File selection filters", "Optional filters / Enter to edit / Esc to cancel",options);
            if(choice<0||choice==Fields.Length+2)return null;
            if(choice==Fields.Length+1){Array.Fill(values,"");continue;}
            if(choice==0){
                var args=new List<string>();for(int i=0;i<Fields.Length;i++)if(values[i].Length>0){args.Add(Fields[i].Flag);args.Add(values[i]);}
                try{var result=FileFilter.Parse(args);Console.Clear();Console.WriteLine("File selection: "+(result.Active?string.Join(" ",Fields.Select((f,i)=>values[i].Length==0?"":f.Flag+"="+values[i]).Where(x=>x.Length>0)):"All matching files"));return result;}
                catch(Exception e){Console.WriteLine(e.Message);Console.WriteLine("Press any key to edit filters");Console.ReadKey(true);continue;}
            }
            values[choice-1]=FileUi.Prompt(Fields[choice-1].Label+" (blank clears)").Trim();
        }
    }
}
