using System.Drawing.Drawing2D;using System.Drawing.Imaging;
namespace Birdblob.NativePrototype;
internal sealed class BirdWindow:Form
{
    public readonly Motion Bird;
    private readonly Atlas atlas;private readonly Action<string,BirdWindow> log;private readonly int scale,pad;
    private readonly Bitmap canvas;private readonly Graphics graphics;private readonly LayeredSurface surface;private readonly Font font;
    private string? speech;private double speechUntil;private string lastKey="";private Point lastLocation;
    private bool pressed,moved;private Point pressedAt;private PointF offset;
    public int Clicks,Drags,Cancelled;public long Presents;
    public BirdWindow(Motion bird,Atlas shared,Action<string,BirdWindow> logEvent,Action hide,Action addCrow,Action addHeron,Action quit)
    {
        Bird=bird;atlas=shared;log=logEvent;scale=Math.Max(1,(int)Math.Round(3*bird.Dpi));pad=(int)(72*bird.Dpi);
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size(96*scale,pad+96*scale);Text="Birdblob native prototype · "+bird.Species;
        canvas=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);graphics=Graphics.FromImage(canvas);surface=new LayeredSurface(Width,Height);font=new Font("Microsoft YaHei UI",12*bird.Dpi,GraphicsUnit.Pixel);
        var menu=new ContextMenuStrip();menu.Items.Add("Birdblob · 原生轻量原型").Enabled=false;
        foreach(var (text,action) in new[]{("走走","walk"),("蹦一下","hop"),("飞一圈","fly")}){var command=action;menu.Items.Add(text,null,(_,_)=>{CancelPointer();Bird.Start(command);Say(command=="fly"?"飞一小圈。":"走，去看看。",double.NaN);log("command:"+command,this);});}
        menu.Items.Add("添加乌鸦",null,(_,_)=>addCrow());menu.Items.Add("添加夜鹭",null,(_,_)=>addHeron());menu.Items.Add("暂时隐藏",null,(_,_)=>hide());menu.Items.Add("退出原型",null,(_,_)=>quit());ContextMenuStrip=menu;
        MouseDown+=(_,e)=>{if(e.Button!=MouseButtons.Left)return;pressed=true;moved=false;pressedAt=Cursor.Position;offset=new PointF(Bird.X-pressedAt.X,Bird.Y-pressedAt.Y);Capture=true;log("pointerdown",this);};
        MouseMove+=(_,_)=>{if(!pressed)return;var cursor=Cursor.Position;if(moved||Math.Abs(cursor.X-pressedAt.X)+Math.Abs(cursor.Y-pressedAt.Y)>6){moved=true;Bird.Drag(new(cursor.X+offset.X,cursor.Y+offset.Y));}};
        MouseUp+=(_,e)=>{if(e.Button==MouseButtons.Left)FinishPointer();};
        MouseCaptureChanged+=(_,_)=>{if(pressed&&!Capture)CancelPointer();};
        VisibleChanged+=(_,_)=>{if(!Visible)CancelPointer();};
    }
    protected override bool ShowWithoutActivation=>true;
    protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80000|0x8000000|0x80;return p;}}
    protected override void WndProc(ref Message message){if(message.Msg==0x21){message.Result=3;return;}base.WndProc(ref message);}
    private void FinishPointer(){if(!pressed)return;pressed=false;Capture=false;if(moved){Bird.Release();Drags++;log("release",this);}else{Clicks++;Say(Bird.Species=="crow"?"嘎？我在！":"……嗯？",double.NaN);log("click",this);}}
    public void CancelPointer(){if(!pressed)return;pressed=false;Capture=false;if(moved)Bird.Release();Cancelled++;log("cancel",this);}
    public void Say(string text,double now){speech=text;speechUntil=double.IsNaN(now)?-1:now+3;lastKey="";}
    public void Render(double now)
    {
        if(!Visible)return;if(speechUntil<0)speechUntil=now+3;if(speech is not null&&speechUntil<=now){speech=null;lastKey="";}
        var (image,frame)=atlas.Frame(Bird);var key=$"{Bird.State}:{frame}:{Bird.Direction}:{speech}";
        var location=new Point((int)Math.Round(Bird.X-48*scale),(int)Math.Round(Bird.Y-86*scale-pad));
        bool dirty=key!=lastKey;if(!dirty&&location==lastLocation)return;
        if(dirty)
        {
            graphics.Clear(Color.Transparent);atlas.Draw(graphics,Bird,scale,pad);
            if(speech is not null){var rect=new RectangleF(8*Bird.Dpi,8*Bird.Dpi,Width-16*Bird.Dpi,42*Bird.Dpi);graphics.SmoothingMode=SmoothingMode.AntiAlias;using var shape=new GraphicsPath();float r=12*Bird.Dpi;shape.AddArc(rect.Left,rect.Top,r,r,180,90);shape.AddArc(rect.Right-r,rect.Top,r,r,270,90);shape.AddArc(rect.Right-r,rect.Bottom-r,r,r,0,90);shape.AddArc(rect.Left,rect.Bottom-r,r,r,90,90);shape.CloseFigure();using var fill=new SolidBrush(Color.FromArgb(255,249,245,230));graphics.FillPath(fill,shape);using var outline=new Pen(Color.FromArgb(106,116,97),Math.Max(1,Bird.Dpi));graphics.DrawPath(outline,shape);using var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};graphics.DrawString(speech,font,Brushes.DarkSlateGray,rect,format);graphics.SmoothingMode=SmoothingMode.None;}
        }
        surface.Present(Handle,canvas,location,dirty);lastLocation=location;lastKey=key;Presents++;
    }
    public void SaveFrame(string path)=>canvas.Save(path,ImageFormat.Png);
    protected override void Dispose(bool disposing){if(disposing){CancelPointer();ContextMenuStrip?.Dispose();font.Dispose();graphics.Dispose();canvas.Dispose();surface.Dispose();}base.Dispose(disposing);}
}
