using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class Pet
{
    private enum YarnMode { Waiting, Tossed, Held, Returning }
    private YarnMode yarnMode;
    private Point grabPoint,grabOffset;
    private bool movedYarn,chaseRight;
    private double grabTime,playUntil,tossTime,ballOrigin,ballTarget;
    private double chaseX,chaseY;

    private void ConnectYarn()
    {
        ball.Text="Mochi's yarn";
        ball.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Left)GrabYarn(ball.PointToScreen(e.Location));
            else if(e.Button==MouseButtons.Right)menu.Show(Cursor.Position);
        };
        ball.MouseMove+=delegate(object sender,MouseEventArgs e){
            if(playing && yarnMode==YarnMode.Held)DragYarn(ball.PointToScreen(e.Location));
        };
        ball.MouseUp+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Left)ReleaseYarn(ball.PointToScreen(e.Location));
        };
        // Another app, a menu or a lost pointer can interrupt the drag.
        ball.MouseCaptureChanged+=delegate { if(!ball.Capture)PutDownYarn(); };
    }

    private void StartGame()
    {
        if(playing){ EndGame();Act("idle",3);return; }
        OfferYarn(false);
    }
    private void OfferYarn(bool spontaneous)
    {
        CancelTravel();
        if(!Visible)BringBack();
        chatter.Hide();
        resting=false;
        playing=true;
        yarnMode=YarnMode.Waiting;
        playUntil=Now+(spontaneous?10:45);
        int diameter=Math.Max(32,Width/5);
        ball.Size=new Size(diameter,diameter);
        ball.Location=new Point(Left+(int)(Width*.675)-diameter/2,Top+(int)(Height*.79)-diameter/2);
        Act("wave",2);
        ball.Show();
        ball.PaintFrame(art.Frame("ball",0),false);
        if(!spontaneous)Say("Hold and drag my ball!",3.5);
    }
    private void EndGame()
    {
        if(!playing)return;
        playing=false;
        yarnMode=YarnMode.Waiting;
        if(ball.Capture)ball.Capture=false;
        ball.Hide();
        chatter.Hide();
        Act("heart",1.5);
    }
    private void GrabYarn(Point screen)
    {
        if(!playing || yarnMode==YarnMode.Held)return;
        chatter.Hide();
        grabTime=Now;
        grabPoint=screen;
        grabOffset=new Point(screen.X-ball.Left,screen.Y-ball.Top);
        movedYarn=false;
        chaseX=Left;
        chaseY=Top;
        chaseRight=ball.Left+ball.Width/2>=Left+Width/2;
        yarnMode=YarnMode.Held;
        ball.Capture=true;
        if(!ball.Capture)PutDownYarn();
    }
    private void DragYarn(Point screen)
    {
        if(!playing || yarnMode!=YarnMode.Held)return;
        if(Math.Abs(screen.X-grabPoint.X)+Math.Abs(screen.Y-grabPoint.Y)>=5)movedYarn=true;
        var work=Screen.FromPoint(screen).WorkingArea;
        if(work!=area){
            area=work;
            Location=Clamp(Location,area);
            chaseX=Left;chaseY=Top;
        }
        var next=new Point(Math.Max(area.Left,Math.Min(screen.X-grabOffset.X,area.Right-ball.Width)),
                           Math.Max(area.Top,Math.Min(screen.Y-grabOffset.Y,area.Bottom-ball.Height)));
        if(next!=ball.Location)ball.Location=next;
    }
    private void ReleaseYarn(Point screen)
    {
        if(!playing || yarnMode!=YarnMode.Held)return;
        DragYarn(screen);
        bool tap=!movedYarn && Now-grabTime<.25;
        PutDownYarn();
        if(tap)Toss();
    }
    private void PutDownYarn()
    {
        if(!playing || yarnMode!=YarnMode.Held)return;
        // Change mode before releasing capture. Windows may notify us synchronously.
        yarnMode=YarnMode.Returning;
        if(ball.Capture)ball.Capture=false;
    }

    private void Toss()
    {
        if(!playing || yarnMode==YarnMode.Held)return;
        yarnMode=YarnMode.Tossed;
        chatter.Hide();
        Noise("bell",1.2);
        ballOrigin=ball.Left;
        travel=Left;
        chaseRight=ballOrigin<area.Left+area.Width/2;
        double stride=Width*(1.55+random.NextDouble()*1.25);
        double target=ballOrigin+(chaseRight?stride:-stride);
        ballTarget=Math.Max(area.Left+Width/2,Math.Min(target,area.Right-Width/2));
        right=chaseRight=ballTarget>ballOrigin;
        tossTime=Now;
        playUntil=Now+8;
        Act("walk",9);
    }
    private void GameStep(double dt)
    {
        // A held ball has no time limit, including when the pointer stands still.
        if(yarnMode==YarnMode.Held || yarnMode==YarnMode.Returning){
            ChaseYarn(dt);
            return;
        }
        if(Now>=playUntil){EndGame();return;}
        if(yarnMode==YarnMode.Waiting){
            if(pose=="wave" && Now>=until)Act("idle",playUntil-Now);
            return;
        }
        double fraction=Math.Min(1,(Now-tossTime)/1.25);
        double bounce=Math.Abs(Math.Sin(fraction*3*Math.PI))*(1-fraction);
        int floor=Bottom-ball.Height-Height/9;
        int bx=(int)Math.Round(ballOrigin+(ballTarget-ballOrigin)*(1-Math.Pow(1-fraction,2)));
        ball.Location=new Point(bx,Math.Max(area.Top,floor-(int)(bounce*Height*.87)));
        int destination=Clamp(new Point((int)(ballTarget+ball.Width*.5-Width*(chaseRight?.69:.31)),Top),area).X;
        MoveToward(destination,Width*1.15,dt);
        if(fraction>=1 && Math.Abs(Left-destination)<2 && pose=="walk"){
            Act("wave",7);
            right=!chaseRight;
        }
    }

    private void ChaseYarn(double dt)
    {
        int bx=ball.Left+ball.Width/2,by=ball.Top+ball.Height/2;
        // Leave room for a paw beside the ball. A small dead zone avoids flipping
        // the cat repeatedly when a finger hovers over the middle of her head.
        if(bx>chaseX+Width*.58)chaseRight=true;
        if(bx<chaseX+Width*.42)chaseRight=false;
        var paw=Clamp(new Point(bx-(int)(Width*(chaseRight?.675:.325)),by-(int)(Height*.76)),area);
        double dx=paw.X-chaseX,dy=paw.Y-chaseY;
        double distance=Math.Sqrt(dx*dx+dy*dy);
        double speed=Math.Max(340,Width*2.4)+distance*1.55;
        double fraction=distance<1?1:Math.Min(1,speed*dt/distance);
        chaseX+=dx*fraction;
        chaseY+=dy*fraction;
        double remaining=distance*(1-fraction);
        bool near=remaining<Width*.09;
        bool final=yarnMode==YarnMode.Returning;
        // When held in one spot she keeps patting the ball with little hops.
        double hop=0;
        if(!final && near) {
            double phase=(Now-grabTime)%1.15;
            if(phase<.42)hop=Height*.105*Math.Sin(Math.PI*phase/.42);
        }
        var next=Clamp(new Point((int)Math.Round(chaseX),(int)Math.Round(chaseY-hop)),area);
        if(next!=Location)Location=next;
        if(final && remaining<1.5) {
            EndGame();
            quietUntil=Now+6;
            Noise("mew",1.2);
            return;
        }
        string action=near?"wave":dy<-Height*.3?"jump":dy>Height*.4?"fall":"walk";
        if(pose!=action)Act(action,double.PositiveInfinity);
        right=action=="wave"?!chaseRight:chaseRight;
    }
}
