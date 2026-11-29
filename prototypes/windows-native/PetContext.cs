using System.Diagnostics;using System.Text.Json;
namespace Birdblob.NativePrototype;
internal sealed class PetContext:ApplicationContext
{
    private readonly Atlas atlas=new();private readonly List<BirdWindow> birds=[];private readonly Random random=new(8714);
    private readonly NotifyIcon tray;private readonly Icon icon;private readonly System.Windows.Forms.Timer timer=new(){Interval=16};private readonly Stopwatch clock=Stopwatch.StartNew();
    private readonly string? directory;private readonly List<object> events=[];private double last,nextReport,accumulated;private readonly int exitAfter;private bool hidden,exiting;
    public PetContext(string[] args)
    {
        directory=args.FirstOrDefault(s=>s.StartsWith("--diagnostics-dir="))?[18..];if(directory is not null)Directory.CreateDirectory(directory);
        int count=int.TryParse(args.FirstOrDefault(s=>s.StartsWith("--birds="))?[8..],out var n)?Math.Clamp(n,1,6):2;
        exitAfter=int.TryParse(args.FirstOrDefault(s=>s.StartsWith("--exit-after="))?[13..],out var limit)?limit:0;
        icon=new Icon(Path.Combine(AppContext.BaseDirectory,"icon.ico"));tray=new NotifyIcon{Icon=icon,Text="Birdblob native prototype · 独立测试",Visible=true};
        var menu=new ContextMenuStrip();menu.Items.Add("叫小鸟回来",null,(_,_)=>ShowAll());menu.Items.Add("添加乌鸦",null,(_,_)=>Add("crow"));menu.Items.Add("添加夜鹭",null,(_,_)=>Add("heron"));menu.Items.Add("暂时隐藏",null,(_,_)=>HideAll());menu.Items.Add("退出原型",null,(_,_)=>ExitThread());tray.ContextMenuStrip=menu;tray.DoubleClick+=(_,_)=>ShowAll();
        for(int i=0;i<count;i++)Add(i%2==0?"crow":"heron");
        timer.Tick+=(_,_)=>Tick();timer.Start();Report();
    }
    private void Log(string kind,BirdWindow bird){events.Add(new{at=clock.Elapsed.TotalSeconds,kind,species=bird.Bird.Species,bird=birds.IndexOf(bird)});if(events.Count>500)events.RemoveAt(0);Report();}
    private void Add(string species)
    {
        if(birds.Count>=6)return;var area=Screen.PrimaryScreen!.WorkingArea;var dpi=96f;
        // GetDpiForSystem matches the primary work-area coordinates in this prototype.
        dpi=NativeDpi.GetDpiForSystem()/96f;var home=new PointF(area.Left+area.Width*(birds.Count+1)/7f,area.Bottom-30*dpi);
        var motion=new Motion(species,area,dpi,home,random);var fit=motion.Fit(home);motion.X=fit.X;motion.Y=fit.Y;motion.Home=fit;
        var bird=new BirdWindow(motion,atlas,Log,HideAll,()=>Add("crow"),()=>Add("heron"),ExitThread);birds.Add(bird);if(!hidden){bird.Show();bird.Render(clock.Elapsed.TotalSeconds);if(directory is not null)bird.SaveFrame(Path.Combine(directory,"bird-"+birds.Count+".png"));}Report();
    }
    private void HideAll(){hidden=true;timer.Stop();foreach(var bird in birds)bird.Hide();Report();}
    private void ShowAll(){hidden=false;last=clock.Elapsed.TotalSeconds;foreach(var bird in birds)bird.Show();timer.Start();Report();}
    private void Tick()
    {
        var now=clock.Elapsed.TotalSeconds;var dt=last==0?0:now-last;last=now;
        accumulated+=Math.Min(.1,dt);var steps=Math.Min(3,(int)(accumulated*30));if(steps>0)accumulated-=steps/30d;
        foreach(var bird in birds){if(steps>0)bird.Bird.Tick(steps/30d);if(steps>0||bird.Bird.Dragging)bird.Render(now);}
        if(now>=nextReport){nextReport=now+1;Report();}
        if(exitAfter>0&&now>=exitAfter)ExitThread();
    }
    private void Report()
    {
        if(directory is null)return;
        var report=new{prototype=true,productionStorageAccess=false,pid=Environment.ProcessId,seconds=clock.Elapsed.TotalSeconds,hidden,loadedSheets=atlas.LoadedSheets,birds=birds.Select((b,i)=>new{id=i,species=b.Bird.Species,state=b.Bird.State,b.Bird.X,b.Bird.Y,b.Clicks,b.Drags,b.Cancelled,b.Presents,visible=b.Visible}),events};
        File.WriteAllText(Path.Combine(directory,"state.json"),JsonSerializer.Serialize(report));
    }
    protected override void ExitThreadCore(){if(exiting)return;exiting=true;timer.Stop();foreach(var bird in birds)bird.CancelPointer();Report();foreach(var bird in birds)bird.Close();birds.Clear();tray.Visible=false;tray.ContextMenuStrip?.Dispose();tray.Dispose();icon.Dispose();timer.Dispose();atlas.Dispose();base.ExitThreadCore();}
}
internal static partial class NativeDpi{[System.Runtime.InteropServices.LibraryImport("user32.dll")]internal static partial uint GetDpiForSystem();}
