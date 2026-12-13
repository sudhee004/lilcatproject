using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;

internal sealed partial class Pet : Layer
{
    private const string Tabby="tabby.dat", BlackAndWhite="art.dat";
    private Artwork art=new Artwork(Tabby);
    private readonly Meal meal;
    private readonly Random random=new Random();
    private readonly Stopwatch clock=Stopwatch.StartNew();
    private readonly Timer timer=new Timer { Interval=32 };
    private readonly Layer ball=new Layer();
    private readonly NotifyIcon tray=new NotifyIcon();
    private readonly ContextMenuStrip menu=new ContextMenuStrip();
    private readonly EventWaitHandle showRequest;
    private readonly Icon petIcon;
    private readonly ToolStripMenuItem feed,nap,stay,visibility;
    private readonly ToolStripMenuItem tabbyCoat,classicCoat;
    private readonly ToolStripMenuItem threeMeals,oneMeal;
    private readonly ToolStripMenuItem[] sizes=new ToolStripMenuItem[3];
    private readonly int[] widths={144,200,288};
    private int sizeIndex=0;
    private double startTime,until,walkTarget,travel,lastTick;
    private string pose="wave";
    private bool right,resting,stationary,held,dragging,playing;
    private Point down,anchor;
    private Rectangle area;
    private double tossTime,ballOrigin,ballTarget,playUntil;
    private DateTime nextMealCheck;
    private DateTime prompted=DateTime.MinValue;
    private DateTime nextReminder;
    private double Now { get {return clock.Elapsed.TotalSeconds;} }

