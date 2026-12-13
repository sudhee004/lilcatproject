using System;
using System.Drawing;
using System.Speech.Synthesis;
using System.Windows.Forms;

internal sealed partial class Pet
{
    private readonly Chatter chatter=new Chatter();
    private readonly Sounds sounds=new Sounds();
    private SpeechSynthesizer voice;
    private ToolStripMenuItem follow,bubbles,soundItem,readAloud;
    private double inviteTime,nextNoise,quietUntil;
    private bool invitation=true;

    private void AddActivities()
    {
        menu.Items.Add(new ToolStripSeparator());
        Add("Turn around",Spin);
        Add("Climb window",ClimbWindow);
        Add("Jump down",JumpDown);
        follow=Add("Follow scrolling",delegate {
            follow.Checked=!follow.Checked;
            if(!follow.Checked) CancelTravel();
            UpdateWheel();
        });
        follow.Checked=true;
        menu.Items.Add(new ToolStripSeparator());
        soundItem=Add("Cat sounds",delegate {
            sounds.Enabled=!sounds.Enabled;
            soundItem.Checked=sounds.Enabled;
            if(sounds.Enabled) Noise("mew",0.8,true);
        });
        soundItem.Checked=sounds.Enabled;
        bubbles=Add("Speech bubbles",delegate {
            bubbles.Checked=!bubbles.Checked;
            if(!bubbles.Checked)chatter.Hide();
            else Say("Hello!",2.4);
        });
        bubbles.Checked=true;
        readAloud=Add("Read aloud",ToggleReadAloud);
    }
    private void BeginActivities()
    {
        UpdateWheel();
        EnableTouch();
        Say("Hi, Sudheesh!",3.4);
        Noise("mew",.65);
        inviteTime=Now+random.Next(45,80);
    }
    private void EndActivities()
    {
        ListenWheel(false);
        Quiet();
        if(voice!=null)voice.Dispose();
        sounds.Dispose();
        chatter.Dispose();
    }
    private void Quiet()
    {
        chatter.Hide();
        sounds.Stop();
        if(voice!=null)try { voice.SpeakAsyncCancelAll(); }catch(InvalidOperationException) {}
    }
    private void ToggleReadAloud()
    {
        try {
            if(readAloud.Checked) {
                readAloud.Checked=false;
                if(voice!=null)voice.SpeakAsyncCancelAll();
                return;
            }
            if(voice==null) voice=new SpeechSynthesizer { Rate=1, Volume=55 };
            voice.SetOutputToDefaultAudioDevice();
            readAloud.Checked=true;
            if(!Visible)BringBack();
            else Say("Hello, Sudheesh!",2.4);
        } catch(Exception) { VoiceUnavailable(); }
    }
    private void VoiceUnavailable()
    {
        readAloud.Checked=false;
        if(Visible)chatter.Say("Windows voice unavailable",Bounds,area,Now,4);
    }
    private void Say(string text,double duration,Action click=null)
    {
        if(!Visible)return;
        if(bubbles.Checked)chatter.Say(text,Bounds,area,Now,duration,click);
        if(readAloud.Checked && voice!=null)try {
            voice.SpeakAsyncCancelAll();
            voice.SpeakAsync(text);
        } catch(Exception) { VoiceUnavailable(); }
    }
    private void Noise(string clip,double gap=1.8,bool force=false)
    {
        if(!Visible || !sounds.Enabled || (!force && Now<nextNoise))return;
        nextNoise=Now+gap;
        sounds.Play(clip);
    }
    private void Invite()
    {
        Act("wave",2.0);
        Say("Play with me?",5.5,StartGame);
        if(!readAloud.Checked)Noise("mew",5);
        inviteTime=Now+random.Next(140,240);
    }
    private bool TryActivity()
    {
        if(Now>=inviteTime && (bubbles.Checked || readAloud.Checked)) {
            if(invitation)Invite();
            else {
                Act("wave",1.6);
                Say(random.Next(2)==0?"Hi, Sudheesh!":"Peekaboo!",3);
                inviteTime=Now+random.Next(100,180);
            }
            invitation=!invitation;
            return true;
        }
        int choice=random.Next(100);
        if(choice<19){ Act("groom",2.63);return true; }
        if(choice<27){ Act("stretch",2.0);return true; }
        if(!stationary && Now>quietUntil) {
            if(Bottom<area.Bottom-Height/3 && choice<64){ JumpDown();return true; }
            if(choice>88){ ClimbWindow();return true; }
            if(choice>82){ Spin();return true; }
        }
        return false;
    }
    private void Spin()
    {
        if(!Visible)BringBack();
        EndGame();
        CancelTravel();
        resting=false;
        Act("spin",2.0);
    }
}
