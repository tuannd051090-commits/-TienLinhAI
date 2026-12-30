#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TienLinh;

// Băng Tinh Trận V2.3. Sprites are extracted from the approved artwork with
// the reviewed glass alpha. Motion uses the same 4.6 s timeline and coordinates.
internal sealed class BingJing23
{
    const double H=215, Foot=485, Center=350, Tau=2*Math.PI;
    internal static readonly double[] WaveTimes={1.84,2.43,3.04};
    static readonly Brush Ice=Brushes.LightCyan;
    static readonly Brush Blue=Brushes.DeepSkyBlue;
    static readonly Brush GlowBrush=MakeGlow();
    readonly Dictionary<string,Sprite> art=new();
    sealed record Sprite(BitmapSource Image,double Rx,double Ry);
    sealed record Pillar(string Kind,double X,double Y,double W,double Height,double Born,int Flip,double Angle,bool Front=false);
    static readonly Pillar[] Pillars={
        new("tall",-18,-78,181,315,.43,1,0),
        new("tall",-119,-65,142,247,.58,-1,-.055),
        new("tall",104,-56,149,255,.67,1,.05),
        new("low",-198,-34,138,160,.80,-1,0),
        new("low",198,-27,129,166,.87,1,0),
        new("low",-237,5,112,108,1.09,-1,-.08,true),
        new("low",237,4,110,106,1.16,1,.08,true)
    };
    sealed record Crystal(double X,double Y,double W,double Height,string Kind,double Born,double Delay,double Range,double Flight);
    static readonly Crystal[] Crystals={
        new(154,-206,168,55,"spear1",.77,0,526,.68),
        new(122,-147,147,34,"spear2",.88,.045,610,.74),
        new(163,-90,139,33,"spear3",1,.09,537,.66),
        new(103,-249,120,32,"spear4",1.11,.135,626,.77),
        new(106,-43,104,28,"spear5",1.19,.18,592,.72)
    };

