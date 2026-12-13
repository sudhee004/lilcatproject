using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

internal sealed partial class Pet
{
    [StructLayout(LayoutKind.Sequential)]
    private struct EdgeRect { internal int left,top,right,bottom; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out EdgeRect edges);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
    private Point motionFrom,motionTo,climbGoal;
    private int queuedSteps;
    private bool climbingOnArrival;
    private double wheelTime=-1,launchTime=-10,edgeCheck;
    private IntPtr perch=IntPtr.Zero;
    private bool leftEdge;
    private bool InFlight {
        get { return pose=="pivot" || pose=="unpivot" || pose=="climb" ||
            pose=="hang" || pose=="jump" || pose=="fall"; }
    }
    private void CancelTravel()
    {
        queuedSteps=0;
        climbingOnArrival=false;
        perch=IntPtr.Zero;
        if(!playing && (InFlight || pose=="walk" || pose=="turn"))Act("idle",3);
    }
    private bool WindowEdges(IntPtr window,out Rectangle edges)
    {
        edges=area;
        EdgeRect r;
        uint process;
        if(window==IntPtr.Zero || !IsWindowVisible(window) || IsIconic(window) ||
            GetWindowThreadProcessId(window,out process)==0 || process==GetCurrentProcessId() ||
            !GetWindowRect(window,out r))return false;
        var box=Rectangle.Intersect(Rectangle.FromLTRB(r.left,r.top,r.right,r.bottom),area);
        if(box.Width<Width || box.Height<Height)return false;
        edges=box;
        return true;
    }
    private Point Ledge(Rectangle edges)
    {
        int x=leftEdge?edges.Left+Width/3:edges.Right-Width-Width/3;
        return Clamp(new Point(x,edges.Top-Height+Height/8),area);
    }
    private int Side(Rectangle edges)
    {
        int x=(leftEdge?edges.Left:edges.Right)-Width/2;
        return Clamp(new Point(x,Top),area).X;
    }
    private void TravelTo(string action,Point destination,double seconds)
    {
        motionFrom=Location;
        motionTo=Clamp(destination,area);
        if(motionTo.X!=Left)right=motionTo.X>Left;
        Act(action,seconds);
    }
    private void BeginClimb(Point target)
    {
        climbGoal=target;
        right=!leftEdge;
        Act("pivot",.41);
    }
    private void ClimbWindow()
    {
        if(!Visible)BringBack();
        EndGame();
        CancelTravel();
        resting=false;
        chatter.Hide();
        Rectangle edges;
        IntPtr active=GetForegroundWindow();
        if(WindowEdges(active,out edges))perch=active;
        leftEdge=Left+Width/2<edges.Left+edges.Width/2;
        int side=Side(edges);
        climbGoal=Ledge(edges);
        // Arrive at a window edge in a short arc before turning to face it.
        int y=Math.Max(Top,Math.Min(edges.Bottom-Height,climbGoal.Y+Height*2));
        y=Math.Min(y,area.Bottom-Height);
        if(Math.Abs(side-Left)>Width/3 || Top<=climbGoal.Y+Height/2) {
            climbingOnArrival=true;
            TravelTo("jump",new Point(side,y),.63);
        } else BeginClimb(climbGoal);
        quietUntil=Now+19;
    }
    private void JumpDown()
    {
        if(!Visible)BringBack();
        EndGame();
        CancelTravel();
        resting=false;
        chatter.Hide();
        int sign=Left+Width/2<area.Left+area.Width/2?1:-1;
        int ground=area.Bottom-Height;
        bool falling=ground-Top>Height;
        TravelTo(falling?"fall":"jump",new Point(Left+sign*Width,ground),
            falling?Math.Min(1.12,.42+Math.Sqrt(Math.Max(0,ground-Top))*.022):.62);
        quietUntil=Now+15;
    }
    private void HandleScroll(int delta)
    {
        if(delta==0 || !Visible || !follow.Checked || stationary || held || playing || menu.Visible ||
            resting || pose=="sleep" || pose=="curl" || pose=="eat" || pose=="hungry")return;
        double time=Now;
        int direction=Math.Sign(delta);
        if(time-wheelTime<.065 && Math.Sign(queuedSteps)==direction)return;
        wheelTime=time;
        quietUntil=time+14;
        if(Math.Sign(queuedSteps)!=direction)queuedSteps=0;
        int count=Math.Max(1,Math.Abs(delta)/120);
        queuedSteps=direction*Math.Min(4,Math.Abs(queuedSteps)+count);
    }
    private void WheelStep()
    {
        int direction=Math.Sign(queuedSteps);
        queuedSteps-=direction;
        perch=IntPtr.Zero;
        Rectangle edges;
        WindowEdges(GetForegroundWindow(),out edges);
        leftEdge=Left+Width/2<edges.Left+edges.Width/2;
        int stride=Math.Max(36,Math.Min(Height*2/3,area.Height/8));
        int side=Side(edges);
        int x=Left+Math.Sign(side-Left)*Math.Min(Math.Abs(side-Left),Width/3);
        int y=Top-direction*stride;
        if(direction>0) {
            if(Top<=area.Top+2) {
                queuedSteps=0;
                TravelTo("jump",new Point(x+(leftEdge?1:-1)*Width/3,area.Top),.39);
                return;
            }
            var destination=Clamp(new Point(x,y),area);
            if(pose=="climb" || pose=="hang")
                TravelTo("climb",destination,.32);
            else BeginClimb(destination);
        } else {
            int ground=area.Bottom-Height;
            if(Top>=ground-2 && Now-launchTime>2.6) {
                // From the floor, spring to a virtual ledge, then hop down one step per notch.
                launchTime=Now;
                queuedSteps=Math.Max(-4,queuedSteps-1);
                TravelTo("jump",new Point(x,ground-stride*4),.55);
            } else if(Top>=ground-2) {
                queuedSteps=0;
                TravelTo("jump",new Point(x,ground),.40);
            } else {
                int inset=(Math.Abs(queuedSteps)%2==0?1:-1)*(leftEdge?1:-1)*Width/7;
                TravelTo("jump",new Point(x+inset,y),.35);
            }
        }
    }
    private void FinishTravel(double time)
    {
        if(pose=="pivot") {
            double duration=Math.Max(.32,Math.Min(3.3,Math.Abs(climbGoal.Y-Top)/(Height*2.12)));
            TravelTo("climb",climbGoal,duration);
            return;
        }
        if(pose=="jump" && climbingOnArrival) {
            climbingOnArrival=false;
            BeginClimb(climbGoal);
            return;
        }
        if(queuedSteps!=0) { WheelStep();return; }
        if(pose=="climb") { Act("hang",perch!=IntPtr.Zero?.75:.22);return; }
        if(pose=="hang") { Act("unpivot",.41);return; }
        if(pose=="fall")Noise("bell",3);
        Act("idle",random.Next(4,8));
        edgeCheck=time+.15;
    }
    private bool TravelTick(double time)
    {
        if(!InFlight) {
            if(queuedSteps!=0){ WheelStep();return true; }
            if(perch!=IntPtr.Zero && time>=edgeCheck) {
                edgeCheck=time+.14;
                Rectangle edges;
                if(pose!="idle" || stationary)perch=IntPtr.Zero;
                else if(WindowEdges(perch,out edges))Location=Ledge(edges);
                else { JumpDown();return true; }
            }
            return false;
        }
        if(pose=="climb" || pose=="jump" || pose=="fall") {
            double t=Math.Min(1,Math.Max(0,(time-startTime)/(until-startTime)));
            double smooth=t*t*(3-2*t);
            double step=pose=="fall"?t*t:pose=="climb"?t:smooth;
            double lift=pose=="jump"?Height*.38*Math.Sin(t*Math.PI):
                pose=="fall"?Height*.13*Math.Sin(t*Math.PI):0;
            double x=motionFrom.X+(motionTo.X-motionFrom.X)*smooth;
            double y=motionFrom.Y+(motionTo.Y-motionFrom.Y)*step-lift;
            Location=Clamp(new Point((int)Math.Round(x),(int)Math.Round(y)),area);
        }
        if(time>=until || (pose=="hang" && queuedSteps!=0))FinishTravel(time);
        return true;
    }
}
