using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace Birdblob.NativePrototype;
internal sealed class LayeredSurface:IDisposable
{
    [StructLayout(LayoutKind.Sequential)]struct Point(int x,int y){public int X=x,Y=y;}
    [StructLayout(LayoutKind.Sequential)]struct Size(int w,int h){public int Width=w,Height=h;}
    [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{public byte Operation,Flags,Alpha,Format;}
    [StructLayout(LayoutKind.Sequential)]struct Header{public uint Size;public int Width,Height;public ushort Planes,BitCount;public uint Compression,ImageSize;public int XPels,YPels;public uint Used,Important;}
    [DllImport("gdi32.dll")]static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")]static extern nint CreateDIBSection(nint dc,ref Header info,uint usage,out nint bits,nint section,uint offset);
    [DllImport("gdi32.dll")]static extern nint SelectObject(nint dc,nint obj);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")]static extern bool DeleteDC(nint dc);
    [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(nint hwnd,nint dest,ref Point at,ref Size size,nint source,ref Point origin,uint key,ref Blend blend,uint flags);
    private readonly nint dc,bitmap,previous,bits;private readonly int width,height;
    public LayeredSurface(int w,int h)
    {
        width=w;height=h;dc=CreateCompatibleDC(0);var header=new Header{Size=(uint)Marshal.SizeOf<Header>(),Width=w,Height=-h,Planes=1,BitCount=32};
        bitmap=CreateDIBSection(dc,ref header,0,out bits,0,0);if(dc==0||bitmap==0)throw new Win32Exception();previous=SelectObject(dc,bitmap);
    }
    public unsafe void Present(nint hwnd,Bitmap canvas,System.Drawing.Point location,bool dirty)
    {
        if(dirty){var data=canvas.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);try{for(int y=0;y<height;y++)Buffer.MemoryCopy((byte*)data.Scan0+y*data.Stride,(byte*)bits+y*width*4,width*4,width*4);}finally{canvas.UnlockBits(data);}}
        Present(hwnd,location);
    }
    // The caller disposes this view and its Graphics before disposing the DIB.
    public Bitmap CreateCanvas()=>new(width,height,width*4,PixelFormat.Format32bppPArgb,bits);
    public void Present(nint hwnd,System.Drawing.Point location)
    {
        var at=new Point(location.X,location.Y);var size=new Size(width,height);var origin=new Point(0,0);var blend=new Blend{Alpha=255,Format=1};
        if(!UpdateLayeredWindow(hwnd,0,ref at,ref size,dc,ref origin,0,ref blend,2))throw new Win32Exception(Marshal.GetLastWin32Error());
    }
    public void Dispose(){SelectObject(dc,previous);DeleteObject(bitmap);DeleteDC(dc);}
}
