namespace Birdblob.NativePrototype;
// Deliberately independent core: never reads the real game's profiles or storage.
internal sealed class Motion(string species,Rectangle area,float dpi,PointF home,Random random)
{
    public readonly string Species=species;
    public readonly float Dpi=dpi;
    public readonly Rectangle Area=area;
    public PointF Home=home;
    public float X=home.X,Y=home.Y;
    public int Direction=1;
    public string State="idle";
    public double Elapsed,Duration=3;
    public bool Dragging;
    private PointF start=home,end=home;
    public PointF Fit(PointF p)=>new(Math.Clamp(p.X,Area.Left+78*Dpi,Area.Right-78*Dpi),Math.Clamp(p.Y,Area.Top+330*Dpi,Math.Max(Area.Top+330*Dpi,Area.Bottom-18*Dpi)));
    public void Start(string action,PointF? target=null)
    {
        Dragging=false;start=new(X,Y);
        end=Fit(target??new PointF(Home.X+(float)(random.NextDouble()-.5)*220*Dpi,Home.Y+(float)(random.NextDouble()-.5)*100*Dpi));
        if(action=="hop")end=Fit(new PointF(X+Math.Clamp(end.X-X,-28*Dpi,28*Dpi),Y));
        Direction=end.X>=X?1:-1;
        State=action=="fly"?"takeoff":action;Elapsed=0;
        Duration=action switch{"walk"=>Math.Max(.2,Distance(start,end)/(26*Dpi)),"hop"=>.7,"fly"=>.7,_=>3};
    }
    private static double Distance(PointF a,PointF b)=>Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Y-b.Y,2));
    public void Drag(PointF p){var fit=Fit(p);X=fit.X;Y=fit.Y;State="dragged";Elapsed=0;Dragging=true;}
    public void Release(){if(!Dragging)return;Dragging=false;start=new(X,Y);end=Fit(new(X,Y+12*Dpi));Home=end;State="land";Elapsed=0;Duration=.4;}
    public void Tick(double dt,bool autonomous=true)
    {
        if(Dragging)return;Elapsed+=Math.Clamp(dt,0,.1);var t=(float)Math.Clamp(Elapsed/Duration,0,1);
        if(State is "walk" or "hop" or "fly" or "land")
        {
            var u=State=="land"?1-MathF.Pow(1-t,3):t;
            X=start.X+(end.X-start.X)*u;Y=start.Y+(end.Y-start.Y)*u;
            var lift=State=="hop"?18*Dpi:State=="fly"?Math.Min(100*Dpi,Math.Min(start.Y,end.Y)-(Area.Top+330*Dpi)):0;
            Y-=Math.Max(0,lift)*MathF.Sin(MathF.PI*t);
        }
        if(Elapsed<Duration)return;
        if(State=="takeoff"){State="fly";Elapsed=0;Duration=Math.Max(1.8,Distance(start,end)/(90*Dpi));return;}
        if(State=="fly"){X=end.X;Y=end.Y;start=end;State="land";Elapsed=0;Duration=.55;return;}
        if(State!="idle"){State="idle";Elapsed=0;Duration=2+random.NextDouble()*5;return;}
        if(!autonomous){Elapsed=0;return;}
        var next=random.NextDouble();Start(next<.5?"walk":next<.8?"hop":"fly");
    }
}
