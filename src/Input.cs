using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

internal sealed partial class Pet
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Device {
        internal ushort page,usage;
        internal uint flags;
        internal IntPtr target;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct RawMouse {
        internal uint type,size;
        internal IntPtr device,wparam;
        internal uint alignment;
        internal ushort buttons;
        internal short delta;
        internal uint raw;
        internal int x,y;
        internal uint extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Contact {
        internal int x,y;
        internal IntPtr source;
        internal uint id,flags,mask,time;
        internal UIntPtr extra;
        internal uint width,height;
    }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(ref Device d,uint count,uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr input,uint cmd,out RawMouse mouse,ref uint size,uint header);
    [DllImport("user32.dll")] static extern bool RegisterTouchWindow(IntPtr window,uint options);
    [DllImport("user32.dll")] static extern bool GetTouchInputInfo(IntPtr input,int count,[Out] Contact[] list,int size);
    [DllImport("user32.dll")] static extern bool CloseTouchInputHandle(IntPtr input);
    [DllImport("user32.dll")] static extern IntPtr GetMessageExtraInfo();
    private static readonly uint rawSize=(uint)Marshal.SizeOf(typeof(RawMouse));
    private static readonly uint headerSize=(uint)(8+2*IntPtr.Size);
    private readonly Contact[] contacts=new Contact[16];
    private bool wheelActive,touchEnabled,rubbing;
    private uint? touchId;
    private int strokeDirection,turns,lastX;
    private double gestureTime=-1,pressTime,nextRub;
    private bool canStroke;

    private void ListenWheel(bool enable)
    {
        if(enable==wheelActive)return;
        var device=new Device { page=1, usage=2, flags=enable?0x100u:1u,
            target=enable?Handle:IntPtr.Zero };
        if(RegisterRawInputDevices(ref device,1,(uint)Marshal.SizeOf(typeof(Device))))
            wheelActive=enable;
        else if(enable) {
            follow.Checked=false;
            follow.ToolTipText="Wheel input unavailable. You can still climb or jump from the menu.";
        }
    }
    private void UpdateWheel()
    {
        ListenWheel(Visible && !stationary && follow.Checked);
    }
    private void EnableTouch()
    {
        try { touchEnabled=RegisterTouchWindow(Handle,0); }
        catch(EntryPointNotFoundException){touchEnabled=false;}
    }
    protected override void WndProc(ref Message m)
    {
        if(m.Msg==0x00ff && wheelActive) {
            // Use only the signed vertical wheel delta. Leave normal scrolling untouched.
            uint n=rawSize;
            RawMouse mouse;
            if(GetRawInputData(m.LParam,0x10000003,out mouse,ref n,headerSize)==rawSize &&
                mouse.type==0 && (mouse.buttons&0x0400)!=0) HandleScroll(mouse.delta);
        }
        if(m.Msg==0x0240 && touchEnabled) {
            try {
                int count=(int)(m.WParam.ToInt64()&0xffff);
                if(count>0 && count<=contacts.Length &&
                    GetTouchInputInfo(m.LParam,count,contacts,Marshal.SizeOf(typeof(Contact)))) {
                    for(int i=0;i<count;i++) {
                        var t=contacts[i];
                        ProcessTouch(t.id,t.flags,new Point(t.x/100,t.y/100));
                    }
                }
            } finally { CloseTouchInputHandle(m.LParam); }
            m.Result=IntPtr.Zero;
            return;
        }
        // Windows can promote the same contact to a mouse click. Handle it once.
        if(touchEnabled && m.Msg>=0x0200 && m.Msg<=0x0203 &&
            (GetMessageExtraInfo().ToInt64()&0xffffff80L)==0xff515780L) {
            m.Result=IntPtr.Zero;
            return;
        }
        base.WndProc(ref m);
    }
    private void ProcessTouch(uint id,uint flags,Point screen)
    {
        if((flags&2)!=0 && !held && !touchId.HasValue) {
            touchId=id;
            PressPet(screen);
        }
        if(touchId!=id)return;
        if((flags&4)!=0) {
            touchId=null;
            ReleasePet(PointToClient(screen));
        }
        else if((flags&1)!=0) MovePetPointer(screen);
    }
    private bool Head(Point local)
    {
        return local.Y<Height*.64 && local.Y>=0 && local.X>Width*.22 && local.X<Width*.78;
    }
    private void PressPet(Point screen)
    {
        if(held)return;
        anchor=Location;
        down=screen;
        held=true;
        pressTime=Now;
        rubbing=false;
        strokeDirection=turns=0;
        lastX=screen.X;
        gestureTime=Now;
        canStroke=Head(PointToClient(screen)) && CanRub();
        if(!touchId.HasValue) Capture=true;
    }
    private bool CanRub()
    {
        return !playing && !InFlight && pose!="eat" && pose!="sleep" &&
            pose!="curl" && pose!="hungry" && !menu.Visible;
    }
    private void SenseStroke(int x)
    {
        double time=Now;
        if(time-gestureTime>.55){
            turns=strokeDirection=0;
            lastX=x;
            gestureTime=time;
        }
        int dx=x-lastX;
        if(Math.Abs(dx)<Math.Max(4,Width/22))return;
        int direction=Math.Sign(dx);
        if(strokeDirection!=0 && direction!=strokeDirection)turns++;
        strokeDirection=direction;
        lastX=x;
        gestureTime=time;
        if(turns>=(held?1:2) && time>=nextRub) {
            rubbing=held;
            canStroke=true;
            turns=0;
            PetHead();
        }
    }
    private void MovePetPointer(Point screen)
    {
        if(!held) {
            if(CanRub() && Head(PointToClient(screen))) SenseStroke(screen.X);
            else {turns=strokeDirection=0;gestureTime=-1;}
            return;
        }
        int dx=screen.X-down.X,dy=screen.Y-down.Y;
        if(!dragging && canStroke && Math.Abs(dx)<Width*.245 && Math.Abs(dy)<Height*.19) {
            SenseStroke(screen.X);
            return;
        }
        if(!dragging && Math.Abs(dx)+Math.Abs(dy)<6)return;
        if(!dragging){
            dragging=true;
            resting=false;
            CancelTravel();
            EndGame();
            chatter.Hide();
            Act("held",3600);
        }
        area=Screen.FromPoint(screen).WorkingArea;
        Location=Clamp(new Point(anchor.X+dx,anchor.Y+dy),area);
    }
    private void PetHead()
    {
        CancelTravel();
        nextRub=Now+1.45;
        Act("purr",2);
        Say("Purrr...",2);
        Noise("purr",2.8);
    }
    private void ReleasePet(Point local)
    {
        if(!held)return;
        held=false;
        if(Capture)Capture=false;
        if(dragging){
            dragging=false;
            quietUntil=Now+15;
            Act("wave",1.5);
            return;
        }
        if(playing){Toss();return;}
        if(pose=="hungry" && local.X>Width*.51 && local.Y>Height*.72){GiveMeal();return;}
        if(pose=="sleep" || pose=="curl"){ToggleNap();return;}
        if(pose=="eat")return;
        if(rubbing || (canStroke && Now-pressTime>.46)){PetHead();return;}
        int x=right?Width-local.X:local.X;
        CancelTravel();
        if(Head(local))PetHead();
        else if(x>Width*.66 && local.Y>Height*.56) {
            Spin(); Say("You found my tail!",2.3);Noise("mew");
        } else if(local.Y>Height*.765) {
            Invite();
        } else {
            Act("heart",1.7);Say("Mrrp!",1.8);Noise("meow");
        }
    }
}