    internal Pet(Meal meal, EventWaitHandle showRequest)
    {
        this.meal=meal;
        this.showRequest=showRequest;
        Text="Mochi";
        petIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Icon=petIcon;
        tray.Icon=petIcon;
        tray.Text="Mochi  |  Right-click for menu";
        area=Screen.PrimaryScreen.WorkingArea;
        Size=new Size(widths[sizeIndex],widths[sizeIndex]*3/4);
        Location=Clamp(new Point(area.Right-Width-32,area.Bottom-Height),area);
        menu.Items.Add("Play with yarn",null,delegate { StartGame(); });
        feed=Add("Feed Mochi",GiveMeal);
        nap=Add("Take a nap",ToggleNap);
        stay=Add("Stay here",ToggleStay);
        var coatMenu=new ToolStripMenuItem("Coat");
        tabbyCoat=new ToolStripMenuItem("Orange tabby",null,delegate { ChangeCoat(Tabby); });
        classicCoat=new ToolStripMenuItem("Black and white",null,delegate { ChangeCoat(BlackAndWhite); });
        coatMenu.DropDownItems.Add(tabbyCoat);
        coatMenu.DropDownItems.Add(classicCoat);
        menu.Items.Add(coatMenu);
        UpdateCoatMenu();
        var meals=new ToolStripMenuItem("Feeding schedule");
        threeMeals=new ToolStripMenuItem("9 am, 2 pm and 8 pm",null,delegate { SetMeals(true); });
        oneMeal=new ToolStripMenuItem("Once at 1 pm",null,delegate { SetMeals(false); });
        meals.DropDownItems.Add(threeMeals);
        meals.DropDownItems.Add(oneMeal);
        menu.Items.Add(meals);
        threeMeals.Checked=meal.ThreeMeals;
        oneMeal.Checked=!meal.ThreeMeals;
        AddActivities();
        menu.Items.Add(new ToolStripSeparator());
        var sizeMenu=new ToolStripMenuItem("Size");
        string[] labels={"Small","Medium","Large"};
        for(int i=0;i<labels.Length;i++)
        {
            int index=i;
            sizes[i]=new ToolStripMenuItem(labels[i],null,delegate{ ResizePet(index); });
            sizeMenu.DropDownItems.Add(sizes[i]);
        }
        menu.Items.Add(sizeMenu);
        visibility=Add("Hide Mochi",ToggleVisibility);
        Add("How to play",ShowHelp);
        menu.Items.Add(new ToolStripSeparator());
        Add("Exit Mochi",Close);
        menu.Opening+=delegate { chatter.Hide(); RefreshMenu(); };
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=delegate(object sender,MouseEventArgs e) {
            if(e.Button==MouseButtons.Left) BringBack();
        };
        ball.Text="Mochi's yarn";
        ball.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Left) Toss();
            if(e.Button==MouseButtons.Right) menu.Show(Cursor.Position);
        };
        timer.Tick+=delegate { TickPet(); };
        startTime=Now;
        until=Now+2.1;
        nextMealCheck=DateTime.Now.AddSeconds(5);
    }
    private ToolStripMenuItem Add(string label,Action command)
    {
        var item=new ToolStripMenuItem(label,null,delegate{command();});
        menu.Items.Add(item);
        return item;
    }
    private void RefreshMenu()
    {
        DateTime now=DateTime.Now;
        feed.Enabled=meal.Ready(now);
        feed.Text=meal.MenuLabel(now);
        nap.Text=pose=="sleep" || pose=="curl" ? "Wake up" : "Take a nap";
        stay.Checked=stationary;
        visibility.Text=Visible?"Hide Mochi":"Show Mochi";
        for(int i=0;i<sizes.Length;i++) sizes[i].Checked=i==sizeIndex;
        menu.Items[0].Text=playing?"Stop playing":"Play with yarn";
    }
    private void SetMeals(bool three)
    {
        if(meal.ThreeMeals==three)return;
        meal.ThreeMeals=three;
        threeMeals.Checked=three;
        oneMeal.Checked=!three;
        nextMealCheck=DateTime.MinValue;
        if(pose=="hungry"){chatter.Hide();Act("idle",2);}
        RefreshMenu();
    }
    private void UpdateCoatMenu()
    {
        tabbyCoat.Checked=art.ResourceName==Tabby;
        classicCoat.Checked=art.ResourceName==BlackAndWhite;
    }
    private void ChangeCoat(string resource)
    {
        if(art.ResourceName==resource) return;
        var old=art;
        art=new Artwork(resource);
        // Both layers cache their last PNG, even when the yarn is hidden.
        ForgetFrame();
        ball.ForgetFrame();
        old.Dispose();
        UpdateCoatMenu();
        if(Visible) RenderPet();
        if(ball.Visible) ball.PaintFrame(art.Frame("ball",0),false);
    }
    private void ShowHelp()
    {
        MessageBox.Show("Tap Mochi’s head, paw or tail. Stroke her head for a purr. Drag farther to move her. Tap to wake her.\n\nUse the mouse wheel for little steps. Right-click for coats, climbing or jumping. Stay here pauses travel.\n\nClick “Play with me?” to chase yarn. Click the ball or Mochi to toss it again.\n\nFeed her once per meal from 9 am, 2 pm and 8 pm. Click the bowl, the bubble or the feed item in the menu. Feeding schedule also offers a single 1 pm meal.\n\nClick the cat near the clock to bring Mochi back. Right-click to exit.",
            "Mochi  |  How to play",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        tray.Visible=true;
        RenderPet();
        BeginActivities();
        lastTick=Now;
        timer.Start();
    }
    private Point Clamp(Point pos, Rectangle work)
    {
        return new Point(Math.Max(work.Left, Math.Min(pos.X,work.Right-Width)),
            Math.Max(work.Top, Math.Min(pos.Y,work.Bottom-Height)));
    }
    private void ResizePet(int index)
    {
        CancelTravel();
        EndGame();
        int cx=Left+Width/2, bottom=Bottom;
        sizeIndex=index;
        Size=new Size(widths[index],widths[index]*3/4);
        Location=Clamp(new Point(cx-Width/2,bottom-Height),area);
        if(pose=="walk") Act("idle",3);
        RenderPet();
    }
    private void BringBack()
    {
        CancelTravel();
        EndGame();
        resting=false;
        area=Screen.FromPoint(Cursor.Position).WorkingArea;
        Location=Clamp(new Point(area.Right-Width-32,area.Bottom-Height),area);
        if(!Visible) Show();
        UpdateWheel();
        Act("wave",2);
        Say("Hi, Sudheesh!",3);
    }
    private void ToggleVisibility()
    {
        if(Visible) {CancelTravel();EndGame();Quiet();Hide();UpdateWheel();}
        else BringBack();
    }
    private void ToggleStay()
    {
        stationary=!stationary;
        if(stationary) CancelTravel();
        UpdateWheel();
    }
    private void ToggleNap()
    {
        if(!Visible) BringBack();
        CancelTravel();
        EndGame();
        if(pose=="sleep" || pose=="curl"){
            resting=false;
            Act("wake",.56);
        }else{
            resting=true;
            Act("curl",.56);
        }
    }

    private void Act(string action,double seconds)
    {
        pose=action;
        startTime=Now;
        until=startTime+seconds;
        if(action!="walk" && action!="turn" && action!="pivot" && action!="unpivot" &&
           action!="jump" && action!="fall" && action!="climb" && action!="hang") right=false;
        if(action=="curl") Say("I’m going to sleep. Bye bye!",3.8);
        if(action=="wake") { Say("That was a good nap!",3); if(!readAloud.Checked)Noise("mew",3); }
        if(Visible) RenderPet();
    }
    private void RenderPet()
    {
        int frame=(int)((Now-startTime)*16);
        string key=pose;
        if(pose=="wake") {key="curl";frame=Math.Max(0,8-frame);}
        if(pose=="curl") frame=Math.Min(8,frame);
        if(pose=="turn") frame=Math.Min(8,frame);
        if(pose=="pivot") frame=Math.Min(6,frame);
        if(pose=="unpivot") {key="pivot";frame=Math.Max(0,6-frame);}
        if(pose=="hang"){key="climb";frame=3;}
        if(pose=="sleep" || pose=="idle") frame-=frame%2;
        PaintFrame(art.Frame(key,frame),right);
    }
    private void CheckMeal(DateTime now)
    {
        nextMealCheck=now.AddSeconds(1);
        var bounds=Screen.FromControl(this).WorkingArea;
        if(bounds!=area){
            area=bounds;
            CancelTravel();
            Location=Clamp(Location,area);
            EndGame();
            if(pose=="walk") Act("idle",3);
        }
        if(!meal.Ready(now) || playing || held || resting || pose=="eat" || InFlight || pose=="curl" || pose=="sleep") return;
        DateTime window=meal.Start(now);
        if(prompted==window && now<nextReminder) return;
        if(prompted!=window)
        {
            prompted=window;
            tray.ShowBalloonTip(4500,meal.Name(now)+" for Mochi","Click her bowl or right-click her and choose "+meal.MenuLabel(now)+".",ToolTipIcon.Info);
        }
        nextReminder=now.AddMinutes(15);
        CancelTravel();
        Act("hungry",15);
        Say(meal.Name(now)+" time! Tap to feed me.",6,GiveMeal);
        if(!readAloud.Checked)Noise("meow",4);
    }
    private void GiveMeal()
    {
        try
        {
            if(!meal.TryFeed(DateTime.Now)) return;
        }
        catch(IOException){ MealError();return; }
        catch(UnauthorizedAccessException){ MealError();return; }
        if(!Visible) BringBack();
        resting=false;
        CancelTravel();
        EndGame();
        Act("eat",3.6);
        Say("Yum! Thank you!",3);
        Noise("purr",3);
    }
    private void MealError()
    {
        MessageBox.Show("Mochi could not save today's meal. Please check the Data folder next to Mochi and try again.",
            "Mochi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Right){
            menu.Show(Cursor.Position);
            return;
        }
        if(e.Button!=MouseButtons.Left) return;
        PressPet(Cursor.Position);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        MovePetPointer(Cursor.Position);
    }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if(held && !Capture && touchId==null && Control.MouseButtons!=MouseButtons.None){
            held=dragging=false;
            Act("idle",4);
        }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if(e.Button==MouseButtons.Left && touchId==null) ReleasePet(e.Location);
    }

    private void MoveToward(double target,double speed,double seconds)
    {
        double distance=target-travel;
        travel+=Math.Sign(distance)*Math.Min(Math.Abs(distance),speed*seconds);
        Left=(int)Math.Round(travel);
    }
    private void Roam()
    {
        int direction=random.Next(2)==0?-1:1;
        int stride=random.Next(Math.Max(35,Width/2),Width*2);
        if(Left+direction*stride<area.Left || Left+direction*stride>area.Right-Width)
            direction=-direction;
        travel=Left;
        walkTarget=Clamp(new Point(Left+direction*stride,Top),area).X;
        right=walkTarget>Left;
        Act("turn",.55);
    }
    private void NextAction()
    {
        if(pose=="turn"){Act("walk",12);return;}
        if(pose=="curl"){Act("sleep",resting?double.PositiveInfinity:random.Next(14,30));return;}
        if(pose=="sleep"){Act("wake",.56);return;}
        if(pose=="wake"){Act("stretch",2);return;}
        if(pose=="eat"){Act("heart",1.6);return;}
        if(pose=="idle"){
            if(TryActivity())return;
            int roll=random.Next(10);
            if(roll<2) Act("curl",.56);
            else if(!stationary && roll<9) Roam();
            else Act(roll%2==0?"wave":"play",1.8);
            return;
        }
        Act("idle",random.Next(3,8));
    }
    private void StartGame()
    {
        CancelTravel();
        chatter.Hide();
        if(playing){ EndGame();Act("idle",3);return; }
        if(!Visible) BringBack();
        resting=false;
        playing=true;
        int diameter=Width/7;
        ball.Size=new Size(diameter,diameter);
        ball.Location=new Point(Left+Width/2,Bottom-diameter-Height/9);
        ball.Show();
        ball.PaintFrame(art.Frame("ball",0),false);
        Toss();
        Say("Catch it!",2);
    }
    private void EndGame()
    {
        if(!playing)return;
        playing=false;
        ball.Hide();
        Act("heart",1.5);
    }
    private void Toss()
    {
        Noise("bell",1.2);
        ballOrigin=ball.Left;
        travel=Left;
        right=ballOrigin < area.Left+area.Width/2;
        double stride=Width*(1.55+random.NextDouble()*1.25);
        double target=ballOrigin+(right?stride:-stride);
        ballTarget=Math.Max(area.Left+Width/2,Math.Min(target,area.Right-Width/2));
        right=ballTarget>ballOrigin;
        tossTime=Now;
        playUntil=Now+8;
        Act("walk",9);
    }
    private void GameStep(double dt)
    {
        if(Now>=playUntil){EndGame();return;}
        double fraction=Math.Min(1,(Now-tossTime)/1.25);
        double bounce=Math.Abs(Math.Sin(fraction*3*Math.PI))*(1-fraction);
        int floor=Bottom-ball.Height-Height/9;
        int bx=(int)Math.Round(ballOrigin+(ballTarget-ballOrigin)*(1-Math.Pow(1-fraction,2)));
        ball.Location=new Point(bx,Math.Max(area.Top,floor-(int)(bounce*Height*.87)));
        int destination=Clamp(new Point((int)(ballTarget+ball.Width*.5-Width*(right ? .72 : .28)),Top),area).X;
        MoveToward(destination,Width*1.15,dt);
        if(fraction>=1 && Math.Abs(Left-destination)<2 && pose=="walk") Act("wave",7);
    }
    private void TickPet()
    {
        if(showRequest.WaitOne(0)) BringBack();
        double elapsed=Now;
        double dt=Math.Max(0,Math.Min(.09,elapsed-lastTick));
        lastTick=elapsed;
        chatter.Tick(Bounds,area,elapsed);
        if(!Visible || menu.Visible)return;
        if(held && !dragging){
            if(canStroke && !rubbing && elapsed-pressTime>.46){rubbing=true;PetHead();}
            if(rubbing)RenderPet();
            return;
        }
        DateTime now=DateTime.Now;
        if(now>=nextMealCheck || nextMealCheck>now.AddSeconds(2)) CheckMeal(now);
        if(playing) GameStep(dt);
        else if(!dragging){
            if(TravelTick(elapsed)){RenderPet();return;}
            if(pose=="walk"){
                MoveToward(walkTarget,Width*.53,dt);
                if(Math.Abs(Left-walkTarget)<1) Act("idle",random.Next(3,7));
            }
            if(elapsed>=until)NextAction();
        }
        RenderPet();
    }
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        timer.Dispose();
        EndActivities();
        art.Dispose();
        ball.Dispose();
        tray.Visible=false;
        tray.Dispose();
        menu.Dispose();
        petIcon.Dispose();
        base.OnFormClosed(e);
    }
}
internal static class Program
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [STAThread]
    static void Main()
    {
        bool first;
        using(var instance=new Mutex(true,@"Local\MochiKitten.Window.4d7a",out first))
        using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MochiKitten.Show.4d7a"))
        {
            if(!first){ show.Set();return; }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Application.Run(new Pet(new Meal(),show)); }
            catch(Exception e) {
                MessageBox.Show(e.Message,"Mochi could not start",MessageBoxButtons.OK,MessageBoxIcon.Error);
            }
        }
    }
}
