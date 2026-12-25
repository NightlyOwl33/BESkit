interface ICommand { string Name {get;} string Description {get;} void Run(Context c,string[] a); }
record Command(string Name,string Description,Action<Context,string[]> Action):ICommand { public void Run(Context c,string[] a)=>Action(c,a); }
