namespace Birdblob.NativePrototype;
internal static class SelfTests
{
    public static void Run()
    {
        int checks=0;void Check(bool condition,string message){if(!condition)throw new InvalidOperationException(message);checks++;}
        using var atlas=new Atlas();
        foreach(var fps in new[]{30,60,120})foreach(var species in new[]{"crow","heron"})foreach(var action in new[]{"walk","hop","fly"})
        {
            var motion=new Motion(species,new Rectangle(0,0,1440,900),1,new PointF(500,700),new Random(1));motion.Start(action,new PointF(600,650));
            bool moving=false;for(int i=0;i<fps*15;i++){motion.Tick(1d/fps,false);moving|=motion.State!="idle";var frame=atlas.Frame(motion);Check(frame.frame>=0&&frame.frame*96<frame.image.Width,"valid atlas frame");Check(float.IsFinite(motion.X)&&motion.Y<=900,"bounded motion");}
            Check(moving&&motion.State=="idle","action completes");motion.Drag(new PointF(-500,-500));Check(motion.State=="dragged","drag starts");motion.Release();for(int i=0;i<fps;i++)motion.Tick(1d/fps,false);Check(motion.State=="idle","release lands");
        }
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"self-test-results.json"),System.Text.Json.JsonSerializer.Serialize(new{passed=true,checks,scope="Pure motion and real atlas frame checks; not native pointer acceptance"}));
    }
}