    internal static BingJing23? Load(string spellsDirectory,Func<string,int,int,BitmapSource> readPng)
    {
        string directory=Path.Combine(spellsDirectory,"bingjing-v23");
        if(!Directory.Exists(directory))return null;
        if(File.GetAttributes(directory).HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("Băng Tinh V2.3: asset directory must be local.");
        var result=new BingJing23();
        Add("ground",697,382,362,175);
        Add("tall",540,460,265,370);
        Add("low",540,460,265,370);
        Add("mist1",350,150,169,76);
        Add("mist2",350,130,169,66);
        Add("mist3",352,140,169,70);
        Add("spear1",330,108,161,56);
        Add("spear2",285,66,145,32);
        Add("spear3",260,63,131,31);
        Add("spear4",207,55,100,27);
        Add("spear5",166,44,84,21);
        Add("impact",164,342,123,192);
        Add("chip",24,22,12,11);
        Add("chip2",33,32,16,16);
        Add("snow",33,35,16,17);
        return result;

        void Add(string name,int w,int h,int rx,int ry)
        {
            var bitmap=readPng(Path.Combine(directory,name+".png"),w,h);
            result.art.Add(name,new(bitmap,(double)rx/w,(double)ry/h));
        }
    }

    static Brush MakeGlow()
    {
        var brush=new RadialGradientBrush(Color.FromArgb(190,195,242,255),Color.FromArgb(0,100,211,255));
        brush.Freeze();
        return brush;
    }
    static double Clamp(double value)=>Math.Clamp(value,0,1);
    static double S(double value){value=Clamp(value);return value*value*(3-2*value);}
    static double Fract(double value)=>value-Math.Floor(value);
    static double Rand(int i)=>Fract(Math.Sin((i+1)*127.1+91.13)*43758.5453);
    static double Pulse(double t,double decay)
    {
        double p=0;
        for(int w=0;w<WaveTimes.Length;w++)
            if(t>=WaveTimes[w])p=Math.Max(p,(w==0?1:w==1?.78:.65)*Math.Exp(-(t-WaveTimes[w])*decay));
        return p;
    }

    void Tex(DrawingContext dc,string name,double x,double y,double w,double h,double angle=0,double alpha=1,int flip=1)
    {
        if(alpha<=.001||w<=0||h<=0)return;
        var a=art[name];
        dc.PushOpacity(Clamp(alpha));
        dc.PushTransform(new TranslateTransform(x,y));
        if(angle!=0)dc.PushTransform(new RotateTransform(angle*180/Math.PI));
        if(flip<0)dc.PushTransform(new ScaleTransform(-1,1));
        dc.DrawImage(a.Image,new Rect(-a.Rx*w,-a.Ry*h,w,h));
        if(flip<0)dc.Pop();
        if(angle!=0)dc.Pop();
        dc.Pop();
        dc.Pop();
    }
    static void Glow(DrawingContext dc,double x,double y,double r,double a)
    {
        if(a<=.001||r<=0)return;
        dc.PushOpacity(Clamp(a));
        dc.DrawEllipse(GlowBrush,null,new Point(x,y),r,r);
        dc.Pop();
    }
    static void Star(DrawingContext dc,double x,double y,double r,double a)
    {
        if(a<=.001)return;
        Glow(dc,x,y,r*3,a*.65);
        dc.PushOpacity(Clamp(a));
        dc.DrawEllipse(Brushes.White,null,new Point(x,y),r*.26,r);
        dc.DrawEllipse(Brushes.White,null,new Point(x,y),r,r*.18);
        dc.Pop();
    }
    static void Line(DrawingContext dc,double x,double y,double ox,double oy,double width,Color color,double alpha)
    {
        if(alpha<=.001||Math.Abs(x-ox)+Math.Abs(y-oy)<.05)return;
        var brush=new LinearGradientBrush(Color.FromArgb(0,color.R,color.G,color.B),color,new Point(ox,oy),new Point(x,y)){MappingMode=BrushMappingMode.Absolute};
        brush.Freeze();
        var pen=new Pen(brush,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        pen.Freeze();
        dc.PushOpacity(Clamp(alpha));
        dc.DrawLine(pen,new Point(ox,oy),new Point(x,y));
        dc.Pop();
    }
    static readonly Color TailBlue=Color.FromRgb(39,137,220),TailLight=Color.FromRgb(214,249,255);
    static void Ring(DrawingContext dc,double x,double y,double rx,double ry,Brush brush,double width,double alpha)
    {
        if(alpha<=.001)return;
        dc.PushOpacity(Clamp(alpha));
        dc.DrawEllipse(null,new Pen(brush,width),new Point(x,y),rx,ry);
        dc.Pop();
    }
    void Ground(DrawingContext dc,double time)
    {
        double open=S(time/.94),fast=S((time-.85)/.99),end=1-S((time-3.76)/.84);
        if(open<=0)return;
        Tex(dc,"ground",Center,Foot+5,660*(.31+.69*open),244*(.3+.7*open),0,end*(.65+.35*fast));
        Glow(dc,Center,Foot,150,Pulse(time,6.8)*.45);
        foreach(double wave in WaveTimes){
            double age=time-wave;
            if(age<0||age>.88)continue;
            double p=age/.88,rx=95+305*S(p),ry=rx*.32,alpha=(1-p)*end*.77;
            Ring(dc,Center,Foot+3,rx,ry,Blue,3,alpha);
            Ring(dc,Center,Foot+3,rx+2,ry+1,Ice,1.25,alpha);
        }
    }

    void DrawPillars(DrawingContext dc,double time,bool front,bool reduced)
    {
        double pulse=Pulse(time,5);
        for(int i=0;i<Pillars.Length;i++){
            var p=Pillars[i];
            if(p.Front!=front)continue;
            double age=time-p.Born,open=S(age/.64),melting=S((time-(3.65+i*.025))/.75);
            if(open<=0||melting>=1)continue;
            double bounce=age>.64?Math.Sin((age-.64)*13)*Math.Exp(-(age-.64)*5):0;
            double alpha=S(age/.23)*(1-melting);
            double height=p.Height*(.07+.93*open)*(1+.018*bounce)*(1-.48*melting);
            Tex(dc,p.Kind,Center+p.X,Foot+p.Y,p.W*(p.Front?1.23:1.35)*(.48+.52*open),height,p.Angle,alpha,p.Flip);
            Star(dc,Center+p.X+Math.Sin(i*3)*p.W*.19,Foot+p.Y-height*.90,5+4*pulse,
                alpha*(.27+.65*pulse)*(.6+.4*Math.Pow(Math.Sin(i*2+time*5),2)));
            for(int j=0;j<(reduced?4:8);j++){
                double born=age-j*.028;
                if(born<0||born>.46)continue;
                double q=born/.46,vx=(Rand(i*29+j*9)-.5)*120,vy=-(37+92*Rand(i*29+j*9+1));
                Tex(dc,j%2==1?"chip":"chip2",Center+p.X+vx*born,Foot+p.Y+vy*born+145*born*born,
                    4+7*Rand(i*12+j),4+5*Rand(j+i),j+born*7,alpha*(1-q)*.9);
            }
        }
    }

    // Gently deform the actual painted mist along its height. The same texture
    // is reused by every wisp so the character and ambient snow stay separate.
    void Mist(DrawingContext dc,string name,double x,double y,double w,double h,double phase,double alpha,int flip,double angle,bool reduced)
    {
        if(alpha<=.001)return;
        var a=art[name];
        dc.PushOpacity(Clamp(alpha));
        dc.PushTransform(new TranslateTransform(x,y));
        dc.PushTransform(new RotateTransform(angle*180/Math.PI));
        dc.PushTransform(new ScaleTransform(flip,1));
        double Move(double q)=>w*(.07*Math.Sin(q*6-phase*2)+.045*Math.Sin(q*13-phase*3))*(1-q);
        int rows=reduced?8:16;
        for(int j=0;j<rows;j++){
            double q=(double)j/rows,q1=(double)(j+1)/rows,dy=h/rows;
            double dx=Move(q),next=Move(q1);
            dc.PushClip(new RectangleGeometry(new Rect(-w*2,(q-a.Ry)*h,w*4,dy+.2)));
            dc.PushTransform(new MatrixTransform(1,0,(next-dx)/dy,1,dx-((q-a.Ry)*h)*(next-dx)/dy,0));
            dc.DrawImage(a.Image,new Rect(-a.Rx*w,-a.Ry*h,w,h));
            dc.Pop();
            dc.Pop();
        }
        dc.Pop();dc.Pop();dc.Pop();dc.Pop();
    }

    void Frost(DrawingContext dc,double time,bool front,bool reduced)
    {
        double env=S((time-.24)/.85)*(1-S((time-3.85)/.75));
        if(!front){
            Mist(dc,"mist1",Center-188,Foot-190,258,106,time,.74*env,1,-1.10,reduced);
            Mist(dc,"mist2",Center+183,Foot-175,252,102,time+2,.77*env,-1,1.08,reduced);
            Mist(dc,"mist3",Center-103,Foot-172,163,73,time*.86+4,.40*env,1,-1.27,reduced);
            Mist(dc,"mist1",Center+103,Foot-153,174,77,time*.91+3,.43*env,-1,1.25,reduced);
            Mist(dc,"mist2",Center-178,Foot-26,205,82,time*.74,.64*env,1,-.18,reduced);
            Mist(dc,"mist3",Center+179,Foot-24,205,86,time*.81+2,.65*env,-1,.19,reduced);
        }
        for(int j=0;j<145;j+=(reduced?3:1)){
            if((j%4==0)!=front)continue;
            double q=Fract(time*(.26+.31*Rand(j+14))+Rand(j)),side=j%2==1?1:-1;
            double x=Center+side*(70+Rand(j+2)*211)+Math.Sin(q*Tau+j)*26;
            double y=Foot-12-q*(170+Rand(j+8)*207);
            if(front&&Math.Abs(x-Center)<95&&y<Foot-64)continue;
            double alpha=env*Math.Sin(Math.PI*q)*(.38+.59*Rand(j+9)),r=2.1+5.8*Rand(j+6);
            if(j%5==0)Tex(dc,"snow",x,y,r*2.1,r*2.1,time*.36+j,alpha*.82);
            else if(j%3==0)Tex(dc,"chip",x,y,r*1.35,r*.9,time*.7+j,alpha);
            else Star(dc,x,y,r*.27,alpha);
        }
    }

    internal static double LaunchTime(int wave,int lane)=>WaveTimes[wave]+Crystals[lane].Delay;
    internal static double FlightTime(int wave,int lane)=>Crystals[lane].Flight*(1-.04*wave);
    static Point Hover(int wave,int lane,double time)
    {
        var p=Crystals[lane];
        int i=wave*5+lane;
        return new(Center+p.X+(wave==1?-14:wave==2?11:0)+5*Math.Sin(time*2.8+i*.8),
            Foot+p.Y+(wave==1?10:wave==2?-7:0)+4*Math.Sin(time*3+i*1.21));
    }
    internal static Point Position(int wave,int lane,double time)
    {
        double start=LaunchTime(wave,lane),q=Clamp((time-start)/FlightTime(wave,lane));
        Point initial=Hover(wave,lane,start);
        return new(initial.X+Crystals[lane].Range*(1-.018*wave)*(.22*q+.78*q*q*q),initial.Y);
    }

    void Shatter(DrawingContext dc,int i,double age,Point position,bool reduced)
    {
        if(age<0||age>.7)return;
        double x=position.X,y=position.Y,f=Clamp(age/.7),open=.40+.60*S(age/.13),fade=1-S((age-.08)/.62);
        Tex(dc,"impact",x,y,107*(.52+.57*S(f)),177*(.52+.60*S(f)),0,.82*fade*open);
        Star(dc,x,y,10+18*Math.Exp(-age*12),fade*Math.Exp(-age*4));
        for(int j=0;j<(reduced?10:27);j++){
            int k=i*97+j;
            double vx=(Rand(k)-.42)*286,vy=(Rand(k+1)-.5)*235;
            double dx=vx*(1-Math.Exp(-age*4))/4,dy=vy*age+54*age*age;
            double old=Math.Max(0,age-.038),px=x+vx*(1-Math.Exp(-old*4))/4,py=y+vy*old+54*old*old;
            double a=fade*(1-f)*(.55+.4*Rand(k+2));
            if(j%2==1)Tex(dc,j%3!=0?"chip":"chip2",x+dx,y+dy,4+8*Rand(k+3),3+5*Rand(k+4),j+age*6,a);
            else Line(dc,x+dx,y+dy,px,py,1.3,TailLight,a);
        }
    }
    void Projectiles(DrawingContext dc,double time,bool reduced)
    {
        for(int wave=0;wave<3;wave++){
            for(int lane=0;lane<5;lane++){
                int i=wave*5+lane;
                var p=Crystals[lane];
                double start=LaunchTime(wave,lane),age=time-start,flight=FlightTime(wave,lane);
                double born=wave==0?p.Born:WaveTimes[wave]-.44+lane*.045;
                if(time<born||age>flight+.7)continue;
                if(age<0){
                    var hover=Hover(wave,lane,time);
                    double growth=S((time-born)/Math.Max(.22,start-born-.12));
                    double pulse=.76+.24*Math.Pow(Math.Sin(time*7+i),2);
                    Tex(dc,p.Kind,hover.X,hover.Y,p.W*(.18+.82*growth),p.Height*(.24+.76*growth),0,growth);
                    Star(dc,hover.X+p.W*.39*growth,hover.Y,4+4*growth,growth*pulse*.85);
                    if(growth<.95)Glow(dc,hover.X,hover.Y,25*growth,growth*(1-growth)*.8);
                    continue;
                }
                double q=Clamp(age/flight),range=p.Range*(1-.018*wave);
                Point position=Position(wave,lane,time);
                double x=position.X,y=position.Y;
                double flightFade=age<=flight?1:1-S((age-flight)/.26);
                double interval=reduced?.032:.013;
                int first=Math.Max(0,(int)Math.Floor((age-.37)/interval)),last=(int)Math.Floor(Math.Min(age,flight)/interval);
                for(int tick=first;tick<=last;tick++){
                    double birth=tick*interval,life=age-birth;
                    if(life<0||life>.37)continue;
                    Point emitted=Position(wave,lane,start+birth);
                    double velocity=range*(.22+2.34*Math.Pow(Clamp(birth/flight),2))/flight;
                    for(int j=0;j<(reduced?1:2);j++){
                        int k=i*3131+tick*27+j*11;
                        double ttl=.16+.19*Rand(k),f=life/ttl;
                        if(f>=1)continue;
                        double spread=(Rand(k+1)-.5)*(5+24*f),drift=velocity*life*.075;
                        double xx=emitted.X+drift-p.W*.19,yy=emitted.Y+spread;
                        double length=(velocity*.046+6)*(j==1?1:.5)*(1-.34*f);
                        double alpha=S(life/.016)*(1-S(f))*flightFade;
                        Line(dc,xx,yy,xx-length,yy,1.8,TailBlue,alpha*.66);
                        Line(dc,xx,yy,xx-length,yy,.8,TailLight,alpha*.84);
                        if(j==0&&tick%3==0)Tex(dc,"chip",xx,yy,4+4*Rand(k+2),3+3*Rand(k+3),k+life*5,alpha*.87);
                    }
                }
                if(age<flight){
                    double speed=range*(.22+2.34*q*q)/flight,tail=24+speed*.086;
                    Line(dc,x-p.W*.38,y,x-p.W*.38-tail*1.32,y,5.8,TailBlue,.51);
                    for(int j=0;j<4;j++){
                        double offset=(j-1.5)*p.Height*.103,variation=.64+.29*Math.Pow(Math.Sin(time*9+i+j*2),2);
                        Line(dc,x-p.W*.36,y+offset,x-p.W*.36-tail*variation,y+offset*(1+.25*q),
                            1.4-j%2*.2,TailLight,.48);
                    }
                    Line(dc,x-p.W*.33,y,x-p.W*.33-tail*.85,y,1.6,TailLight,.83);
                    Tex(dc,p.Kind,x,y,p.W,p.Height);
                    Star(dc,x+p.W*.45,y,4+3*q,.81);
                }else Shatter(dc,i,age-flight,position,reduced);
            }
        }
    }
    internal void Paint(DrawingContext dc,bool back,double elapsedMs,double opacity,bool reduced)
    {
        double t=elapsedMs/1000;
        dc.PushOpacity(Clamp(opacity));
        dc.PushTransform(new ScaleTransform(1/H,1/H));
        dc.PushTransform(new TranslateTransform(-Center,-Foot));
        if(back){
            Ground(dc,t);
            Frost(dc,t,false,reduced);
            DrawPillars(dc,t,false,reduced);
        }else{
            double p=t/WaveTimes[0],charge=S((p-.27)/.49)*(1-S((p-.79)/.2)),pulse=Pulse(t,8.4);
            Glow(dc,Center+.034*H,Foot-.38*H,21,charge*.8);
            Star(dc,Center+.034*H,Foot-.38*H,5,charge*.8);
            Glow(dc,Center+.20*H,Foot-.441*H,29,pulse*.75);
            Star(dc,Center+.20*H,Foot-.441*H,11+12*pulse,pulse);
            DrawPillars(dc,t,true,reduced);
            Frost(dc,t,true,reduced);
            dc.PushOpacity(1-S((t-4.19)/.41));
            Projectiles(dc,t,reduced);
            dc.Pop();
        }
        dc.Pop();dc.Pop();dc.Pop();
    }
}
#endif
