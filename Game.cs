using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Dystopian")]
[assembly: AssemblyProduct("Dystopian")]
[assembly: AssemblyVersion("1.5.2.0")]

partial class Game {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
    [DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);
    readonly Audio sound=new Audio();
    readonly Stopwatch timer=new Stopwatch();
    double last,acc;
    bool full,wasMax;
    Rectangle oldBounds;
    string hover="";
    readonly System.Windows.Forms.Timer pulse=new System.Windows.Forms.Timer();

    [STAThread] static void Main(){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var game=new Game()){
#if TEST
            game.Verify();
#else
            timeBeginPeriod(1);
            try{Application.Run(game);}finally{timeEndPeriod(1);}
#endif
        }
    }
    Game(){
        Text="Dystopian";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);LoadFrames();
        StartPosition=FormStartPosition.CenterScreen;
        var screen=Screen.FromPoint(Cursor.Position).WorkingArea;
        int w=Math.Min(1440,Math.Min((int)(screen.Width*.91),(int)((screen.Height-65)*1.6)));
        ClientSize=new Size(w,w*9/16);MinimumSize=new Size(640,390);BackColor=Color.Black;
        DoubleBuffered=true;ResizeRedraw=true;KeyPreview=true;
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque|ControlStyles.UserPaint,true);
        for(int i=0;i<rain.GetLength(0);i++){rain[i,0]=Rand(0,1440);rain[i,1]=Rand(0,624);rain[i,2]=Rand(340,850);}
        ResetGame(false);
        pulse.Interval=15;pulse.Tick+=delegate{Advance();};
        Shown+=delegate{sound.Start();timer.Start();pulse.Start();};
        Deactivate+=delegate{if(mode==ScreenMode.Fight)PauseGame();ClearKeys();};
        MouseMove+=delegate(object sender,MouseEventArgs e){
            hover=Target(e.X,e.Y);Cursor=hover==""?Cursors.Default:Cursors.Hand;
        };
        MouseLeave+=delegate{hover="";};
        MouseDown+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Right)Press(Keys.RButton);
            if(e.Button!=MouseButtons.Left)return;
            switch(Target(e.X,e.Y)){
                case "sound":Press(Keys.M);break;
                case "full":FullScreen();break;
                case "start":StartDuel();break;
                case "practice":StartPractice();break;
                case "controls":ToggleControls();break;
                case "title":ResetGame(false);break;
                case "skip":EndIntro();break;
                case "pause":PauseGame();break;
                case "exit":Close();break;
                default:Press(Keys.LButton);break;
            }
        };
        MouseUp+=delegate(object sender,MouseEventArgs e){held.Remove(e.Button==MouseButtons.Right?Keys.RButton:Keys.LButton);};
        KeyUp+=delegate(object sender,KeyEventArgs e){held.Remove(e.KeyCode);};
    }
    protected override bool IsInputKey(Keys key){return true;}
    protected override void WndProc(ref Message m){
        if(m.Msg==0x100&&(m.LParam.ToInt64()&(1L<<30))==0)Press((Keys)m.WParam.ToInt32());
        base.WndProc(ref m);
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            pulse.Dispose();sound.Dispose();city.Dispose();
            if(backdrop!=null)backdrop.Dispose();
            if(titleLights!=null)titleLights.Dispose();
            foreach(var cell in cells)if(cell!=null)cell.Dispose();
            foreach(var f in fonts.Values)f.Dispose();
            brush.Dispose();pen.Dispose();alpha.Dispose();
        }
        base.Dispose(disposing);
    }
    void FullScreen(){
        if(full){
            FormBorderStyle=FormBorderStyle.Sizable;Bounds=oldBounds;
            if(wasMax)WindowState=FormWindowState.Maximized;
        }else{
            Rectangle bounds=Screen.FromControl(this).Bounds;
            wasMax=WindowState==FormWindowState.Maximized;WindowState=FormWindowState.Normal;oldBounds=Bounds;
            FormBorderStyle=FormBorderStyle.None;Bounds=bounds;
        }
        full=!full;
    }
    void Advance(){
        double now=timer.Elapsed.TotalSeconds;
        acc+=Math.Min(.085,now-last);last=now;
        if(WindowState==FormWindowState.Minimized){acc=0;return;}
        while(acc>=Step){Tick();acc-=Step;}
        Invalidate();
    }
    bool InDuel{get{return mode==ScreenMode.Fight||mode==ScreenMode.Pause;}}
    string Target(int mx,int my){
        double z=Math.Min(ClientSize.Width/1440.0,ClientSize.Height/810.0);
        double x=(mx-ClientSize.Width*.5)/z+720,y=(my-ClientSize.Height*.5)/z+405;
        if(controlsOpen)return Math.Abs(x-720)<169&&Math.Abs(y-682)<31?"controls":"";
        if(Math.Abs(y-54)<26){
            if(Math.Abs(x-1374)<26)return "full";
            if(Math.Abs(x-1315)<26)return InDuel?"pause":"sound";
            if(InDuel&&Math.Abs(x-1256)<26)return "sound";
        }
        if(mode==ScreenMode.Fight&&Opening&&Math.Abs(x-113)<92&&Math.Abs(y-54)<26)return "skip";
        if(Math.Abs(x-720)>169)return "";
        if(mode==ScreenMode.Title&&Math.Abs(y-429)<31)return "start";
        if(mode==ScreenMode.Title&&Math.Abs(y-510)<31)return "practice";
        if(mode==ScreenMode.Title&&Math.Abs(y-591)<31)return "controls";
        if(mode==ScreenMode.Pause&&Math.Abs(y-359)<31)return "pause";
        if(mode==ScreenMode.Pause&&Math.Abs(y-438)<31)return "controls";
        if(mode==ScreenMode.Pause&&Math.Abs(y-517)<31)return "start";
        if((mode==ScreenMode.Pause||mode==ScreenMode.Won||mode==ScreenMode.Lost)&&Math.Abs(y-596)<31)return "title";
        if(!InDuel&&after>.48&&Math.Abs(y-502)<31)return "start";
        if(mode!=ScreenMode.Fight&&Math.Abs(x-720)<68&&Math.Abs(y-683)<20)return "exit";
        return "";
    }
    void Rule(double y){
        for(int j=-1;j<=1;j++)Glow(715+12*j,y+6,723+12*j,y-6,Pink,2.4);
        foreach(int s in new[]{1,-1})Glow(720+26*s,y,720+194*s,y,Mint,1.5);
    }
    void Command(string id,string key,string label,int y){
        bool hot=hover==id;
        Color color=hot?Pink:Mint;
        Panel(551,y-30,338,60,14,color,hot);
        Glow(551,y-12,551,y+24,color,3);
        Glow(843,y+30,874,y+30,Pink,2.4);
        if(key.Length>0){
            Box(566,y-17,77,34,Fade(color,.13));
            Label(key,605,y,17,color);
            Stroke(651,y+16,659,y-16,Fade(color,.64),1.5);
        }
        Label(label,key.Length>0?756:720,y,label.Length>=15?19:20,Ivory);
        for(int i=0;i<2;i++)Stroke(855+i*8,y+7,862+i*8,y-7,hot?Ivory:Pink,2.6);
    }
    void DrawMenu(){
        bool paused=mode==ScreenMode.Pause,won=mode==ScreenMode.Won;
        if(controlsOpen){DrawControls();return;}
        if(mode==ScreenMode.Title){
            DrawTitleLights();
            Command("start","SPACE","CHALLENGE",429);
            Command("practice","3","PHASE 3 PRACTICE",510);
            Command("controls","C","CONTROLS",591);
        }else if(mode==ScreenMode.Fight){
            SceneTitles();
        }else if(paused){
            OverlayTitle("P A U S E D",219,Mint);
            Command("pause","ESC","RESUME",359);
            Command("controls","C","CONTROLS",438);
            Command("start","R",practice?"RESTART PHASE 3":"RESTART DUEL",517);
            Command("title","","MAIN MENU",596);
        }else{
            OverlayTitle(won?"V I C T O R Y":"D E F E A T",255,won?Mint:Pink);
            Label(won?"The city falls silent.    •    "+elapsed.ToString("0.0")+" s":
                phase==1?"Jump over a rush or dash through it.":"Strike down from above to bounce off an android.",720,361,23,Ivory);
            Label(won?
                (practice?"Phase 3 practice cleared.":phase==3?"All three phases cleared.":"Clear phase II without taking a hit to unlock phase III."):"The sentinels await another challenge.",720,401,20,Mint);
            if(after>.48)Command("start","R",won?"PLAY AGAIN":"RETRY",502);
            Command("title","","MAIN MENU",596);
        }
        if(mode!=ScreenMode.Fight)Label("QUIT GAME",720,683,17,hover=="exit"?Pink:Mint,false,true);
    }
    void Hud(){
        if(controlsOpen)return;
        SystemButton("sound",InDuel?1256:1315);SystemButton("full",1374);
        if(!InDuel)return;
        SystemButton("pause",1315);
        if(Opening||mode==ScreenMode.Pause)return;
        SuitHud();
        if(InDuel&&transition<=0){
            Label(phase==1?"01   /   THE SENTINEL":phase==2?"02   /   TWIN SENTINELS":"03   /   THE TRIAD",720,42,22,Mint,false,true);
            double w=(448-30*(phase-1))/(double)phase;
            for(int i=0;i<phase;i++){
                Bot b=bots[i];double x=496+i*(w+30),len=(w-4)*b.HP/b.MaxHP;
                Panel(x-2,62,w+4,14,4,Fade(b.Tint,.68),false);
                if(len>0)Glow(x+2,69,x+2+len,69,b.Flash>0?Ivory:b.Tint,6);
            }
            if(phase==2&&clean)Label("H I T L E S S",720,96,14,Mint,true);
        }
        if(tipTime>0&&mode==ScreenMode.Fight)Label(tip,720,transition>0?54:694,18,Mint,true,true);
    }
    void ToggleControls(){
        if(mode!=ScreenMode.Title&&mode!=ScreenMode.Pause)return;
        controlsOpen=!controlsOpen;ClearKeys();hover="";sound.Tone(540,780,.17,.12);
    }
    void ControlRow(int x,int y,string key,string action){
        Panel(x,y-18,139,36,8,Fade(Mint,.62),false);
        Label(key,x+69,y,17,Mint);
        var size=g.MeasureString(action,GetFace(20,true));
        Label(action,x+157+size.Width/2,y-1,20,Ivory,true);
    }
    void DrawControls(){
        Box(0,0,1440,810,Fade(Night,.87));
        Label("C O N T R O L S",720,113,54,Mint);Rule(170);
        Label("MOVEMENT  &  COMBAT",470,225,20,Pink);
        Label("SKILLS  &  SYSTEM",970,225,20,Pink);
        Stroke(720,211,720,536,Fade(Mint,.46));
        ControlRow(264,283,"A/D  or  ←/→","Move left or right");
        ControlRow(264,340,"SPACE","Jump · tap again in air");
        ControlRow(264,397,"LEFT CLICK","Slash · hold to repeat");
        ControlRow(264,454,"W  /  S","Aim up / down in air");
        ControlRow(264,511,"RIGHT CLICK","Dash through attacks");
        ControlRow(776,283,"E","Laser pistol · 2 bars");
        ControlRow(776,340,"HOLD F","Heal still or in air · "+HealCost+" bars");
        ControlRow(776,397,"X","Overdrive · 4 seconds");
        ControlRow(776,454,"ESC / P  ·  R","Pause / resume · retry");
        ControlRow(776,511,"M  /  F11","Sound / fullscreen");
        Label("OVERDRIVE    /    Left click fires sword lasers. Deal 10% more damage and block one hit.",720,572,20,Ivory,true);
        Label("Each hit restores half a bar. After Overdrive ends, land 12 hits to recharge it.",720,606,20,Mint,true);
        Command("controls","ESC","BACK",682);
    }
    protected override void OnPaint(PaintEventArgs e){Draw(e.Graphics,ClientSize.Width,ClientSize.Height);}
    void Draw(Graphics target,int width,int height){
        if(width<=0||height<=0)return;
        g=target;g.Clear(Color.Black);var root=g.Save();
        float z=Math.Min(width/1440f,height/810f);
        double zoom=SceneZoom;
        if(zoom==1)Background(width,height,z);
        g.TranslateTransform((width-1440*z)*.5f,(height-810*z)*.5f);g.ScaleTransform(z,z);
        g.SetClip(new Rectangle(0,0,1440,810));
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode=InterpolationMode.Bilinear;
        var world=g.Save();
        if(zoom!=1)FrameScene(zoom);
        if(shake>0)g.TranslateTransform((float)Rand(-shake,shake),(float)Rand(-shake,shake));
        DrawShip();Weather();DrawStage();
        Effects();if(mode!=ScreenMode.Title)Player();g.Restore(world);
        if(hurtFlash>0)Box(0,0,1440,810,Fade(Colors[1],hurtFlash*.46));
        DrawMenu();Hud();g.Restore(root);
    }
}

