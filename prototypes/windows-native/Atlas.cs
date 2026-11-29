using System.Drawing.Drawing2D;
using System.Text.Json;
namespace Birdblob.NativePrototype;
internal sealed class Atlas:IDisposable
{
    private readonly JsonDocument manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"assets/game/manifest.json")));
    private readonly Dictionary<string,Bitmap> sheets=[];
    public (Bitmap image,int frame) Frame(Motion motion)
    {
        var animations=manifest.RootElement.GetProperty(motion.Species).GetProperty("animations");
        var definition=animations.TryGetProperty(motion.State,out var state)?state:animations.GetProperty("idle");
        var file=definition.GetProperty("file").GetString()!;
        if(!sheets.TryGetValue(file,out var bitmap)){bitmap=new Bitmap(Path.Combine(AppContext.BaseDirectory,file.TrimStart('/').Replace('/',Path.DirectorySeparatorChar)));sheets.Add(file,bitmap);}
        int count=definition.GetProperty("frameCount").GetInt32(),frame=(int)(motion.Elapsed*definition.GetProperty("fps").GetDouble());
        return(bitmap,definition.GetProperty("loop").GetBoolean()?frame%count:Math.Min(count-1,frame));
    }
    public void Draw(Graphics graphics,Motion motion,int scale,int top)
    {
        var (image,frame)=Frame(motion);graphics.InterpolationMode=InterpolationMode.NearestNeighbor;graphics.PixelOffsetMode=PixelOffsetMode.Half;
        var saved=graphics.Save();
        if(motion.Direction<0){graphics.TranslateTransform(96*scale,0);graphics.ScaleTransform(-1,1);}
        graphics.DrawImage(image,new Rectangle(0,top,96*scale,96*scale),frame*96,0,96,96,GraphicsUnit.Pixel);graphics.Restore(saved);
    }
    public int LoadedSheets=>sheets.Count;
    public void Dispose(){foreach(var image in sheets.Values)image.Dispose();manifest.Dispose();}
}
