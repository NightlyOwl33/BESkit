static class FileUi {
    static void Color(string text, ConsoleColor color) { if(Console.IsOutputRedirected){Console.Write(text);return;} var old=Console.ForegroundColor;try{Console.ForegroundColor=color;Console.Write(text);}finally{Console.ForegroundColor=old;} }
    public static string Prompt(string label){Color("  › ",ConsoleColor.Cyan);Console.Write(label+": ");return Console.ReadLine()??"";}
    public static void Preview(string operation,int count){Console.WriteLine();Color("  PLAN  ",ConsoleColor.Cyan);Console.WriteLine(operation+"  |  "+count+" items");Console.WriteLine(new string('─',Math.Min(60,Console.IsOutputRedirected?60:Math.Max(1,Console.WindowWidth-1))));}
    static System.Diagnostics.Stopwatch? timer;
    public static void Progress(int done,int total){
        if(Console.IsOutputRedirected)return;
        if(done<=1||timer==null)timer=System.Diagnostics.Stopwatch.StartNew();
        int filled=total<=0?20:Math.Clamp((int)(20L*done/total),0,20);
        var elapsed=timer.Elapsed.TotalSeconds;var rate=elapsed>0?done/elapsed:0;
        string eta=rate>0?TimeSpan.FromSeconds(Math.Min(864000,Math.Max(0,total-done)/rate)).ToString(@"hh\:mm\:ss"):"--";
        string line=$"  [{new string('█',filled)}{new string('░',20-filled)}] {done}/{total} | {rate:F1} items/s | ETA {eta}";
        int width=Math.Max(1,Console.WindowWidth-1);if(line.Length>width)line=line[..width];
        Console.Write('\r');Color(line.PadRight(width),ConsoleColor.Cyan);if(done>=total){Console.WriteLine();timer=null;}
    }
    public static void Result(int count){Color("  DONE  ",ConsoleColor.Green);Console.WriteLine($"{count} items completed");}
}
