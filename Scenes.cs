using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    const double EntryLength=5.15, TwinLength=3.25, RevealLength=5.25;
    const double MoonX=897,MoonY=174;
    bool controlsOpen;
    double intro,arrivalTarget;
    bool Opening {get{return intro>0;}}
    double EntryTime {get{return EntryLength-intro;}}
    double Intermission {get{return phase==1?TwinLength:RevealLength;}}
    double CutTime {get{return Intermission-transition;}}
    static double Ramp(double t,double start,double end){
        double u=Clamp((t-start)/(end-start),0,1);return u*u*(3-2*u);
    }
    static bool CueAt(double t,double mark){return t>=mark&&t-Step<mark;}
    double SceneZoom {
        get{
            if(Opening)return 1+.27*(1-Ramp(EntryTime,3.85,5.1));
            if(transition<=0)return 1;
            double t=CutTime;
            if(phase==1)return 1+.36*Ramp(t,0,.8)*(1-Ramp(t,1.32,2.78));
            return 1+1.12*Ramp(t,.05,1.5)*(1-Ramp(t,2.75,4.5));
        }
    }
    void FrameScene(double zoom){
        double x=MoonX,y=MoonY;
        if(Opening){
            x=Lerp(0,1090,Ramp(EntryTime,1.97,3.45));y=546;
        }else if(phase==1){x=322;y=548;}
        else{
            // Bring the distant ship toward the center of the view.
            x=1045;y=4;
        }
        g.TranslateTransform((float)(x*(1-zoom)),(float)(y*(1-zoom)));
        g.ScaleTransform((float)zoom,(float)zoom);
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.DrawImage(city,new Rectangle(0,0,1440,810));
        g.InterpolationMode=InterpolationMode.Bilinear;
    }
    void StartDuel(){
        if(practice){StartPractice();return;}
        bool walkIn=mode==ScreenMode.Title;
        ResetGame(true);
        if(!walkIn){bots[0].X=1291;bots[0].Y=581;return;}
        intro=EntryLength;p.X=-38;p.VX=155;sparks.Clear();
        sound.Tone(72,46,3.4,.18);
    }
    void EndIntro(){
        intro=0;p.X=368;p.VX=0;ClearKeys();
        bots[0].X=1291;bots[0].Y=581;
        clock=.48;beatTime=.2;shake=0;sparks.Clear();
        sound.Bell(293.66);
    }
    void StepIntro(){
        double t=EntryTime;
        double progress=Clamp(t/2.65,0,1);
        p.X=Lerp(-38,368,progress);p.VX=progress<1?153:0;
        if(t<2.65&&Math.Floor(t*3.5)!=Math.Floor((t-Step)*3.5)){
            sound.Tone(113,47,.12,.17);sound.Noise(.1,.04);
            Burst(p.X,Floor,4,Mint,57);
        }
        if(CueAt(t,1.31)){sound.Tone(94,381,1.1,.16);sound.Noise(.83,.055);}
        if(CueAt(t,2.15)){
            shake=6;sound.Tone(128,29,.7,.45);sound.Noise(.5,.19);
            Burst(78,Floor,26,Mint,295);Burst(1362,Floor,26,Mint,295);
        }
        if(CueAt(t,2.79))PowerUp(1073,581,0);
        if(CueAt(t,3.57))Liftoff(1073,612,0);
        if(CueAt(t,4.39))sound.Tone(645,125,.5,.18);
        intro-=Step;
        if(intro<=0)EndIntro();
    }
    void PowerUp(double x,double y,int id){
        sound.Tone(166,711,.8,.16);sound.Tone(753,1000,.16,.11,.26);
        Ripple(x,y,Colors[id],73,.56);
    }
    void Liftoff(double x,double y,int id){
        Burst(x,y,20,Colors[id],197);sound.Noise(.55,.12);sound.Tone(74,238,.7,.19);
    }
    void TransitionSounds(){
        double t=CutTime;
        if(phase==1){
            if(CueAt(t,.51))PowerUp(330,410,2);
            if(CueAt(t,1.25))Liftoff(330,435,2);
            if(CueAt(t,1.85))sound.Tone(111,640,.63,.16);
            return;
        }
        if(CueAt(t,.12)){sound.Tone(46,90,3,.4);sound.Tone(59,66,4,.18);}
        if(CueAt(t,.88)){sound.Tone(222,56,1.46,.27);sound.Noise(.74,.1);}
        if(CueAt(t,1.67)){sound.Tone(65,512,1.45,.24);sound.Tone(129,1024,1.4,.07);}
        if(CueAt(t,2.55)){
            shake=4;Ripple(MoonX,MoonY,Colors[3],96,.77);sound.Bell(330);sound.Noise(.63,.13);
        }
        if(CueAt(t,3.4)){sound.Tone(960,131,.77,.17);sound.Noise(.35,.1);}
        if(CueAt(t,4.38)){shake=5;sound.Bell(110);sound.Tone(150,32,.38,.26);}
    }
    void SceneTitles(){
        if(Opening){
            Label("SPACE    Skip",113,54,17,hover=="skip"?Ivory:Mint,true,true);
            return;
        }
        if(transition<=0)return;
        double t=CutTime;
        if(phase==1){
            Label("T W I N    S E N T I N E L S",720,718,29,Pink,false,true);
            Label("Clear this phase without taking a hit to unlock the third.",720,760,19,Mint,true,true);
        }else if(t>=3.22){
            double a=Ramp(t,3.22,3.7);
            Label("T H E    T R I A D",720,708,35,Fade(Pink,a),false,true);
            Label("Hitless clear    •    Phase III unlocked",720,753,19,Fade(Mint,a),true,true);
        }
    }
    // The live electric fringe reaches the player's collision boundary.
    void Gate(int x,int side,double close,double power){
        var tr=g.Save();g.TranslateTransform(x,624);g.ScaleTransform(side,1);
        double top=-270,tip=Lerp(top,-9,close);
        Color metal=RGB(0x213954),trim=RGB(0x5e899a),dark=RGB(0x050e1c);
        Stroke(-39,0,-39,-303,dark,19);Stroke(-33,0,-33,-303,metal,5);
        Stroke(-44,-326,-8,-278,dark,14);
        for(int i=0;i<8;i++)Box(-49,-29-i*35,18,7,metal);
        Box(-51,-292,74,24,dark);Box(-35,-289,54,3,trim);
        Box(-16,-275,32,7,metal);Box(-12,-272,24,4,Mint);
        Box(-33,-12,60,14,dark);Box(-23,-11,44,4,trim);
        if(close>0){
            double a=.58+.42*power;
            Box(-10,top,20,tip-top,Fade(Mint,.1*a));
            for(int i=-1;i<=1;i++){
                double offset=i*8;
                Stroke(offset,top,offset,tip,Fade(Mint,.18*a),4);
                Stroke(offset,top,offset,tip,Fade(Mint,.56*a),1);
            }
            for(int j=0;j<2;j++){
                double px=0,py=top;
                for(int k=1;k<=23;k++){
                    double ny=Lerp(top,tip,k/23.0);
                    double nx=k==23?0:Math.Sin(k*21.8+Math.Floor(visual*16)*17+j*2.1)*(j==0?4:10);
                    Stroke(px,py,nx,ny,Fade(RGB(0x278dfc),.21*a),9);
                    Stroke(px,py,nx,ny,Fade(j==0?Color.White:Mint,(j==0?.9:.55)*a),j==0?1.7:1);
                    px=nx;py=ny;
                }
            }
            Sprite(92,0,(tip+top)/2,.58,1,.75*a,3.3*close);
            if(close>=1){
                for(int i=0;i<3;i++){
                    double y=-230+i*82,reach=16+4*Math.Sin(visual*19+i);
                    Stroke(5,y-7,reach,y,Pink,1.8);Stroke(reach,y,5,y+7,Pink,1.8);
                }
                Stroke(15,top,15,tip,Fade(Pink,.22),2);
            }
            Box(-28,tip-8,49,11,dark);Box(-21,tip-6,36,3,Mint);
            Sprite(93,0,tip,.48,1,a);Sprite(92,0,0,1,1,.59*a,.12);
        }
        g.Restore(tr);
    }
    void Dormant(double x,double y,double scale,int face,int id,double age){
        // The first frames are unpowered. The eye lights before the armor unfolds.
        double rise=Ramp(age,.68,1.27),light=Ramp(age,0,.13);
        int frame=age<0?95:(id==2?98:96)+(age>=.35?1:0);
        if(light>0){
            Sprite(88+id,x,y-9*scale,.78*scale,1,light*.62);
            Sprite(93,x+12*face*scale,y-14*scale,.19*scale,1,light*(1-Ramp(age,.19,.43)));
        }
        if(age<.87)Sprite(frame,x,y-5*scale*rise,scale,face,(1-Ramp(age,.69,.87))*(scale<1?.91:1));
        if(age>.69){
            double yy=y-scale*(15+33*rise);
            Sprite(24+id*16+(int)(visual*4)%4,x,yy,scale,face,Ramp(age,.69,.87));
            Sprite(88+id,x,yy+scale*36,.61*scale,1,.69);
        }
    }
    void Fly(int id,double x,double y,double size,int face,double accel){
        if(size*160<.5)return;
        Color c=Colors[id];
        y+=3*Math.Sin(visual*5+id);
        Sprite(88+id,x,y,1.35*size,1,.8);
        for(int s=-1;s<=1;s+=2){
            double px=x+s*12*size,py=y+28*size,len=(20+accel*51)*size;
            Stroke(px,py,px,py+len,Fade(c,.39),9*size);
            Stroke(px,py,px,py+len*.76,c,3*size);
        }
        Sprite(24+id*16+(int)(visual*4)%4,x,y,size,face);
    }
    void DrawShip(){
        if(phase!=3&&(phase!=2||transition<=0))return;
        double t=phase==3?RevealLength:CutTime;
        double reveal=Ramp(t,.18,1.45),spread=Ramp(t,.83,2.14),open=Ramp(t,1.67,2.64);
        double dim=Ramp(t,3.58,4.9),energy=Ramp(t,1.85,2.58)*(1-Ramp(t,2.76,3.58));
        if(reveal<=0)return;
        var scene=g.Save();g.TranslateTransform((float)MoonX,(float)MoonY);
        Color hull=RGB(0x091328),panel=RGB(0x233953),rim=RGB(0x688baa);
        Color violet=Colors[3],light=RGB(0xe6ceff);
        double lit=reveal*(1-.65*dim);
        Sprite(91,0,0,1.96,1,lit*.82);
        // Two sets of articulated stabilizers deploy from the rim.
        for(int sign=-1;sign<=1;sign+=2){
            var flip=g.Save();g.ScaleTransform(sign,1);
            for(int k=0;k<2;k++){
                var wing=g.Save();
                g.TranslateTransform(42,k==0?-9:18);
                g.RotateTransform((float)((1-spread)*(k==0?-85:80)+(k==0?-12:7)));
                g.ScaleTransform((float)(.1+.9*spread),1);
                double span=k==0?128:103;
                var shell=new[]{Pt(0,-10),Pt(47,-12),Pt(span-13,-23),Pt(span,-23),Pt(span-12,-8),
                    Pt(65,11),Pt(46,12),Pt(29,20),Pt(0,17)};
                brush.Color=Fade(hull,reveal);g.FillPolygon(brush,shell);
                pen.Color=Fade(rim,lit);pen.Width=1;g.DrawPolygon(pen,shell);
                Stroke(26,-5,65,-5,Fade(panel,reveal),7);
                Stroke(46,-3,span-11,-18,Fade(rim,lit),2);
                Stroke(56,5,span-18,-11,Fade(violet,lit),1.7);
                for(int j=0;j<5;j++)Stroke(42+5*j,2-j,44+5*j,8-j,Fade(hull,reveal),2);
                if(k==1){
                    Box(48,8,24,6,Fade(hull,reveal));Box(50,12,20,2,Fade(violet,lit));
                    Sprite(91,60,16,.46,1,lit*spread,.58);
                }
                g.Restore(wing);
            }
            g.Restore(flip);
        }
        // The moon's disc is the ship's camouflage. Concentric plates slide apart.
        brush.Color=Fade(hull,reveal);g.FillEllipse(brush,-83,-83,166,166);
        Ring(0,0,82,Fade(rim,lit),1.7);
        Ring(0,0,76,Fade(panel,reveal),6);
        Ring(0,0,70,Fade(violet,.68*lit),1.5);
        for(int i=0;i<12;i++){
            var turn=g.Save();g.RotateTransform((float)(i*30+spread*25));
            Ring(0,0,62,Fade(panel,reveal),12,-13,26);
            Ring(0,0,67,Fade(rim,lit*.78),1,-13,26);
            Ring(0,0,62,Fade(i%3==0?light:violet,lit),1.8,-10,12);
            Stroke(57,0,67,0,Fade(hull,reveal),1.3);
            for(int j=0;j<4;j++)Stroke(73,-11+5*j,78,-11+5*j,Fade(rim,.72*lit),1.2);
            g.Restore(turn);
        }
        for(int i=0;i<8;i++){
            var iris=g.Save();g.RotateTransform((float)(i*45-open*34));
            var blade=new[]{Pt(8+open*29,-2),Pt(39,-31),Pt(51,-18),Pt(55,8),Pt(49,14),Pt(32+open*11,13)};
            brush.Color=Fade(i%2==1?RGB(0x385373):panel,reveal);g.FillPolygon(brush,blade);
            pen.Color=Fade(hull,reveal);pen.Width=1.6f;g.DrawPolygon(pen,blade);
            Stroke(42,-17,49,-7,Fade(rim,lit),1.3);
            Stroke(45,2,48,6,Fade(violet,lit),1.5);
            g.Restore(iris);
        }
        double radius=7+open*27;
        brush.Color=Fade(RGB(0x06091b),reveal);
        g.FillEllipse(brush,(float)-radius,(float)-radius,(float)radius*2,(float)radius*2);
        Ring(0,0,radius,Fade(violet,lit),3);
        Ring(0,0,radius*.84,Fade(light,lit*.9),.95);
        Sprite(91,0,0,1,1,.25*lit+.7*energy);
        if(energy>=1.0/255){
            Stroke(-93*energy,0,93*energy,0,Fade(light,.72*energy),1.3);
            Sprite(93,0,0,.67*energy,1,energy);
        }
        if(dim>0){
            brush.Color=Fade(RGB(0x203856),dim*.47);g.FillEllipse(brush,-84,-84,168,168);
        }
        g.Restore(scene);
    }
    void DrawArrival(double t){
        if(t<2.54)return;
        double launch=Ramp(t,2.54,3.39),travel=Ramp(t,3.31,4.65);
        double end=arrivalTarget+(arrivalTarget<720?408:-408);
        double x=Lerp(MoonX,end,travel),y=Lerp(MoonY+114*launch,218,travel)-Math.Sin(travel*PI)*40;
        double scale=.03+launch*.41+travel*.56;
        if(t<4.25){
            for(int i=1;i<=3;i++)Stroke(MoonX+i*6-12,MoonY,x+i*6-12,y,Fade(Colors[3],.5*(1-travel)),2.0);
            Sprite(91,x,y,scale*2.3,1,.8);
        }
        Fly(3,x,y,scale,x>arrivalTarget?-1:1,Math.Sin(travel*PI));
    }
    void DrawStage(){
        double t=EntryTime;
        bool title=mode==ScreenMode.Title;
        double shut=title?0:Opening?Ramp(t,1.31,2.15):1;
        double charge=Opening?Ramp(t,1.6,2.12)*(1-Ramp(t,2.24,2.71)):0;
        Gate(78,1,shut,charge);Gate(1362,-1,shut,charge);
        if(phase==1&&transition<=0)Dormant(330,410,.72,1,2,-1);
        if(title||Opening){
            if(title||t<4.1)Dormant(1073,588,1,-1,0,title?-1:t-2.79);
            else{
                double u=Ramp(t,4.1,5.03);
                Fly(0,Lerp(1073,1291,u),Lerp(540,581,u)-Math.Sin(PI*u)*50,1,-1,Math.Sin(u*PI));
            }
            return;
        }
        if(transition>0){
            t=CutTime;
            if(phase==1){
                if(t<1.8)Dormant(330,410,.72,1,2,t-.51);
                else{
                    double u=Ramp(t,1.8,3.1);
                    Fly(2,Lerp(330,1291,u),Lerp(375,581,u)-Math.Sin(u*PI)*112,Lerp(.72,1,u),-1,Math.Sin(u*PI));
                }
            }else DrawArrival(t);
            // Repair and recall the previous defenders for the next formation.
            for(int i=0;i<phase;i++){
                double u=Ramp(t,Intermission-1.45,Intermission-.15);
                if(u<=0)continue;
                double x=Lerp(bots[i].X,i==0?149:1291,u),y=Lerp(588,581,u)-Math.Sin(u*PI)*112;
                Fly(i+1,x,y,Ramp(u,0,.21),i==0?1:-1,Math.Sin(u*PI));
            }
            return;
        }
        if(phase>1&&pattern==0&&clock>0){
            Fly(1,149,581,1,1,0);Fly(2,1291,581,1,-1,0);
            if(phase==3)DrawArrival(RevealLength);
        }else foreach(var b in bots)DrawBot(b);
    }
}
