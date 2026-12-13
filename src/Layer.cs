using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class Artwork : IDisposable
{
    private sealed class ImageRef {
        internal long offset;
        internal int length;
        internal byte[] bytes;
    }
    private readonly Dictionary<string,ImageRef[]> clips = new Dictionary<string,ImageRef[]>();
    private BinaryReader reader;
    private readonly Queue<ImageRef> cache = new Queue<ImageRef>();
    internal readonly string ResourceName;
    internal Artwork(string resourceName)
    {
        ResourceName=resourceName;
        reader=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName));
        try { ReadIndex(); }
        catch { Dispose(); throw; }
    }
    private void ReadIndex()
    {
        // Only load animation frames that are actually shown.
        while(reader.BaseStream.Position<reader.BaseStream.Length)
        {
            string name=reader.ReadString();
            var frames=new ImageRef[reader.ReadInt32()];
            for(int i=0;i<frames.Length;i++)
            {
                int length=reader.ReadInt32();
                frames[i]=new ImageRef{offset=reader.BaseStream.Position,length=length};
                reader.BaseStream.Seek(length,SeekOrigin.Current);
            }
            clips.Add(name,frames);
        }
    }

    internal byte[] Frame(string pose,int index)
    {
        if(reader==null) throw new ObjectDisposedException("Artwork");
        var frames=clips[pose];
        var info=frames[index%frames.Length];
        if(info.bytes==null)
        {
            if(cache.Count>=80)cache.Dequeue().bytes=null;
            reader.BaseStream.Position=info.offset;
            info.bytes=reader.ReadBytes(info.length);
            cache.Enqueue(info);
        }
        return info.bytes;
    }
    public void Dispose()
    {
        if(reader==null) return;
        reader.Dispose();
        reader=null;
        cache.Clear();
        clips.Clear();
    }
}

internal class Layer : Form
{
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    private struct Blend
    {
        public byte Op, Flags, Opacity, Format;
    }
    [DllImport("user32.dll",SetLastError=true)]
    private static extern bool UpdateLayeredWindow(IntPtr window,IntPtr screen,ref Point position,
        ref Size size,IntPtr surface,ref Point source,uint color,ref Blend alpha,uint flags);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);

    internal Layer()
    {
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None;
        TopMost=true;
        Cursor=Cursors.Hand;
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var settings=base.CreateParams;
            // Per-pixel alpha, a tool window, and no focus stealing on click.
            settings.ExStyle |= 0x80000 | 0x80 | 0x08000000;
            return settings;
        }
    }
    protected override void WndProc(ref Message message)
    {
        if (message.Msg==0x21)
        {
            message.Result=new IntPtr(3); // MA_NOACTIVATE
            return;
        }
        base.WndProc(ref message);
    }
    private byte[] previous;
    private bool previousRight;
    private Size previousSize;
    internal void ForgetFrame() { previous=null; }
    protected override void OnHandleCreated(EventArgs e)
    {
        previous=null;
        base.OnHandleCreated(e);
    }
    internal void PaintFrame(byte[] frame,bool right)
    {
        if(frame==previous && right==previousRight && previousSize==Size) return;
        using(var stream=new MemoryStream(frame,false))
        using(var source=new Bitmap(stream))
        using(var surface=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb))
        {
            using(var g=Graphics.FromImage(surface))
            {
                g.CompositingMode=CompositingMode.SourceCopy;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                if(right){g.TranslateTransform(Width,0);g.ScaleTransform(-1,1);}
                g.DrawImage(source,0,0,Width,Height);
            }
            var dc=CreateCompatibleDC(IntPtr.Zero);
            var bitmap=surface.GetHbitmap(Color.FromArgb(0));
            var old=SelectObject(dc,bitmap);
            try
            {
                var origin=Point.Empty;
                var location=Location;
                var dimensions=Size;
                var blend=new Blend { Opacity=255, Format=1 };
                if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref location,ref dimensions,dc,
                    ref origin,0,ref blend,2))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally
            {
                SelectObject(dc,old);
                DeleteObject(bitmap);
                DeleteDC(dc);
            }
        }
        previous=frame;
        previousRight=right;
        previousSize=Size;
    }
}
