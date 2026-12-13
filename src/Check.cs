using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
static class Check
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static Pet cat;
    static object Read(string field){return typeof(Pet).GetField(field,Private).GetValue(cat);}
    static void Set(string field,object value){typeof(Pet).GetField(field,Private).SetValue(cat,value);}
    static void Call(string method,params object[] args){typeof(Pet).GetMethod(method,Private).Invoke(cat,args);}
    static void Confirm(bool ok,string message){ if(!ok) throw new Exception(message); Console.WriteLine(message+" OK"); }
    static void Click(){
        var e=new MouseEventArgs(MouseButtons.Left,1,40,30,0);
        Call("OnMouseDown",e); Call("OnMouseUp",e);
    }
    static bool Pose(string name){return (string)Read("pose")==name;}
    static bool Released(Artwork old)
    {
        try { old.Frame("climb",3); return false; }
        catch(ObjectDisposedException) { return true; }
    }
    static void CheckCoats()
    {
        var coat=(ToolStripMenuItem)((ContextMenuStrip)Read("menu")).Items[4];
        var orange=(ToolStripMenuItem)coat.DropDownItems[0];
        var classic=(ToolStripMenuItem)coat.DropDownItems[1];
        var first=(Artwork)Read("art");
        Confirm(coat.Text=="Coat" && orange.Text=="Orange tabby" && classic.Text=="Black and white"
            && orange.Checked && !classic.Checked && first.ResourceName=="tabby.dat","Orange tabby default");

        // Hanging always uses frame 3, independent of the wall clock.
        Call("Act","hang",5d);
        var before=cat.Bounds;
        var deadline=(double)Read("until");
        var painted=typeof(Layer).GetField("previous",Private);
        var original=(byte[])painted.GetValue(cat);
        classic.PerformClick();
        var second=(Artwork)Read("art");
        Confirm(classic.Checked && !orange.Checked && second.ResourceName=="art.dat" && Released(first)
            && Pose("hang") && cat.Bounds==before && (double)Read("until")==deadline
            && painted.GetValue(cat)==second.Frame("climb",3) && !original.SequenceEqual(second.Frame("climb",3)),
            "Black and white repaints the same pose and releases the tabby cache");
        classic.PerformClick();
        Confirm(Read("art")==second && classic.Checked && !orange.Checked,"Reselecting the coat keeps its cache");
        orange.PerformClick();
        var third=(Artwork)Read("art");
        Confirm(orange.Checked && !classic.Checked && third.ResourceName=="tabby.dat" && Released(second)
            && Pose("hang") && cat.Bounds==before && (double)Read("until")==deadline
            && painted.GetValue(cat)==third.Frame("climb",3) && original.SequenceEqual(third.Frame("climb",3)),
            "Orange tabby returns immediately and releases the black and white cache");
    }
    static void Advance(){
        Call("TravelTick",(double)Read("until")+.01);
    }
    static void Touch(int x,int y){
        Point p=cat.PointToScreen(new Point(x,y));
        Call("ProcessTouch",7u,2u,p);Call("ProcessTouch",7u,4u,p);
    }
    static bool Yarn(string mode){return Read("yarnMode").ToString()==mode;}
    static Point Center(Control window){
        return new Point(window.Left+window.Width/2,window.Top+window.Height/2);
    }
    static double DistanceToYarn(Layer ball){
        var pet=Center(cat);
        var yarn=Center(ball);
        double dx=pet.X-yarn.X,dy=pet.Y-yarn.Y;
        return dx*dx+dy*dy;
    }
    // Exercise the actual ball event handlers without moving the system pointer.
    static void YarnMouse(Layer ball,string method,Point screen){
        Point p=ball.PointToClient(screen);
        var mouse=new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0);
        typeof(Layer).GetMethod(method,Private).Invoke(ball,new object[]{mouse});
    }
    static void FinishReturn(Layer ball){
        Confirm((bool)Read("playing") && Yarn("Returning") && !ball.Capture,"Released yarn starts returning");
        for(int i=0;i<200 && (bool)Read("playing");i++) Call("GameStep",.05d);
        Confirm(!(bool)Read("playing") && !ball.Visible && !ball.Capture && Pose("heart"),
            "Returning yarn ends play with a heart");
    }
    static void CheckYarn(ToolStripItem play){
        var ball=(Layer)Read("ball");
        var area=(Rectangle)Read("area");
        play.PerformClick();
        var start=Center(ball);
        Call("GameStep",.05d);
        Confirm((bool)Read("playing") && Yarn("Waiting") && ball.Visible && Center(ball)==start,
            "Yarn waits for the first touch");
        Call("GrabYarn",start);
        Call("ReleaseYarn",start);
        Confirm(Yarn("Tossed") && (bool)Read("playing") && !ball.Capture,"Quick tap tosses the yarn");
        Set("tossTime",(double)Read("tossTime")-.4d);
        Call("GameStep",.05d);
        var corner=new Point(area.Left+1,area.Top+1);
        YarnMouse(ball,"OnMouseDown",Center(ball));
        YarnMouse(ball,"OnMouseMove",corner);
        Set("playUntil",-1d);
        for(int i=0;i<240;i++)Call("GameStep",.05d);
        Confirm(Yarn("Held") && ball.Capture && ball.Bounds.Contains(corner) &&
            area.Contains(ball.Bounds) && area.Contains(cat.Bounds),"Pick up moving yarn and hold at a screen corner");
        YarnMouse(ball,"OnMouseUp",corner);
        FinishReturn(ball);

        play.PerformClick();
        start=Center(ball);
        Call("GrabYarn",start);
        Confirm(Yarn("Held") && ball.Capture,"Press captures the yarn");
        Set("grabTime",(double)Read("grabTime")-1d);
        Set("playUntil",-1d);
        Call("GameStep",.05d);
        Confirm((bool)Read("playing") && Yarn("Held") && ball.Visible && Center(ball)==start,
            "Holding still keeps the yarn past the game timeout");
        Call("ReleaseYarn",start);
        FinishReturn(ball);

        play.PerformClick();
        start=Center(ball);
        // Use synthetic screen coordinates on the far side of the current monitor.
        int x=Center(cat).X<area.Left+area.Width/2 ? area.Right-ball.Width : area.Left+ball.Width;
        var target=new Point(x,area.Top+area.Height/3);
        Call("GrabYarn",start);
        Call("DragYarn",target);
        Confirm(Yarn("Held") && ball.Bounds.Contains(target) && Center(ball).X!=start.X && Center(ball).Y!=start.Y,
            "Dragging moves the yarn immediately on both axes");
        var distance=DistanceToYarn(ball);
        for(int i=0;i<12;i++) Call("GameStep",.05d);
        Confirm(Yarn("Held") && ball.Bounds.Contains(target) && DistanceToYarn(ball)<distance,
            "Mochi follows the held yarn");
        Call("ReleaseYarn",target);
        FinishReturn(ball);

        play.PerformClick();
        Call("GrabYarn",Center(ball));
        Confirm(Yarn("Held") && ball.Capture,"Yarn captured before interruption");
        ball.Capture=false;
        Confirm(!Yarn("Held") && !ball.Capture,"Losing mouse capture releases the yarn");
        if((bool)Read("playing")) Call("EndGame");
        play.PerformClick();
        Call("GrabYarn",Center(ball));
        Confirm(Yarn("Held"),"Yarn can be grabbed again");
        Call("EndGame");
        Confirm(!Yarn("Held") && !(bool)Read("playing") && !ball.Visible && !ball.Capture,
            "Ending play while holding yarn releases capture");
    }
    [STAThread]
    static int Main()
    {
        try { Run();return 0; }
        catch(Exception ex){Console.Error.WriteLine(ex.ToString());return 1;}
    }
    static void Run()
    {
        Application.EnableVisualStyles();
        var stateDir=Path.GetFullPath(Path.Combine("mealcheck",Guid.NewGuid().ToString()));
        DateTime today=new DateTime(2026,12,13,0,0,0);
        DateTime breakfast=today.AddHours(9),lunch=today.AddHours(14),dinner=today.AddHours(20);
        var meal=new Meal(stateDir);
        Confirm(!meal.Ready(breakfast.AddSeconds(-1)) && meal.MenuLabel(today)=="Breakfast at 9 am","Morning cutoff");
        Confirm(meal.TryFeed(breakfast) && !new Meal(stateDir).TryFeed(lunch.AddSeconds(-1)) && meal.MenuLabel(breakfast)=="Lunch at 2 pm","One breakfast at 9 am");
        Confirm(meal.TryFeed(lunch) && !new Meal(stateDir).TryFeed(dinner.AddSeconds(-1)) && meal.MenuLabel(lunch)=="Dinner at 8 pm","One lunch at 2 pm");
        Confirm(meal.TryFeed(dinner) && !new Meal(stateDir).TryFeed(today.AddDays(1).AddSeconds(-1)) && meal.MenuLabel(dinner)=="Fed today","One dinner at 8 pm");
        Confirm(!meal.Ready(today.AddDays(1)) && meal.Ready(breakfast.AddDays(1)),"Breakfast resets tomorrow");
        var late=new Meal(Path.Combine(stateDir,"missed"));
        Confirm(late.Name(lunch)=="Lunch" && late.TryFeed(lunch) && !late.TryFeed(lunch) && late.Ready(dinner),"No catch-up duplicate");
        var oldDir=Path.Combine(stateDir,"legacy");
        Directory.CreateDirectory(oldDir);
        File.WriteAllText(Path.Combine(oldDir,"last-meal.txt"),"2026-12-13");
        var legacy=new Meal(oldDir);
        Confirm(!legacy.Ready(lunch) && legacy.Ready(dinner),"Old record counts as lunch");
        var single=new Meal(Path.Combine(stateDir,"single")){ThreeMeals=false};
        Confirm(!single.Ready(today.AddHours(12)) && single.TryFeed(today.AddHours(13)) && !single.Ready(dinner),"Single daily meal option");
        single.ThreeMeals=true;
        Confirm(!single.Ready(lunch) && single.Ready(dinner),"Changing schedules preserves lunch");
        using(var show=new EventWaitHandle(false,EventResetMode.AutoReset))
        using(cat=new Pet(meal,show)){
            ((Sounds)Read("sounds")).Enabled=false;
            cat.Location=new Point(-22000,-22000);
            cat.Show();
            try {
                Application.DoEvents();
                ((System.Windows.Forms.Timer)Read("timer")).Stop();
                Confirm(cat.Visible && Pose("wave"),"Transparent form");
                Confirm((bool)Read("wheelActive"),"Windows wheel registration");
                Console.WriteLine("Windows touch window registration "+Read("touchEnabled"));
                foreach(var name in new[]{"bell","mew","meow","purr"}) {
                    using(var sound=new System.Media.SoundPlayer(Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".wav"))){
                        sound.Load();
                        Confirm(sound.IsLoadCompleted,"Embedded "+name);
                    }
                }
                var chatter=(Chatter)Read("chatter");
                var bubble=(Layer)typeof(Chatter).GetField("bubble",Private).GetValue(chatter);
                Rectangle area=(Rectangle)Read("area");
                Confirm(chatter.Showing && area.Contains(bubble.Bounds),"Greeting bubble on screen");
                chatter.Tick(new Rectangle(area.Right-144,area.Top,144,108),area,0);
                Confirm(area.Contains(bubble.Bounds) && bubble.Top>=area.Top+108,"Bubble switches sides");
                chatter.Tick(cat.Bounds,area,1000);
                Confirm(!chatter.Showing,"Timed dismissal");
                CheckCoats();
                var art=(Artwork)Read("art");
                foreach(string key in new[]{"idle","walk","heart","wave","eat","hungry","play","curl","sleep","held","spin","turn","pivot","climb","jump","fall","groom","stretch","purr"}){
                    Call("Act",key,2d);
                    using(var stream=new MemoryStream(art.Frame(key,0)))
                    using(var picture=new Bitmap(stream)){
                        Confirm(picture.GetPixel(0,0).A==0 && picture.GetPixel(194,194).A==255,key);
                    }
                }
                Call("Act","idle",2d);
                Click();
                Confirm(Pose("purr"),"Head click");
                Touch(72,78);
                Confirm(Pose("heart"),"Body touch");
                Touch(105,84);
                Confirm(Pose("spin"),"Tail touch");
                Touch(70,90);
                Confirm(chatter.Showing && Pose("wave"),"Paw offers yarn");
                ((Action)typeof(Chatter).GetField("onClick",Private).GetValue(chatter))();
                Confirm((bool)Read("playing"),"Play bubble action");
                Call("EndGame");
                Set("nextRub",0d);
                var head=cat.PointToScreen(new Point(72,30));
                Call("ProcessTouch",1u,2u,head);
                Call("ProcessTouch",1u,1u,new Point(head.X+14,head.Y));
                Call("ProcessTouch",1u,1u,head);
                Confirm(Pose("purr") && (bool)Read("rubbing") && !(bool)Read("dragging"),"Stroke");
                Call("ProcessTouch",1u,4u,head);
                Call("Act","idle",2d);
                Set("gestureTime",-1d);
                Set("nextRub",0d);
                foreach(int x in new[]{-11,11,-11,11})Call("MovePetPointer",new Point(head.X+x,head.Y));
                Confirm(Pose("purr"),"Mouse or touchpad strokes without pressing");
                var menu=(ContextMenuStrip)Read("menu");
                ((ToolStripMenuItem)Read("oneMeal")).PerformClick();
                Confirm(!meal.ThreeMeals,"Choose one meal");
                ((ToolStripMenuItem)Read("threeMeals")).PerformClick();
                Confirm(meal.ThreeMeals,"Choose three meals");
                menu.Items[2].PerformClick();
                Confirm(Pose("curl"),"Nap");
                Call("NextAction");
                Confirm(Pose("sleep") && chatter.Showing,"Sleep and goodnight");
                Call("HandleScroll",120);
                Confirm((int)Read("queuedSteps")==0,"Undisturbed sleep");
                Click(); Confirm(Pose("wake"),"Wake");
                Call("NextAction");Confirm(Pose("stretch"),"Stretch on waking");
                menu.Items[3].PerformClick();
                Confirm((bool)Read("stationary") && !(bool)Read("wheelActive"),"Stay here");
                menu.Items[3].PerformClick();
                Call("BringBack");
                int ground=cat.Top;
                Call("HandleScroll",480);
                Call("TravelTick",0d);
                Confirm(Pose("pivot"),"Turning to face the window");
                Advance();
                Confirm(Pose("climb"),"Climbing");
                int previous=ground;
                for(int i=0;i<4;i++){
                    Advance();Confirm(cat.Top<previous && area.Contains(cat.Bounds),"Up one scroll step");
                    previous=cat.Top;
                }
                Confirm(Pose("hang"),"Hanging");
                Advance();Advance();
                Call("HandleScroll",-480);
                Call("TravelTick",0d);
                for(int i=0;i<4;i++){
                    Advance();Confirm(cat.Top>previous && area.Contains(cat.Bounds),"Down one scroll step");
                    previous=cat.Top;
                }
                Confirm(cat.Top==ground && Pose("idle"),"Back at taskbar");
                Call("ClimbWindow");
                for(int i=0;i<7 && !Pose("idle");i++)Advance();
                Confirm(Pose("idle") && cat.Top<ground && area.Contains(cat.Bounds),"Climb window and perch");
                Call("JumpDown");
                Advance();
                Confirm(Pose("idle") && cat.Top==ground,"Land safely");
                ((ToolStripMenuItem)Read("follow")).PerformClick();
                Call("HandleScroll",120);
                Confirm(!(bool)Read("wheelActive") && (int)Read("queuedSteps")==0,"Opt out of wheel");
                ((ToolStripMenuItem)Read("follow")).PerformClick();
                Call("ResizePet",2);
                Confirm(cat.Width==288,"Resize");
                Call("Roam");
                Confirm(Pose("turn"),"3D turn before walking");
                Call("NextAction");
                double target=(double)Read("walkTarget");
                Call("MoveToward",target,5000d,1d);
                Confirm(Pose("walk") && cat.Left==(int)target,"Walk");
                menu.Items[0].PerformClick();
                Confirm((bool)Read("playing") && ((Form)Read("ball")).Visible,"Play");
                Click();
                Confirm(Pose("walk"),"Toss");
                Call("EndGame");
                Confirm(!(bool)Read("playing") && !((Form)Read("ball")).Visible,"End game");
                CheckYarn(menu.Items[0]);
                var e=new MouseEventArgs(MouseButtons.Left,1,20,20,0);
                Call("OnMouseDown",e);
                typeof(Pet).GetField("down",Private).SetValue(cat,new Point(Cursor.Position.X+33,Cursor.Position.Y+24));
                Call("OnMouseMove",e);
                Confirm(Pose("held") && (bool)Read("dragging"),"Drag");
                Call("OnMouseUp",e);
                Confirm(Pose("wave"),"Drop");
                Call("ToggleVisibility");
                Confirm(!cat.Visible && !chatter.Showing && !(bool)Read("wheelActive"),"Hide and unregister");
                show.Set();
                Call("TickPet");
                Confirm(cat.Visible,"Restore");
                Call("RefreshMenu");
                Confirm(menu.Items[1].Enabled==meal.Ready(DateTime.Now),"Feed control");
            }finally{cat.Close();}
        }
    }
}
