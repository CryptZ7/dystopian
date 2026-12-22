using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

partial class Game {
    Bitmap titleLights;
    void Glow(double x,double y,double x2,double y2,Color c,double w){
        Stroke(x,y,x2,y2,Fade(c,.08),w+10);
        Stroke(x,y,x2,y2,Fade(c,.23),w+4);
        Stroke(x,y,x2,y2,c,w);
    }
    void Panel(double x,double y,double w,double h,double cut,Color c,bool hot){
        PointF[] poly={Pt(x,y+cut),Pt(x+cut,y),Pt(x+w,y),Pt(x+w,y+h-cut),Pt(x+w-cut,y+h),Pt(x,y+h)};
        brush.Color=hot?RGB(0x361734):RGB(0x071225);g.FillPolygon(brush,poly);
        pen.Color=Fade(c,hot?.23:.08);pen.Width=hot?9:5;g.DrawPolygon(pen,poly);
        pen.Color=c;pen.Width=hot?2:1.35f;g.DrawPolygon(pen,poly);
    }
    void OverlayTitle(string name,int y,Color c){
        Box(0,0,1440,810,Fade(Night,.85));
        var tr=g.Save();
        g.TranslateTransform(720,y-101);g.ScaleTransform(.72f,.72f);g.TranslateTransform(-720,-132);
        using(var wings=new GraphicsPath())
        using(var core=new GraphicsPath()){
            Crest(wings,core,false);
            Light(g,wings,4,RGB(0x00dfff),RGB(0x00eaff));
            Light(g,core,4,RGB(0xff2fab),RGB(0xff2fab));
        }
        g.Restore(tr);
        Label(name,720,y,62,c,false,true);Rule(y+61);
    }
    void SystemButton(string id,int x){
        bool hot=hover==id;
        Color c=hot||id=="sound"&&sound.Muted?Pink:Mint;
        Panel(x-21,33,42,42,7,c,hot);
        if(id=="full"){
            for(int s=-1;s<=1;s+=2)for(int d=-1;d<=1;d+=2){
                Stroke(x+9*s,54+9*d,x+3*s,54+9*d,c,2);
                Stroke(x+9*s,54+9*d,x+9*s,54+3*d,c,2);
            }
        }else if(id=="pause"){
            if(mode==ScreenMode.Pause){
                brush.Color=c;g.FillPolygon(brush,new[]{Pt(x-5,45),Pt(x+9,54),Pt(x-5,63)});
            }else{Box(x-6,46,4,16,c);Box(x+2,46,4,16,c);}
        }else{
            brush.Color=c;
            g.FillPolygon(brush,new[]{Pt(x-11,50),Pt(x-7,50),Pt(x-1,45),Pt(x-1,63),Pt(x-7,58),Pt(x-11,58)});
            if(sound.Muted){Stroke(x+3,50,x+11,58,c,2);Stroke(x+3,58,x+11,50,c,2);}
            else{Ring(x,54,6,c,2,-51,102);Ring(x,54,10,c,2,-51,102);}
        }
    }
    void SuitHud(){
        Color accent=p.Powered?Scarlet:Mint;
        for(int i=0;i<6;i++){
            int x=56+i*36;
            bool live=i<p.HP;
            PointF[] heart={Pt(x,48),Pt(x+5,43),Pt(x+11,43),Pt(x+15,47),Pt(x+15,54),
                Pt(x,68),Pt(x-15,54),Pt(x-15,47),Pt(x-11,43),Pt(x-5,43)};
            brush.Color=live?RGB(0xef288c):Night;g.FillPolygon(brush,heart);
            pen.Color=live?Fade(Pink,.22):Fade(Mint,.12);pen.Width=6;g.DrawPolygon(pen,heart);
            pen.Color=live?RGB(0xffa4d9):RGB(0x497089);pen.Width=1.5f;g.DrawPolygon(pen,heart);
            if(live)Stroke(x-10,50,x-7,47,Ivory,2);
            Box(x-16,78,32,11,RGB(0x47738e));Box(x-15,79,30,9,Night);
            if(p.Energy>i)Glow(x-14,83.5,x-14+28*Clamp(p.Energy-i,0,1),83.5,accent,7);
            Box(x,79,1,9,Fade(Night,.6));
        }
        bool ready=p.Charge==ChargeHits;
        Color status=p.Powered?Scarlet:ready?Mint:RGB(0x99a8da);
        Panel(40,102,32,28,6,status,false);Label("X",56,116,17,status);
        string text=p.Powered?(p.Overdrive*Step).ToString("0.0")+"s   /   "+(p.Shield?"SHIELD":"EXPOSED"):
            ready?"OVERDRIVE READY":"OVERDRIVE   "+p.Charge+" / "+ChargeHits;
        Label(text,165,111,16,p.Powered?Ivory:status,false,true);
        double fraction=p.Powered?(double)p.Overdrive/UltimateTicks:(double)p.Charge/ChargeHits;
        Box(81,124,170,4,Night);
        if(fraction>0)Glow(81,126,81+170*fraction,126,status,3);
        if(!p.Powered)for(int i=1;i<ChargeHits;i++)Box(81+170.0*i/ChargeHits,123,1,6,Night);
    }

