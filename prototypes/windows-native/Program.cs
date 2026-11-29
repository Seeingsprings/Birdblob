namespace Birdblob.NativePrototype;
internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            if(args.Contains("--self-test")){SelfTests.Run();return 0;}
            Application.Run(new PetContext(args));return 0;
        }
        catch(Exception error)
        {
            var directory=args.FirstOrDefault(s=>s.StartsWith("--diagnostics-dir="))?[18..];
            if(directory is not null){Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,"error.txt"),error.ToString());}
            else MessageBox.Show(error.ToString(),"Birdblob native prototype");
            return 1;
        }
    }
}
