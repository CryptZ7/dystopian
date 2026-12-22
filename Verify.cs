using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;

partial class Game {
    static void Require(bool pass,string label){
        if(!pass){Console.Error.WriteLine("Failed: "+label);Environment.Exit(1);}
        Console.WriteLine("Passed: "+label);
    }
    void CaptureFrame(string name){
        using(var bmp=new Bitmap(1280,720,PixelFormat.Format32bppPArgb))
        using(var screen=Graphics.FromImage(bmp)){
            Draw(screen,1280,720);bmp.Save("bin/"+name+".png",ImageFormat.Png);
        }
    }
    void Steps(int n){for(int i=0;i<n;i++)Tick();}
    void VerifyReveal(int w,int h){
        ResetGame(true);StartTeamPhase(2);
        bots[0].X=149;bots[1].X=1291;
        Hit(bots[0],12);Hit(bots[1],12);
        Require(clean&&transition>0&&mode==ScreenMode.Fight,"normal hitless transition begins");
        using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
        using(var view=Graphics.FromImage(bmp)){
            for(int i=0;i<685;i++){
                try{Tick();Draw(view,w,h);}
                catch(Exception ex){
                    Console.WriteLine("Rendering {0}x{1}, tick {2}, phase {3}, cut {4:R}: {5}",w,h,i,phase,CutTime,ex);
                    Environment.Exit(1);
                }
            }
        }
        Require(phase==3&&bots.Length==3&&pattern>0,"every reveal frame and first Phase 3 attack");
        ResetGame(false);
    }
    void Pilot(){
        var b=bots.FirstOrDefault(z=>z.Mode==Stage.Warn||z.Mode==Stage.Strike)??bots.FirstOrDefault(z=>z.Mode==Stage.Recover);
        var input=new HashSet<Keys>();
        if(transition>0)input.Add(Keys.F);
        else if(b!=null){
            double dx=b.X-p.X,dist=Math.Abs(dx);
            if(b.Kind==Attack.Uppercut&&b.Mode!=Stage.Recover){
                if(Math.Abs(p.X-b.Target)<220)input.Add(b.Face>0?Keys.A:Keys.D);
                if(b.Mode==Stage.Strike||b.Time>b.Windup-.15)input.Add(Keys.Space);
                if(!p.Ground){input.Add(Keys.S);input.Add(Keys.LButton);}
            }else if(b.Kind==Attack.Rush&&b.Mode!=Stage.Recover){
                bool close=bots.Any(z=>z.Mode==Stage.Strike&&z.Kind==Attack.Rush&&(p.X-z.X)*z.Face>=0&&Math.Abs(z.X-p.X)<450);
                if(close||(b.Linked&&b.Mode==Stage.Warn&&b.Time>b.Windup-.16&&Math.Min(p.X,1440-p.X)<385))input.Add(Keys.Space);
                if(!p.Ground){input.Add(Keys.S);input.Add(Keys.LButton);}
            }else if((b.Kind==Attack.Fall||b.Kind==Attack.Diagonal)&&b.Mode!=Stage.Recover){
                if(Math.Abs((b.Kind==Attack.Fall?b.X:b.Target)-p.X)<110)input.Add(p.X<720?Keys.D:Keys.A);
            }else{
                if(dist>87||(dx*p.Face<0&&dist>55))input.Add(dx>0?Keys.D:Keys.A);
                if(b.Kind==Attack.Pulse&&b.Mode==Stage.Warn&&b.Time>b.Windup-.19)input.Add(Keys.Space);
                if(p.Y<b.Y-45)input.Add(Keys.S);
                if(dist<136)input.Add(Keys.LButton);
            }
            if(p.Energy>=2&&phase>1&&p.Gun<=0&&b.Mode==Stage.Warn&&p.Ground)input.Add(Keys.E);
        }
        held.IntersectWith(input);
        foreach(var k in input)Press(k);
    }
    void VerifyMoves(){
        ResetGame(true);clock=50;Press(Keys.Space);Steps(44);
        Require(!p.Ground&&p.AirJump&&p.Y<450,"holding jump saves second jump");
        held.Remove(Keys.Space);Press(Keys.Space);Steps(11);CaptureFrame("doublejump");
        Require(p.VY< -650&&!p.AirJump&&p.AirDash&&p.Y<375,"second jump leaves air dash available");
        double speed=p.VY;held.Remove(Keys.Space);Press(Keys.Space);Tick();
        Require(p.VY>speed,"no third jump");
        Steps(120);Require(p.Ground&&p.AirJump,"landing restores double jump");
        for(int count=1;count<=3;count++){
            ResetGame(true);phase=count;
            bots=count==1?new[]{new Bot(0)}:Enumerable.Range(1,count).Select(id=>new Bot(id)).ToArray();
            var used=new HashSet<int>();
            for(int i=0;i<24;i++){
                foreach(var d in bots)d.Mode=Stage.Away;
                Schedule();
                foreach(var d in bots)if(d.Mode==Stage.Warn&&d.Kind==Attack.Uppercut)used.Add(d.Id);
            }
            Require(used.Count==count,"uppercut in every android rotation, phase "+count);
        }
        foreach(int id in new[]{0,1,2,3}){
            ResetGame(true);phase=id==0?1:id==3?3:2;
            bots=Enumerable.Range(id==0?0:1,phase).Select(n=>new Bot(n)).ToArray();
            var b=bots.First(d=>d.Id==id);
            p.X=id%2==0?455:985;
            Cue(b,Attack.Uppercut);clock=20;pattern=3;
            double target=p.X;p.X=target-b.Face*320;p.Y=400;
            while(b.Mode==Stage.Warn)UpdateBot(b);
            while(b.Time<.45*b.Active)UpdateBot(b);
            Require(b.Y==581&&(b.X-b.StartX)*b.Face>260&&b.Target==target,"low dash with locked target "+id);
            while(b.Time<.86*b.Active)UpdateBot(b);
            Require(b.Y<450&&b.X*b.Face>target*b.Face&&BladeAngle(b)<-1,"rising uppercut "+id);
            if(id==3)CaptureFrame("uppercut");
            p.X=b.X+b.Face*(UppercutGrip(b.Time/b.Active)+65*Math.Cos(BladeAngle(b)));p.Y=b.Y+7+65*Math.Sin(BladeAngle(b));
            UpdateBot(b);Require(p.HP==(id==3?4:5),"curved blade damage "+id);
            for(int i=0;i<145;i++)UpdateBot(b);
            Require(b.Mode==Stage.Away&&b.Y==581,"lands and recovers "+id);
        }
    }
    void VerifyOverdrive(){
        ResetGame(true);clock=40;
        Require(p.Charge==12&&!p.Powered,"ultimate ready on spawn");
        Press(Keys.X);Steps(38);CaptureFrame("shield");
        Press(Keys.LButton);Tick();held.Remove(Keys.LButton);
        Require(p.Powered&&p.Shield&&beam>0&&redBeam&&p.Slash==0&&bots[0].HP==13.9&&p.Energy==.5,"free sword laser, 10% damage and energy gain");
        Require(p.Charge==0,"sword laser grants no ultimate charge");
        CaptureFrame("overdrive");
        Press(Keys.P);int left=p.Overdrive;Steps(50);Require(p.Overdrive==left,"pause freezes ultimate");
        Press(Keys.P);Steps(35);p.Energy=2;Press(Keys.E);Tick();
        Require(bots[0].HP==10.6&&p.Charge==0&&p.Energy==.5,"boosted pistol restores energy only");
        Hurt(p.X+30,new Bot(3));
        Require(!p.Shield&&p.HP==6&&p.Inv>0,"shield absorbs a two-heart attack");
        p.Inv=0;Hurt(p.X+30,new Bot(3));Require(p.HP==4,"shield blocks once");
        Steps(p.Overdrive-1);Require(p.Powered,"ultimate active before four seconds");
        Tick();Require(!p.Powered&&!p.Shield&&p.Charge==0,"four-second expiry with empty meter");
        for(int i=0;i<11;i++)Hit(bots[0],1);
        StartTeamPhase(2);transition=0;
        held.Remove(Keys.X);Press(Keys.X);
        Require(p.Charge==11&&!p.Powered,"11 hits cannot reactivate");
        Hit(bots[0],1);held.Remove(Keys.X);Press(Keys.X);
        Require(p.Powered&&p.Charge==0&&p.Shield,"12th hit restores ultimate");
        ResetGame(true);clock=40;Press(Keys.X);Steps(480);Press(Keys.LButton);Tick();
        Require(!p.Shield&&!p.Powered&&p.Slash>0,"unused shield expires and sword returns");
        foreach(int side in new[]{-1,1}){
            ResetGame(true);phase=2;p.X=side<0?LeftWall:RightWall;p.Dash=.14;
            GateContact();GateContact();
            Require(p.HP==5&&!clean&&p.VX*side<0&&p.Dash==0,"barrier shock and knockback "+side);
        }
        ResetGame(true);phase=2;p.X=RightWall;Press(Keys.X);GateContact();
        Require(p.HP==6&&!p.Shield&&clean,"shield absorbs barrier without losing hitless");
    }
    void VerifyBalance(){
        ResetGame(true);p.HP=5;p.Energy=3;Press(Keys.F);Steps(50);
        Require(p.HP==5&&p.Energy==3,"no early charge or heal");
        Tick();Require(p.HP==6&&p.Energy==0,"ground heal after 0.42 seconds");
        ResetGame(true);p.HP=4;p.Energy=2.5;Press(Keys.F);Steps(55);
        Require(p.HP==4&&p.Energy==2.5,"under three bars cannot heal");
        ResetGame(true);p.HP=5;p.Energy=3;Press(Keys.Space);Press(Keys.D);Press(Keys.F);
        Steps(31);CaptureFrame("airheal");Steps(20);
        Require(!p.Ground&&p.X>490&&p.HP==6&&p.Energy==0,"moving midair heal");
        ResetGame(true);phase=2;
        var b=new Bot(2){X=p.X+32,Y=581,Mode=Stage.Recover,Recovery=.9};
        UpdateBot(b);Require(p.HP==6&&clean,"wing graze is safe");
        b.X=p.X+12;UpdateBot(b);UpdateBot(b);
        Require(p.HP==5&&!clean,"recovery contact costs one heart and breaks hitless once");
        ResetGame(true);phase=3;
        b=new Bot(3){X=p.X,Y=581,Mode=Stage.Warn,Windup=1};
        p.Dash=.1;UpdateBot(b);Require(p.HP==6,"dash ignores contact");
        p.Dash=0;UpdateBot(b);Require(p.HP==4,"third android contact costs two hearts");
        ResetGame(true);phase=3;
        b=new Bot(3){X=p.X-65,StartX=p.X-65,Y=581,Mode=Stage.Strike,Kind=Attack.Rush,Face=1,Active=.76};
        UpdateBot(b);Require(p.HP==4,"third android blade costs two hearts");
        ResetGame(true);phase=3;
        b=new Bot(3){X=p.X,Y=513,Mode=Stage.Warn,Kind=Attack.Pulse,Windup=0,Active=.15};
        UpdateBot(b);Tick();Require(p.HP==4,"third android pulse costs two hearts");
        ResetGame(true);p.HP=1;Hurt(p.X,b);Require(p.HP==0&&mode==ScreenMode.Lost,"two-heart lethal hit");
    }
    void Verify(){
        VerifyReveal(1280,720);
        CaptureFrame("title");
        using(var small=new Bitmap(640,390,PixelFormat.Format32bppPArgb))
        using(var view=Graphics.FromImage(small)){
            Draw(view,640,390);small.Save("bin/title-small.png",ImageFormat.Png);
        }
        Require(Target(ClientSize.Width/2,(int)(ClientSize.Height*510.0/810))=="practice","practice button");
        Press(Keys.D3);Steps(15);
        Require(practice&&phase==3&&bots.Length==3&&bots.All(b=>b.Mode==Stage.Warn)&&!Opening&&p.HP==6,"instant triad practice");
        Press(Keys.Escape);Press(Keys.R);
        Require(practice&&phase==3&&mode==ScreenMode.Fight,"restart practice from pause");
        Steps(3600);Require(mode==ScreenMode.Lost&&after>.48,"practice defeat");
        Press(Keys.R);Require(phase==3&&p.HP==6&&practice,"retry stays in practice");
        ResetGame(false);Require(!practice&&phase==1,"return to main menu clears practice");
        Press(Keys.C);CaptureFrame("controls");
        Require(controlsOpen&&Target(ClientSize.Width/2,(int)(ClientSize.Height*682.0/810))=="controls","title controls and back");
        Press(Keys.Escape);Press(Keys.Space);Steps(100);CaptureFrame("entry");
        Require(Opening&&p.X>0&&p.X<120&&elapsed==0,"entrance blocks combat");
        Steps(126);CaptureFrame("gate");
        Press(Keys.Escape);double introPause=intro;Press(Keys.C);Steps(60);
        Require(mode==ScreenMode.Pause&&controlsOpen&&introPause==intro,"controls preserve paused intro");
        Press(Keys.Escape);Require(!controlsOpen&&mode==ScreenMode.Pause,"back returns to pause");
        Press(Keys.Escape);Steps(142);CaptureFrame("wake");
        Steps(112);CaptureFrame("lift");Steps(140);
        Require(!Opening&&p.X==368&&p.HP==6&&mode==ScreenMode.Fight,"walk-in completes");
        ResetGame(false);Press(Keys.Space);held.Clear();Press(Keys.Space);
        Require(!Opening&&p.Ground&&p.X==368,"skip intro");
        Press(Keys.Space);Steps(32);
        Require(p.Y<470,"jump");Press(Keys.W);Press(Keys.LButton);Steps(2);
        Require(p.Angle== -PI/2&&p.Slash>0,"upward attack");Press(Keys.RButton);Steps(14);
        Require(p.X>500&&p.Dash>0,"dash during slash");Press(Keys.Escape);double time=elapsed;Steps(90);
        Require(mode==ScreenMode.Pause&&time==elapsed,"pause");CaptureFrame("paused");Press(Keys.Escape);Steps(2500);
        Require(mode==ScreenMode.Lost,"defeat");Press(Keys.R);Require(mode==ScreenMode.Fight&&p.HP==6&&!Opening,"retry skips walk-in");
        VerifyMoves();VerifyBalance();VerifyOverdrive();
        ResetGame(true);p.Energy=2;Press(Keys.E);Steps(1);
        Require(p.Energy==.5&&bots[0].HP==12,"laser cost, hit and refund");
        bool triad=false,shot=false;
        bool[] captured=new bool[6];
        double[] marks={.87,2.11,.76,2.3,3.16,4.89};
        string[] names={"second","join","unmask","ship","release","formation"};
        for(int run=0;run<2;run++){
            ResetGame(true);bool extraHit=false;
            for(int i=0;i<120*140&&mode==ScreenMode.Fight;i++){
                if(i%6==0){
                    if(run==1&&phase==2&&!extraHit){
                        ClearKeys();extraHit=!clean;
                    }else Pilot();
                }
                Tick();
                if(transition>0&&run==0)for(int j=0;j<marks.Length;j++){
                    if(!captured[j]&&phase==(j<2?1:2)&&CutTime>=marks[j]){
                        CaptureFrame(names[j]);captured[j]=true;
                    }
                }
                if(beam>0&&!shot){CaptureFrame("laser");shot=true;}
                if(phase==3&&!triad&&bots[2].Time>.5){CaptureFrame("triad");triad=true;}
            }
            Console.WriteLine("Run {0} ended in {1}, phase {2}, HP {3}, time {4:F2}",run,mode,phase,p.HP,elapsed);
            Require(mode==ScreenMode.Won&&phase==(run==0?3:2),run==0?"hitless unlock and triad victory":"normal victory");
            Steps(180);CaptureFrame("victory"+run);
        }
        Require(captured.All(z=>z),"both entrances and ship launch rendered");
        ResetGame(true);
        using(var bmp=new Bitmap(1280,720,PixelFormat.Format32bppPArgb))
        using(var screen=Graphics.FromImage(bmp)){
            var sw=Stopwatch.StartNew();
            for(int i=0;i<90;i++){Steps(2);Draw(screen,1280,720);}
            Console.WriteLine("1280x720 mean render time {0:F2} ms",sw.Elapsed.TotalMilliseconds/90);
        }
    }
}