    // Each run of tubing ends at a break in the letter or crest.
    static void Tube(GraphicsPath path,int x,int direction,params int[] coords){
        PointF[] points=new PointF[coords.Length/2];
        for(int i=0;i<points.Length;i++)points[i]=Pt(x+direction*coords[2*i],coords[2*i+1]);
        path.StartFigure();path.AddLines(points);
    }
    static void Lettering(GraphicsPath p){
        Tube(p,0,1, 0,60,0,0,55,0,74,19,74,55,55,74,0,74);
        Tube(p,102,1, 0,0,0,13,36,45,72,13,72,0);
        Tube(p,102,1, 36,45,36,74);
        Tube(p,202,1, 72,0,12,0,0,12,0,26,11,37,61,37,72,48,72,62,60,74,0,74);
        Tube(p,302,1, 0,0,74,0);
        Tube(p,302,1, 37,12,37,74);
        Tube(p,404,1, 0,31,0,15,15,0,59,0,74,15,74,59,59,74,15,74,0,59,0,43);
        Tube(p,510,1, 0,74,0,0,60,0,72,12,72,31,60,43,14,43);
        Tube(p,613,1, 0,0,0,74);
        Tube(p,645,1, 0,74,0,27,27,0,48,0,75,27,75,74);
        Tube(p,645,1, 14,45,75,45);
        Tube(p,752,1, 0,74,0,0,6,0,68,74,74,74,74,0);
        using(var skew=new Matrix(1,0,-.13f,1,312,227))p.Transform(skew);
    }
    static void Crest(GraphicsPath wings,GraphicsPath core,bool divider=true){
        foreach(int side in new[]{-1,1}){
            Tube(wings,720,side, 16,179,71,122,165,122,147,140,93,140,60,173,38,173);
            Tube(wings,720,side, 87,164,100,151,135,151,123,163,107,163);
            Tube(wings,720,side, 50,130,77,103,116,103);
            Tube(core,720,side, 6,193,24,176,24,170);
            Tube(core,720,side, 35,136,35,119,12,96);
            if(divider){
                Tube(core,720,side, 45,347,200,347,209,338,278,338);
                Tube(wings,720,side, 36,347,25,347);
            }
        }
        Tube(core,720,1, 0,87,0,71);
        Tube(core,720,1, 0,105,20,135,0,173,-20,135,0,105);
        Tube(wings,720,1, 0,124,0,147);
        if(divider)for(int i=-1;i<=1;i++)Tube(core,720+i*11,1, -3,352,3,342);
    }
    static void Light(Graphics surface,GraphicsPath shape,float width,Color start,Color end){
        using(var glow=new LinearGradientBrush(Pt(290,0),Pt(1150,0),start,end))
        using(var tube=new Pen(glow,width)){
            tube.LineJoin=LineJoin.Round;
            tube.StartCap=tube.EndCap=LineCap.Round;
            for(int i=14;i>0;i--){
                double spread=i/14.0,opacity=.016+.16*Math.Pow(1-spread,4);
                glow.LinearColors=new[]{Fade(start,opacity),Fade(end,opacity)};
                tube.Brush=glow;tube.Width=width+(float)(53*spread);
                surface.DrawPath(tube,shape);
            }
            glow.LinearColors=new[]{start,end};
            tube.Brush=glow;tube.Width=width;
            surface.DrawPath(tube,shape);
            tube.Color=RGB(0xf0ffff);tube.Width=width*.43f;
            surface.DrawPath(tube,shape);
        }
    }
    // Build the layered glow once at the current window resolution.
    static Bitmap MakeTitle(int w){
        var sign=new Bitmap(w,(int)Math.Ceiling(w*.4),PixelFormat.Format32bppPArgb);
        using(var surface=Graphics.FromImage(sign))
        using(var shade=new GraphicsPath())
        using(var letters=new GraphicsPath())
        using(var wings=new GraphicsPath())
        using(var core=new GraphicsPath()){
            surface.SmoothingMode=SmoothingMode.AntiAlias;
            surface.ScaleTransform(w/1000f,w/1000f);surface.TranslateTransform(-220,0);
            shade.AddEllipse(220,11,1000,389);
            using(var haze=new PathGradientBrush(shade)){
                haze.CenterColor=RGB(0x02091d);haze.SurroundColors=new[]{Fade(Night,0)};
                haze.SetBlendTriangularShape(1,.98f);surface.FillPath(haze,shade);
            }
            Lettering(letters);Crest(wings,core);
            Light(surface,letters,9,RGB(0x00efff),RGB(0xfd35ed));
            Light(surface,wings,4,RGB(0x00dfff),RGB(0x00eaff));
            Light(surface,core,3.6f,RGB(0xff2fab),RGB(0xff2fab));
        }
        return sign;
    }
    void DrawTitleLights(){
        int w=(int)Math.Max(1,Math.Round(backdrop.Width*1000.0/1440));
        if(titleLights==null||titleLights.Width!=w){
            if(titleLights!=null)titleLights.Dispose();
            titleLights=MakeTitle(w);
        }
        g.DrawImage(titleLights,new Rectangle(220,0,1000,400));
        double pulse=.5+.5*Math.Sin(visual*2.3);
        Sprite(92,720,135,.54+.14*pulse,1,.4+pulse*.32);
        Diamond(720,135,4,11,Color.White);
    }
}
