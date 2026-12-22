using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Linq;

// Simulation is independent of refresh rate and uses a 1440 x 810 world.
partial class Game : Form {
    const double Step=1.0/120, Speed=1.35, Floor=624, LeftWall=108, RightWall=1332;
    const double LaserCost=2, HealCost=3, HealDuration=.42;
    const int ChargeHits=12,UltimateTicks=4*120;
    const double PI=Math.PI;
    static double Clamp(double x,double l,double h){return Math.Min(h,Math.Max(l,x));}
    static double Dist(double x,double y){return Math.Sqrt(x*x+y*y);}
    static double Lerp(double a,double b,double t){return a+(b-a)*t;}
    static double Dec(double x){return Math.Max(0,x-Step);}
    static readonly Color[] Colors={RGB(0xff8940),RGB(0xff6248),RGB(0xffbc51),RGB(0xc380ff)};
    enum ScreenMode { Title, Fight, Pause, Lost, Won }
    enum Attack { Rush, Fall, Pulse, Diagonal, Uppercut, Pair }
    enum Stage { Idle, Away, Warn, Strike, Recover }
    class Suit {
        public double X=368,Y=604,VX,VY,Coyote=.095,Dash,Cooldown,Heal,Slash,Delay,Angle,Inv,Stun,Gun,Aim,Energy;
        public bool Ground=true,AirDash=true,AirJump=true,Bounce;
        public int Face=1,HP=6,Combo=1;
        public int Charge=ChargeHits,Overdrive;
        public bool Shield;
        public bool Powered {get{return Overdrive>0;}}
    }
    class Bot {
        public int Id,MaxHP,Face=-1,LastHit=-1;
        public double HP;
        public double X=1073,Y=568,StartX,StartY,Target,Time,Windup,Active,Recovery,Flash;
        public bool Linked;
        public Stage Mode;
        public Attack Kind;
        public Color Tint {get{return Colors[Id];}}
        public int Damage {get{return Id==3?2:1;}}
        public Bot(int id){Id=id;HP=MaxHP=id==0?15:12;Mode=id==0?Stage.Idle:Stage.Away;}
    }
    class Pulse {public double X,V;public Bot Owner;}
    class Spark {public double X,Y,VX,VY,Size,Life,Duration;public int Type;public Color C;}
    ScreenMode mode;
    Suit p;
    Bot[] bots;
    readonly List<Pulse> shots=new List<Pulse>();
    readonly List<Spark> sparks=new List<Spark>();
    readonly HashSet<Keys> held=new HashSet<Keys>();
    readonly Random rng=new Random(39);
    int phase,turn,pattern,swing,beat;
    bool clean,practice;
    double jump,dash,slash,laser,elapsed,visual,after,freeze,shake,transition,clock,beatTime,hurtFlash,tipTime;
    double beam,fromX,fromY,toX,toY;
    bool redBeam;
    string tip;
    double Rand(double a,double b){return Lerp(a,b,rng.NextDouble());}
    bool Down(Keys k){return held.Contains(k);}
    void ClearKeys(){held.Clear();jump=dash=slash=laser=0;}
    void ResetGame(bool playing){
        controlsOpen=practice=false;intro=0;hover="";
        ClearKeys();p=new Suit();phase=1;clean=true;bots=new[]{new Bot(0)};
        shots.Clear();sparks.Clear();pattern=turn=beat=swing=0;
        beam=elapsed=after=freeze=shake=transition=hurtFlash=tipTime=0;
        clock=.48;beatTime=.2;
        mode=playing?ScreenMode.Fight:ScreenMode.Title;
        if(playing){sound.Bell(293.66);Burst(p.X,Floor,24,Mint,180);}
    }
    void StartTeamPhase(int number){
        phase=number;turn=pattern=beat=0;
        bots=Enumerable.Range(1,phase).Select(i=>new Bot(i)).ToArray();
        clock=.1;sound.Bell(164.81);
    }
    void StartPractice(){
        ResetGame(true);practice=true;arrivalTarget=p.X;
        StartTeamPhase(3);
    }
    void PauseGame(){
        if(mode==ScreenMode.Fight)mode=ScreenMode.Pause;
        else if(mode==ScreenMode.Pause)mode=ScreenMode.Fight;
        ClearKeys();
    }
    void Hint(string s){tip=s;tipTime=1.6;}
    void Press(Keys k){
        if(Down(k))return;
        if(k==Keys.M){sound.Muted=!sound.Muted;return;}
        if(k==Keys.F11){FullScreen();return;}
        if(controlsOpen){
            if(k==Keys.Escape||k==Keys.C||k==Keys.Enter)ToggleControls();
            return;
        }
        if(k==Keys.C){ToggleControls();return;}
        if(mode==ScreenMode.Title&&(k==Keys.D3||k==Keys.NumPad3)){StartPractice();return;}
        if(k==Keys.Escape||k==Keys.P){PauseGame();return;}
        bool start=k==Keys.Space||k==Keys.Enter;
        if((mode==ScreenMode.Title&&start)||(mode==ScreenMode.Pause&&k==Keys.R)||
            ((mode==ScreenMode.Lost||mode==ScreenMode.Won)&&after>.48&&(start||k==Keys.R))){
            StartDuel();held.Add(k);return;
        }
        if(mode!=ScreenMode.Fight)return;
        if(Opening){if(start)EndIntro();return;}
        held.Add(k);
        if(k==Keys.Space||k==Keys.Z)jump=.135;
        if(k==Keys.LButton)slash=.12;
        if(k==Keys.RButton)dash=.135;
        if(k==Keys.E)laser=.22;
        if(k==Keys.X)ActivateUltimate();
        if(k==Keys.F){
            if(p.HP>=6)Hint("Health is full");
            else if(p.Energy<HealCost)Hint("Healing requires "+HealCost+" energy bars");
            else if(p.Ground&&p.VX!=0)Hint("Stop or jump to heal");
        }
    }
    void Burst(double x,double y,int count,Color c,double speed=320){
        for(int i=0;i<count;i++){
            double a=Rand(0,2*PI),s=Rand(24,speed),life=Rand(.19,.69);
            sparks.Add(new Spark{X=x,Y=y,VX=Math.Cos(a)*s,VY=Math.Sin(a)*s-50,Life=life,Duration=life,
                C=i%3==0?Ivory:c,Type=i%2,Size=Rand(1,4)});
        }
    }
    void Ripple(double x,double y,Color c,double radius=92,double life=.33){
        sparks.Add(new Spark{X=x,Y=y,C=c,Life=life,Duration=life,Type=2,Size=radius});
    }
    void ActivateUltimate(){
        if(p.Powered||transition>0)return;
        if(p.Charge<ChargeHits){
            int left=ChargeHits-p.Charge;
            Hint(left+(left==1?" hit":" hits")+" until Overdrive");return;
        }
        p.Overdrive=UltimateTicks;p.Charge=0;p.Shield=true;
        p.Delay=p.Slash=p.Gun=beam=tipTime=0;
        Ripple(p.X,p.Y,Scarlet,136,.45);Burst(p.X,p.Y,30,Scarlet,300);
        sound.Tone(98,784,.38,.25);sound.Bell(392);
    }
    void GateContact(){
        if(p.Inv>0||p.Y<338||p.X>LeftWall&&p.X<RightWall)return;
        double x=p.X<=LeftWall?78:1362;
        p.Dash=0;
        Burst(x,p.Y,20,Mint,245);sound.Noise(.24,.18);
        Hurt(x,null);
    }
    void Hurt(double x,Bot source){
        if(p.Inv>0||p.Dash>0||p.HP==0||mode!=ScreenMode.Fight)return;
        if(p.Shield){
            p.Shield=false;p.Inv=.85;
            Ripple(p.X,p.Y,Scarlet,88);Burst(p.X,p.Y,22,Scarlet);
            sound.Tone(1047,220,.25,.17);return;
        }
        if(phase==2)clean=false;
        p.HP=Math.Max(0,p.HP-(source==null?1:source.Damage));p.Inv=1.18;p.Stun=.18;p.VX=x<p.X?355:-355;p.VY=-317;
        p.Ground=false;p.Heal=p.Slash=0;shake=11;freeze=.09;hurtFlash=.4;
        sound.Tone(179,32,.45,.46);sound.Noise(.27,.18);
        Burst(p.X,p.Y,23,Colors[1]);Ripple(p.X,p.Y,Ivory);
        if(p.HP==0){
            mode=ScreenMode.Lost;after=0;ClearKeys();Burst(p.X,p.Y,70,Mint,465);sound.Bell(92);
        }
    }
    void Hit(Bot b,int damage){
        b.Flash=.122;b.HP=Math.Max(0,Math.Round(b.HP-damage*(p.Powered?1.1:1),1));shake=4.7;freeze=.042;
        if(!p.Powered)p.Charge=Math.Min(ChargeHits,p.Charge+1);
        p.Energy=Math.Min(6,p.Energy+.5);
        Burst(b.X,b.Y,18,b.Tint);Ripple(b.X,b.Y,Ivory,62,.23);
        sound.Noise(.18,.14);sound.Tone(1030,208,.13,.2);sound.Tone(160,56,.17,.32);
        if(b.HP>0)return;
        b.Mode=Stage.Away;shake=10;freeze=.1;sound.Bell(392);
        Burst(b.X,b.Y,62,b.Tint,550);Ripple(b.X,b.Y,b.Tint,226,.53);
        if(bots.Any(z=>z.HP>0))return;
        shots.Clear();transition=Intermission;freeze=.12;shake=12;clock=.25;
        sound.Bell(220);sound.Tone(330,330,2,.18,.2);
        if(phase==3||(phase==2&&!clean)){
            mode=ScreenMode.Won;after=transition=0;ClearKeys();
            p.Slash=p.Dash=p.Inv=p.Cooldown=p.VX=p.Gun=0;
            double delay=.3;
            foreach(double freq in new[]{440.0,554.37,659.25,880}){
                sound.Tone(freq,freq,2.75,.14,delay);delay+=.19;
            }
        }
    }
    void Fire(bool sword=false){
        laser=0;
        if(!sword&&p.Energy<LaserCost){Hint("Laser requires 2 energy bars");return;}
        Bot b=bots.Where(z=>z.HP>0&&z.Mode!=Stage.Away).OrderBy(z=>Dist(z.X-p.X,z.Y-p.Y)).FirstOrDefault();
        if(b==null){if(!sword)Hint("No target in sight");return;}
        redBeam=p.Powered;
        if(!sword)p.Energy-=LaserCost;
        p.Heal=p.Slash=0;p.Gun=sword?.16:.26;p.Delay=sword?.25:.28;
        p.Face=b.X>=p.X?1:-1;p.Aim=Math.Atan2(b.Y-p.Y+4,b.X-p.X);
        double reach=Math.Min(29,Dist(b.X-p.X,b.Y-p.Y)*.55);
        fromX=p.X+reach*Math.Cos(p.Aim);fromY=p.Y-4+reach*Math.Sin(p.Aim);
        toX=b.X;toY=b.Y;beam=.17;
        sound.Tone(1560,115,.28,.23);sound.Tone(2300,500,.24,.17);
        Hit(b,sword?1:3);Ripple(b.X,b.Y,redBeam?Scarlet:Mint,112,.25);
    }
    void Melee(Bot b){
        if(b.LastHit==swing||p.Slash<=0)return;
        double x=b.X-p.X,y=b.Y-p.Y,c=Math.Cos(p.Angle),s=Math.Sin(p.Angle);
        if(x*c+y*s< -29||Math.Abs(x*s-y*c)>81||Dist(x,y)>135)return;
        b.LastHit=swing;
        if(s>.9&&!p.Ground){p.VY=-656;p.Bounce=p.AirDash=true;p.Cooldown=0;}
        else if(Math.Abs(c)>.9)p.X=Clamp(p.X-c*9,LeftWall,RightWall);
        Hit(b,1);
    }
    void MoveSuit(){
        int dir=(Down(Keys.Right)||Down(Keys.D)?1:0)-(Down(Keys.Left)||Down(Keys.A)?1:0);
        p.Inv=Dec(p.Inv);p.Stun=Dec(p.Stun);p.Delay=Dec(p.Delay);p.Slash=Dec(p.Slash);
        p.Cooldown=Dec(p.Cooldown);p.Dash=Dec(p.Dash);p.Coyote=Dec(p.Coyote);p.Gun=Dec(p.Gun);
        jump-=Step;dash-=Step;slash-=Step;laser-=Step;
        if(p.Ground){p.AirDash=true;p.Coyote=.095;p.Bounce=false;}
        if(p.Stun<=0&&p.Dash<=0){
            if(dir!=0)p.Face=dir;
            if(dash>0&&p.Cooldown<=0&&p.AirDash){
                p.Dash=.153;p.Cooldown=.62;p.Slash=p.VY=p.Heal=dash=0;p.VX=p.Face*1270;p.AirDash=false;
                sound.Noise(.34,.14);sound.Tone(440,76,.2,.13);Ripple(p.X,p.Y,Mint,44,.2);
            }else{
                if(jump>0&&(p.Coyote>0||p.AirJump)){
                    bool airborne=p.Coyote<=0;
                    p.VY=-900;p.Ground=p.Bounce=false;p.Coyote=jump=0;
                    if(airborne){
                        p.AirJump=false;
                        Ripple(p.X,p.Y+19,Mint,48,.24);Burst(p.X,p.Y+19,14,Mint,165);
                        sound.Tone(480,1280,.18,.11);sound.Noise(.12,.04);
                    }else{
                        sound.Tone(275,833,.16,.09);Burst(p.X,Floor-2,8,Mint,118);
                    }
                }
                if(laser>0&&p.Gun<=0)Fire();
                if((slash>0||Down(Keys.LButton))&&p.Delay<=0){
                    slash=0;
                    if(p.Powered)Fire(true);
                    else{
                        p.Angle=Down(Keys.W)||Down(Keys.Up)?-PI/2:!p.Ground&&(Down(Keys.S)||Down(Keys.Down))?PI/2:p.Face>0?0:PI;
                        p.Combo*=-1;p.Delay=.295;p.Slash=.155;swing++;
                        sound.Noise(.215,.11);sound.Tone(810,171,.126,.076);
                    }
                }
                if(Down(Keys.F)&&p.HP<6&&p.Energy>=HealCost&&(!p.Ground||dir==0)&&p.Slash<=0&&p.Gun<=0){
                    p.Heal+=Step;
                    if(p.Heal>=HealDuration){
                        p.HP++;p.Energy-=HealCost;p.Heal=0;Ripple(p.X,p.Y,Mint);sound.Bell(659);Burst(p.X,p.Y,16,Mint,152);
                    }
                }else p.Heal=0;
                p.VX=dir*420;
            }
        }
        if(p.Dash>0){
            if((int)(p.Dash/Step)%3==0)sparks.Add(new Spark{X=p.X,Y=p.Y,Life=.2,Duration=.2,Type=3,Size=p.Face});
        }else{
            if(!Down(Keys.Space)&&!Down(Keys.Z)&&p.VY< -360&&p.VY> -900&&p.Stun<=0&&!p.Bounce)p.VY+=Step*3340;
            p.VY=Math.Min(1150,p.VY+Step*2420);
        }
        p.X=Clamp(p.X+p.VX*Step,LeftWall,RightWall);p.Y+=p.VY*Step;
        if(p.Y>=604){
            if(!p.Ground&&p.VY>310){sound.Noise(.13,.05);Burst(p.X,Floor,8,Mint,98);}
            p.Y=604;p.VY=0;p.Ground=p.AirJump=true;
        }else p.Ground=false;
    }
    void Cue(Bot b,Attack kind,int link=0){
        b.Kind=kind;b.Mode=Stage.Warn;b.Time=0;b.Linked=link!=0;
        b.Face=b.Linked?link:p.X<720?-1:1;
        b.X=b.Face>0?149:1291;b.Y=581;
        if(kind==Attack.Fall){b.X=Clamp(p.X,143,1297);b.Y=233;b.Face=1;}
        if(kind==Attack.Diagonal){
            b.Target=phase==3&&pattern==0?arrivalTarget:Clamp(p.X,135,1305);
            b.Face=b.Target<720?-1:1;
            b.X=b.Target-b.Face*408;b.Y=218;
        }
        if(kind==Attack.Pulse){b.X=Clamp(p.X-b.Face*303,168,1272);b.Y=513;}
        bool rush=kind==Attack.Rush,fall=kind==Attack.Fall;
        b.Windup=(rush?.71:fall?.64:.78)-(phase>=2?.085:0);
        b.Active=rush?.76:fall?.216:.15;b.Recovery=rush?.59:fall?.94:1.02;
        if(b.Linked){b.Windup=.83;b.Active=.87;b.Recovery=.72;}
        if(kind==Attack.Diagonal){b.Windup=.82;b.Active=.37;b.Recovery=.94;}
        if(kind==Attack.Uppercut){
            b.Target=p.X;b.X=b.Target-b.Face*480;b.Y=581;
            b.Windup=.86;b.Active=.84;b.Recovery=1.14;
            sound.Tone(110,209,.52,.18);
        }
        b.StartX=b.X;b.StartY=b.Y;
        Ripple(b.X,b.Y,b.Tint,81,.32);Burst(b.X,b.Y,12,b.Tint,147);
        sound.Tone(fall?495:rush?248:330,fall?880:493,b.Windup/Speed,.13);
    }
    static readonly Attack[] Solo={Attack.Rush,Attack.Fall,Attack.Uppercut,Attack.Pulse,Attack.Fall,Attack.Rush,Attack.Pulse,Attack.Uppercut};
    static readonly Attack[] Team={Attack.Pair,Attack.Diagonal,Attack.Uppercut,Attack.Rush,Attack.Uppercut,Attack.Pair,
        Attack.Pulse,Attack.Fall,Attack.Diagonal,Attack.Rush,Attack.Uppercut,Attack.Pulse};
    void Schedule(){
        Bot[] live=bots.Where(z=>z.HP>0).ToArray();
        int count=live.Length;
        var b=live[turn%count];
        if(b.Mode!=Stage.Away&&b.Mode!=Stage.Idle)return;
        var seq=phase==1?Solo:Team;
        Attack kind=seq[pattern%seq.Length];
        if(kind==Attack.Pair&&count>=2){
            if(live.Any(z=>z.Mode!=Stage.Away))return;
            Cue(b,Attack.Rush,1);Cue(live[(turn+1)%count],Attack.Rush,-1);clock=2.46;
            if(count==3){
                var third=live[(turn+2)%count];Cue(third,Attack.Diagonal);third.Windup=2.37;clock=2.86;
            }
            pattern++;return;
        }
        if(kind==Attack.Pair)kind=Attack.Rush;
        Cue(b,kind);pattern++;turn++;
        clock=count>=2?(kind==Attack.Uppercut?1.65:kind==Attack.Pulse?1.52:1.32):phase==1?2.32:2.06;
    }
    const double LiftAt=.60;
    // A low dash flows into a rising quarter ellipse. Stop tracking once the windup begins.
    static PointF UppercutPosition(Bot b,double t){
        double bend=b.Target-55*b.Face;
        if(t<LiftAt)return Pt(Lerp(b.StartX,bend,t/LiftAt),b.StartY);
        double u=Clamp((t-LiftAt)/(1-LiftAt),0,1);
        double angle=(u+u*u*(1-u))*PI/2;
        double end=Clamp(b.Target+114*b.Face,116,1324);
        return Pt(Lerp(bend,end,Math.Sin(angle)),b.StartY-246*(1-Math.Cos(angle)));
    }
    static double UppercutAngle(double t){return Lerp(12,-104,Ramp(t,LiftAt-.04,.96))*PI/180;}
    static double UppercutGrip(double t){return 26*Ramp(t,LiftAt,.85);}
    static double BladeAngle(Bot b){
        if(b.Kind==Attack.Uppercut){
            if(b.Mode==Stage.Warn)return Lerp(6,26,Ramp(b.Time/b.Windup,0,.8))*PI/180;
            return UppercutAngle(b.Time/b.Active);
        }
        return b.Kind==Attack.Fall?PI/2:b.Kind==Attack.Diagonal?42*PI/180:0;
    }
    double BotY(Bot b){return b.Y+(b.Mode==Stage.Idle?Math.Sin(visual*2.3)*6:0);}
    double BotScale(Bot b){return b.Mode==Stage.Warn&&pattern>1?Clamp(.44+b.Time*6,.44,1):1;}
    bool TouchesBot(Bot b){
        // Only the armored core counts. Ignore the wings, engines and afterimages.
        double scale=BotScale(b),x=(p.X-b.X)*b.Face,y=p.Y-7-BotY(b);
        if(Dist(x/(10+18*scale),y/(15+22*scale))<1)return true;
        if(b.Mode!=Stage.Strike||b.Kind==Attack.Pulse)return false;
        if(b.Kind==Attack.Uppercut)x-=UppercutGrip(b.Time/b.Active);
        // Test the active blade along its drawn angle, with a narrow margin for the suit.
        double angle=BladeAngle(b);
        double dx=Math.Cos(angle),dy=Math.Sin(angle),along=Clamp(x*dx+y*dy,23,80);
        return Dist(x-along*dx,y-along*dy)<18;
    }
    void UpdateBot(Bot b){
        if(b.HP<=0)return;
        b.Flash=Dec(b.Flash);b.Time+=Step*Speed;
        if(b.Mode==Stage.Away)return;
        bool pulse=b.Kind==Attack.Pulse,rush=b.Kind==Attack.Rush,diag=b.Kind==Attack.Diagonal,upper=b.Kind==Attack.Uppercut;
        if(b.Mode==Stage.Warn&&b.Time>=b.Windup){
            b.Mode=Stage.Strike;b.Time=0;
            if(pulse){
                sound.Bell(370);Ripple(b.X,b.Y,b.Tint,140);
                for(int i=-1;i<=1;i+=2)shots.Add(new Pulse{X=b.X,V=i*545,Owner=b});
            }else{sound.Noise(.51,.16);sound.Tone(286,58,.21,.2);}
        }
        if(b.Mode==Stage.Strike){
            double t=Math.Min(1,b.Time/b.Active),f=t*t*.55+t*.45;
            if(rush)b.X=Lerp(b.StartX,1440-b.StartX,t);
            if(upper){
                var at=UppercutPosition(b,t);b.X=at.X;b.Y=at.Y;
                if(t>=LiftAt&&b.Time-Step*Speed<b.Active*LiftAt){
                    Burst(b.X,Floor,18,b.Tint,230);sound.Tone(164,1120,.24,.21);sound.Noise(.18,.09);
                }
            }
            if(diag||b.Kind==Attack.Fall)b.Y=Lerp(b.StartY,586,f);
            if(diag)b.X=Lerp(b.StartX,b.Target,f);
            if(t>=1){
                b.Mode=Stage.Recover;b.Time=0;
                if(diag||b.Kind==Attack.Fall){shake=7;Burst(b.X,619,28,b.Tint,279);sound.Tone(94,28,.47,.39);}
            }
        }else if(b.Mode==Stage.Recover){
            if(upper){
                double fall=Clamp(b.Time/.59,0,1);
                b.Y=Lerp(b.StartY-246,b.StartY,fall*fall);
                if(fall==1&&b.Time-Step*Speed<.59){
                    Burst(b.X,Floor,15,b.Tint,160);sound.Tone(124,47,.18,.2);
                }
            }
            if(pulse){double t=Clamp(b.Time*3,0,1);b.Y=Lerp(b.StartY,576,t*t*(3-2*t));}
            if(b.Time>=b.Recovery){b.Mode=Stage.Away;Burst(b.X,b.Y,12,b.Tint,145);return;}
        }
        bool touching=TouchesBot(b);
        Melee(b);
        if(touching&&b.HP>0)Hurt(b.X,b);
    }
    void Tick(){
        if(mode==ScreenMode.Pause||controlsOpen)return;
        if(mode==ScreenMode.Fight&&p.Powered&&transition<=0&&--p.Overdrive==0){
            p.Shield=false;Ripple(p.X,p.Y,Mint,65);sound.Tone(523,130,.24,.14);
        }
        if(freeze>0){freeze-=Step;return;}
        visual+=Step;hurtFlash=Dec(hurtFlash);tipTime=Dec(tipTime);beam=Dec(beam);shake=Math.Max(0,shake-40*Step);
        for(int i=sparks.Count-1;i>=0;i--){
            var q=sparks[i];q.Life-=Step;
            if(q.Life<=0){sparks.RemoveAt(i);continue;}
            if(q.Type<2){q.VY+=390*Step;q.X+=q.VX*Step;q.Y+=q.VY*Step;}
        }
        if(mode==ScreenMode.Title)return;
        if(mode!=ScreenMode.Fight){
            if(mode==ScreenMode.Won&&!p.Ground){p.VY+=2420*Step;p.Y=Math.Min(604,p.Y+p.VY*Step);p.Ground=p.Y>=604;}
            after+=Step;return;
        }
        if(Opening){StepIntro();return;}
        beatTime-=Step;
        if(beatTime<=0){sound.Beat(beat++,phase);beatTime+=phase==1?.167:phase==2?.149:.13;}
        elapsed+=Step;MoveSuit();
        if(mode!=ScreenMode.Fight)return;
        if(transition>0){
            // Commit to the launch path before the ship releases the third sentinel.
            if(phase==2&&CutTime<2.54)arrivalTarget=Clamp(p.X,135,1305);
            TransitionSounds();
            transition-=Step;
            if(transition<=0)StartTeamPhase(phase+1);
            return;
        }
        GateContact();if(mode!=ScreenMode.Fight)return;
        clock-=Step*Speed;if(clock<=0)Schedule();
        foreach(Bot b in bots){UpdateBot(b);if(mode!=ScreenMode.Fight||transition>0)return;}
        for(int i=shots.Count-1;i>=0;i--){
            var q=shots[i];q.X+=q.V*Step*Speed;
            if(Dist((q.X-p.X)/22,(604-p.Y)/26)<1)Hurt(q.X,q.Owner);
            if(q.X<43||q.X>1397)shots.RemoveAt(i);
        }
    }
}
