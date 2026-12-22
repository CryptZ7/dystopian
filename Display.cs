using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Collections.Generic;

partial class Game {
    static Color RGB(int n){return Color.FromArgb(255,(n>>16)&255,(n>>8)&255,n&255);}
    static Color Fade(Color c,double amount){return Color.FromArgb((int)Clamp(amount*255,0,255),c);}
    static readonly Color Ivory=RGB(0xf1fcff),Pink=RGB(0xff50c5),Mint=RGB(0x74f8fa),Night=RGB(0x060e20),Scarlet=RGB(0xff253f);
    readonly Bitmap city=LoadImage("city.jpg");
    readonly Bitmap[] cells=new Bitmap[117];
    Bitmap backdrop;
    void LoadFrames(){
        using(var sheet=LoadImage("actors.png"))
        for(int i=0;i<100;i++)
            cells[i]=sheet.Clone(new Rectangle(i%10*160,i/10*160,160,160),PixelFormat.Format32bppPArgb);
        // Swap only the lit edges of the suit and its sword. Preserve the dark armor.
        for(int i=0;i<17;i++){
            var red=cells[100+i]=(Bitmap)cells[i].Clone();
            for(int x=0;x<160;x++)for(int y=0;y<160;y++){
                Color c=red.GetPixel(x,y);
                if(c.A>0&&c.B>92&&c.G>c.R+8&&c.B>c.R+14)
                    red.SetPixel(x,y,Color.FromArgb(c.A,Math.Min(255,c.B+20),c.R/3,c.R/3+22));
            }
        }
    }
    void Background(int width,int height,float scale){
        int w=(int)Math.Round(1440*scale),h=(int)Math.Round(810*scale);
        if(w<1||h<1)return;
        if(backdrop==null||backdrop.Width!=w||backdrop.Height!=h){
            if(backdrop!=null)backdrop.Dispose();
            backdrop=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            using(var painter=Graphics.FromImage(backdrop)){
                painter.InterpolationMode=InterpolationMode.HighQualityBilinear;
                painter.DrawImage(city,new Rectangle(0,0,w,h));
            }
        }
        g.CompositingMode=CompositingMode.SourceCopy;
        g.DrawImageUnscaled(backdrop,(width-w)/2,(height-h)/2);
        g.CompositingMode=CompositingMode.SourceOver;
    }
    readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
    readonly Pen pen=new Pen(Color.White);
    readonly SolidBrush brush=new SolidBrush(Color.White);
    readonly ImageAttributes alpha=new ImageAttributes();
    readonly ColorMatrix opacity=new ColorMatrix();
    readonly double[,] rain=new double[380,3];
    Graphics g;
    static Bitmap LoadImage(string file){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
        using(var source=new Bitmap(s)){
            var image=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppPArgb);
            using(var painter=Graphics.FromImage(image))painter.DrawImageUnscaled(source,0,0);
            return image;
        }
    }
    static PointF Pt(double x,double y){return new PointF((float)x,(float)y);}
    void Sprite(int frame,double x,double y,double scale=1,double face=1,double a=1,double sy=1){
        // Eased effects can be positive but effectively zero at a frame boundary.
        // GDI+ cannot invert such tiny transforms. Skip invisible 160px cells.
        if(a<1.0/255||scale<=0||Math.Abs(scale*face)*160<.5||Math.Abs(scale*sy)*160<.5)return;
        var t=g.Save();
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.SmoothingMode=SmoothingMode.None;
        g.TranslateTransform((float)x,(float)y);g.ScaleTransform((float)(scale*face),(float)(scale*sy));
        if(a<1){opacity.Matrix33=(float)a;alpha.SetColorMatrix(opacity);}
        g.DrawImage(cells[frame],new Rectangle(-80,-80,160,160),0,0,160,160,GraphicsUnit.Pixel,a<1?alpha:null);
        g.Restore(t);
    }
    void Box(double x,double y,double w,double h,Color c){
        brush.Color=c;g.FillRectangle(brush,(float)x,(float)y,(float)w,(float)h);
    }
    void Stroke(double x,double y,double X,double Y,Color c,double w=1){
        pen.Color=c;pen.Width=(float)w;g.DrawLine(pen,Pt(x,y),Pt(X,Y));
    }
    void Ring(double x,double y,double r,Color c,double w=1,double a=-90,double arc=360){
        if(r<.1||arc<=0)return;
        pen.Color=c;pen.Width=(float)w;
        g.DrawArc(pen,(float)(x-r),(float)(y-r),(float)(r*2),(float)(r*2),(float)a,(float)arc);
    }
    void Diamond(double x,double y,double w,double h,Color c){
        brush.Color=c;g.FillPolygon(brush,new[]{Pt(x-w,y),Pt(x,y-h),Pt(x+w,y),Pt(x,y+h)});
    }
    Font GetFace(int size,bool sans){
        string key=size+(sans?"s":"r");Font f;
        if(!fonts.TryGetValue(key,out f)){
            f=new Font(sans?"Segoe UI":"Bahnschrift",size,sans?FontStyle.Regular:FontStyle.Bold,GraphicsUnit.Pixel);fonts.Add(key,f);
        }
        return f;
    }
    void Label(string s,double x,double y,int size,Color c,bool sans=false,bool shadow=false){
        var f=GetFace(size,sans);
        var dim=g.MeasureString(s,f);
        float l=(float)x-dim.Width/2,t=(float)y-dim.Height/2;
        if(shadow){brush.Color=Fade(Night,.8);g.DrawString(s,f,brush,l+2,t+3);}
        brush.Color=c;g.DrawString(s,f,brush,l,t);
    }
    void Weather(){
        for(int i=0;i<rain.GetLength(0);i++){
            double v=rain[i,2],y=(rain[i,1]+visual*v)%644-20,x=(rain[i,0]-y*.16+1440)%1440;
            Stroke(x,y,x-v*.003,y+v*.019,Fade(RGB(0xb4e7ff),.19));
            if(y>585&&y<619){
                double t=(y-585)/34;Stroke(x-t*7,622-3*Math.Sin(t*PI),x-t*7+2,623,Fade(Mint,1-t));
            }
        }
        for(int i=0;i<6;i++){
            double t=visual*.24+i*4.7;
            Sprite(92,i*254+49+Math.Sin(t)*96,549+Math.Cos(t)*42,2.9,1,.16,.15);
        }
        if(Math.Sin(visual*2.8)+Math.Sin(visual*7.1)>1.83){
            var t=g.Save();g.TranslateTransform(215,249);g.RotateTransform(5.33f);
            Box(-31,-77,60,142,Fade(Night,.74));g.Restore(t);
        }
    }
    void DrawUppercut(Bot b,int cell){
        double now=b.Time/b.Active;
        for(int k=4;k>0;k--){
            double t=now-.039*k;
            if(t<=0)continue;
            PointF prev=UppercutPosition(b,t);
            Sprite(cell,prev.X,prev.Y,1,b.Face,(5-k)*.066);
        }
        // Draw only the wake of the blade, never the upcoming attack path.
        double px=0,py=0;
        for(int i=0;i<=26;i++){
            double t=now-i*.01;
            if(t<=0)break;
            PointF at=UppercutPosition(b,t);
            double a=UppercutAngle(t),x=at.X+b.Face*(UppercutGrip(t)+86*Math.Cos(a)),y=at.Y+86*Math.Sin(a);
            double strength=1-i/27.0;
            if(i>0){
                Stroke(px,py,x,y,Fade(b.Tint,.38*strength),28*strength);
                Stroke(px,py,x,y,Fade(b.Tint,.88*strength),12*strength);
                Stroke(px,py,x,y,Fade(Ivory,strength),4*strength);
            }
            px=x;py=y;
        }
    }
    void DrawBot(Bot b){
        if(b.HP==0||b.Mode==Stage.Away)return;
        double y=BotY(b);
        bool warn=b.Mode==Stage.Warn,attack=b.Mode==Stage.Strike;
        if(warn)Ring(b.X,y,59,Ivory,2,-90,360*b.Time/b.Windup);
        int anim=(int)(visual*3+b.Id)%4;
        int cell=24+b.Id*16+(b.Flash>0?15:warn?4+anim:attack?8+anim:b.Mode==Stage.Recover?12+anim%3:anim);
        if(attack&&b.Kind==Attack.Uppercut)DrawUppercut(b,cell);
        else if(attack&&b.Kind!=Attack.Pulse){
            double dx=b.Kind==Attack.Rush?25:b.Kind==Attack.Diagonal?18:0;
            double dy=b.Kind==Attack.Fall?26:b.Kind==Attack.Diagonal?16:0;
            for(int k=4;k>0;k--)Sprite(cell,b.X-k*b.Face*dx,y-k*dy,1,b.Face,(5-k)*.06);
        }
        double scale=BotScale(b);
        double a=b.Mode==Stage.Recover?Clamp((b.Recovery-b.Time)/.15,0,1):1;
        Sprite(88+b.Id,b.X,y,1.35,1,a*.75);Sprite(cell,b.X,y,scale,b.Face,a);
        if((attack||warn)&&b.Kind!=Attack.Pulse){
            var tr=g.Save();g.TranslateTransform((float)b.X,(float)y);g.ScaleTransform(b.Face,1);
            if(attack&&b.Kind==Attack.Uppercut)g.TranslateTransform((float)UppercutGrip(b.Time/b.Active),0);
            g.RotateTransform((float)(BladeAngle(b)*180/PI));
            double len=attack?89:40+b.Time/b.Windup*32;
            Stroke(11,0,36,0,Night,9);Stroke(30,-10,30,10,Night,5);
            Stroke(33,0,len-10,0,b.Tint,9);Stroke(32,-1,len,-1,Ivory,3);
            g.Restore(tr);
        }
    }
    void Player(){
        if(p.HP==0)return;
        double a=p.Inv>0&&Math.Sin(visual*44)>0?.43:1;
        Color suit=p.Powered?Scarlet:Mint;
        Sprite(p.Powered?89:92,p.X,p.Y-8,p.Powered?1.18:.93,1,.75);
        int frame=p.Dash>0?14:p.Heal>0?15:p.Slash>0||(p.Powered&&p.Gun>0)?16:!p.Ground?13:p.VX==0?12:(int)(visual*(Opening?21:44))%12;
        Sprite(frame+(p.Powered?100:0),p.X,p.Y,1,p.Face,a);
        if(p.Shield){
            for(int i=0;i<6;i++)Ring(p.X,p.Y-7,40,Scarlet,2.6,visual*70+60*i,52);
            Ring(p.X,p.Y-7,43,Fade(Scarlet,.4),1);
        }
        if(p.Heal>0)Ring(p.X,p.Y-7,38,Mint,3,-90,p.Heal/HealDuration*360);
        if(p.Cooldown>0){Box(p.X-17,p.Y+27,34,3,Night);Box(p.X-17,p.Y+27,34*(1-p.Cooldown/.62),3,suit);}
        if(p.Slash>0){
            var tr=g.Save();g.TranslateTransform((float)p.X,(float)p.Y);g.RotateTransform((float)(p.Angle*180/PI));g.ScaleTransform(1,p.Combo);
            double t=1-p.Slash/.155,end=-.52+Math.Min(1,t*2.35)*1.96,start=-1.46+t*t*2.6;
            double ang=.65-p.Slash*7;
            Stroke(0,0,Math.Cos(ang)*83,Math.Sin(ang)*83,Mint,5);
            var poly=new PointF[72];
            for(int j=0;j<36;j++){
                double u=j/35.0,h=Lerp(start,end,u),r=107-43*(1-u)*(1-u);
                poly[j]=Pt(Math.Cos(h)*r,Math.Sin(h)*r);r-=26*Math.Sin(u*PI);
                poly[71-j]=Pt(Math.Cos(h)*r,Math.Sin(h)*r);
            }
            brush.Color=Fade(Color.White,Math.Min(1,(1-t)*2.6));g.FillPolygon(brush,poly);
            Ring(0,0,113,Mint,2,start*180/PI,(end-start)*180/PI);g.Restore(tr);
        }
        if(p.Gun>0){
            var tr=g.Save();g.TranslateTransform((float)p.X,(float)p.Y-4);g.RotateTransform((float)(p.Aim*180/PI));
            if(p.Powered){
                Stroke(7,0,56,0,Night,11);Stroke(9,0,55,0,Scarlet,6);Stroke(11,0,57,0,Ivory,2);
                Stroke(18,-9,18,9,Scarlet,4);
            }else{Box(7,-5,28,10,Night);Box(15,-4,20,2,Mint);Box(31,-6,3,12,Ivory);}
            g.Restore(tr);
        }
        if(beam>0){
            double t=beam/.17;
            Color light=redBeam?Scarlet:Mint;
            Stroke(fromX,fromY,toX,toY,Fade(light,.32*t),22*t);
            Stroke(fromX,fromY,toX,toY,light,8*t);Stroke(fromX,fromY,toX,toY,Color.White,3*t);
            Sprite(redBeam?89:93,toX,toY,t);Sprite(redBeam?89:93,fromX,fromY,.5*t);
        }
    }
    void Effects(){
        foreach(var q in shots){
            Sprite(88+q.Owner.Id,q.X,604,.75);
            for(int j=0;j<3;j++)Ring(q.X,604,17+j*8,q.Owner.Tint,3,188,164);
            Diamond(q.X,604,10,17,Ivory);
        }
        foreach(var q in sparks){
            double t=q.Life/q.Duration;var c=Fade(q.C,t);
            switch(q.Type){
                case 3:Sprite(p.Powered?114:14,q.X,q.Y,1,q.Size,t*.42);break;
                case 2:Ring(q.X,q.Y,q.Size*(1-t*t),c,3*t+.3);break;
                case 1:Stroke(q.X,q.Y,q.X-q.VX*.042,q.Y-q.VY*.042,c,q.Size*t);break;
                default:Diamond(q.X,q.Y,q.Size*t,q.Size*1.6*t,c);break;
            }
        }
    }
}
