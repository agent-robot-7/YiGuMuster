// Reproducible ink, silk, washes and brush masks. No sample images or game files.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using System.Linq;

public static partial class MusterArt
{
    const int Width=2048,Height=2048;
    static Random random;
    static int[] atlas;
    static XElement parts,sprites;
    const string Sheet="ui_ygm_folio28";
    static double Rand(){return random.NextDouble();}
    static double Clamp(double x){return Math.Max(0,Math.Min(x,1));}
    static double Ease(double x){x=Clamp(x);return x*x*(3-2*x);}
    static int V(double x){return Math.Max(0,Math.Min(255,(int)Math.Round(x)));}
    static Color C(int rgb,int a=255){return Color.FromArgb(a,rgb>>16,(rgb>>8)&255,rgb&255);}
    static Color Tone(int rgb,double amount,int a=255){
        return Color.FromArgb(a,V((rgb>>16)+amount),V(((rgb>>8)&255)+amount),V((rgb&255)+amount));
    }
    static double Noise(int x,int y) {
        unchecked {
            uint n=(uint)(x*1911520717 ^ y*1664525);
            n=(n^(n>>16))*0x7feb352d;n=(n^(n>>15))*0x846ca68b;
            return ((n^(n>>16))&65535)/32767.5-1;
        }
    }
    static double Wash(double x,double y){
        int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y);
        double a=Ease(x-ix),b=Ease(y-iy);
        return (1-b)*((1-a)*Noise(ix,iy)+a*Noise(ix+1,iy))+b*((1-a)*Noise(ix,iy+1)+a*Noise(ix+1,iy+1));
    }
    static void Ink(Graphics g,int rgb,int alpha,float wide,float x,float y,float a,float b){
        using(var p=new Pen(C(rgb,alpha),wide))g.DrawLine(p,x,y,a,b);
    }
    static void Block(Graphics g,int rgb,int alpha,float x,float y,float w,float h) {
        using(var brush=new SolidBrush(C(rgb,alpha)))g.FillRectangle(brush,x,y,w,h);
    }
    static void Polygon(Graphics g,int ink,int alpha,params PointF[] pts) {
        using(var brush=new SolidBrush(C(ink,alpha)))g.FillPolygon(brush,pts);
    }
    static void Tower(Graphics g,float x,float ground,float scale,int ink,int a) {
        var save=g.Save();
        g.TranslateTransform(x,ground);g.ScaleTransform(scale,scale);
        Polygon(g,ink,a,new PointF(-18,2),new PointF(-12,-14),new PointF(12,-14),new PointF(17,2));
        for(int floor=0;floor<2;floor++){
            float y=-14-11*floor,w=12-floor*3;
            Block(g,ink,a,-w,y-7,w*2,8);
            for(int j=-3;j<=3;j++)Ink(g,ink,a,1,j*w/2.8f,y,j*w/2.8f,y-10);
            Polygon(g,ink,a,new PointF(-w-8,y-10),new PointF(-w-6,y-7),new PointF(-w,y-6),new PointF(w,y-6),
                new PointF(w+6,y-7),new PointF(w+9,y-10),new PointF(w+4,y-9),new PointF(w-2,y-11),new PointF(w-5,y-14),
                new PointF(0,y-15),new PointF(-w+6,y-14),new PointF(-w+2,y-11),new PointF(-w-3,y-9));
            Ink(g,ink,a,1,-w-6,y-7,w+6,y-7);
            if(floor==1) {
                Ink(g,ink,a,1,-w+3,y-16,w-3,y-16);
                Ink(g,ink,a,1,0,y-16,0,y-20);
            }
        }
        g.Restore(save);
    }
    static void Pennant(Graphics g,float x,float ground,float height,int ink,int alpha) {
        Ink(g,ink,alpha,1,x,ground,x-1,ground-height-2);
        float y=ground-height;
        Polygon(g,ink,alpha,new PointF(x-1,y),new PointF(x+6,y-1),new PointF(x+12,y+1),
            new PointF(x+19,y-1),new PointF(x+12,y+4),new PointF(x+16,y+7),new PointF(x+9,y+8),new PointF(x-1,y+7));
    }
    static void Geese(Graphics g,float x,float y,int count,int ink,int alpha) {
        for(int i=0;i<count;i++){
            float d=(float)(Rand()*2.8+1.8);
            float xx=x+i*11+(float)Rand()*5,yy=y-Math.Abs(i-2)*2-(float)Rand()*9;
            Ink(g,ink,alpha,1,xx-d,yy-d*.47f,xx,yy+.65f);
            Ink(g,ink,alpha,1,xx,yy+.65f,xx+d*1.5f,yy-d*.8f);
        }
    }
    static void Pine(Graphics g,float x,float y,float h,int ink,int a) {
        float lean=(float)(Rand()-.5)*h*.18f;
        Ink(g,ink,a,Math.Max(.55f,h*.042f),x,y,x+lean,y-h);
        for(int j=0;j<13;j++) {
            float k=(float)Rand()*.68f+.24f;
            float b=x+lean*k+(float)(Rand()-.5)*h*.43f*(1.25f-k);
            float l=(float)(Rand()*.08+.05)*h*(1.2f-k);
            Ink(g,ink,a,h*.023f,x+k*lean,y-h*k+2,b,y-h*k);
            for(int m=0;m<3;m++){
                float t=(float)(Rand()-.5)*l;
                Ink(g,ink,a,.95f,b-l+t,y-h*k-m*h*.022f,b+l*.8f+t,y-h*k-m*h*.022f-1);
            }
        }
    }
    static void Ridges(Graphics g,int w,int h,int ink,float centre,float baseY,float amp,int strength,int layers) {
        for(int layer=0;layer<layers;layer++){
            int a=strength*(layer+2)/(layers+1);
            var p=new PointF[w+3];p[0]=new PointF(0,h+1);
            double s=72.31*layer+8.2;
            for(int x=0;x<=w;x++){
                double d=(x-centre)/w;
                double k=Clamp(1-d*d*3);
                double rises=Wash(x/(amp*1.8),s)*.57+Wash(x/(amp*.56),s)*.29+Wash(x/(amp*.2),s)*.13+
                    Wash(x/5.4,s)*.045+Rand()*.035;
                float y=(float)(baseY + layer*amp*.22 -k*amp*(.51+rises*.69));
                p[x+1]=new PointF(x,y);
            }
            p[w+2]=new PointF(w,h+1);
            using(var fill=new LinearGradientBrush(new RectangleF(0,0,w,h),C(ink,V(a*1.37)),C(ink,0),90f)) {
                fill.Blend=new Blend{Positions=new[]{0f,.55f,.83f,1f},Factors=new[]{0f,.1f,.42f,1f}};
                g.FillPolygon(fill,p);
            }
            for(int j=0;j<w/9;j++){
                int x=random.Next(w),y=(int)p[x+1].Y;
                float len=(float)(Rand()*amp*.45);
                Ink(g,ink,Math.Max(1,a/9),.6f,x,y+1,x-len*.33f,y+len);
                if(layer==layers-1 && Rand()>.80)Pine(g,x,y+2,(float)(Rand()*amp*.17+3),ink,a);
            }
        }
    }
    static void Piece(string name,int x,int y,int w,int h,Action<Graphics> paint,Func<int,int,int> ground=null) {
        name="ygm28_"+name;
        parts.Add(new XElement("SpritePart",new XElement("SheetID",1),new XElement("Name",name),
            new XElement("Width",w),new XElement("Height",h),new XElement("SheetX",x),new XElement("SheetY",y),new XElement("CategoryName",Sheet)));
        sprites.Add(new XElement("GenericSprite",new XElement("Name",name),new XElement("SpritePartName",name)));
        var bits=new int[w*h];
        if(ground!=null)for(int j=0;j<h;j++)for(int i=0;i<w;i++)bits[j*w+i]=ground(i,j);
        using(var bitmap=new Bitmap(w,h,PixelFormat.Format32bppArgb)) {
            var b=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(bits,0,b.Scan0,w*h);bitmap.UnlockBits(b);
            if(paint!=null)using(var g=Graphics.FromImage(bitmap)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                paint(g);
            }
            b=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(b.Scan0,bits,0,w*h);bitmap.UnlockBits(b);
        }
        // Bleed each edge by one texel to prevent seams with bilinear filtering.
        for(int j=-1;j<=h;j++) {
            int off=(y+j)*Width+x;
            Array.Copy(bits,Math.Max(0,Math.Min(h-1,j))*w,atlas,off,w);
            atlas[off-1]=atlas[off];atlas[off+w]=atlas[off+w-1];
        }
    }
    static void Brush(string name,int x,int y,int w,int h,int ink,bool trail) {
        Piece(name,x,y,w,h,(g)=>{
            for(int j=0;j<h;j++) {
                float a=(float)(w*(.017+Rand()*.044)),b=(float)(w*(.92+Rand()*.08));
                if(j<4||j>h-6||Rand()<.13)
                    Ink(g,ink,random.Next(25,140),.8f,a,j,b,j-3);
            }
        },(i,j)=>{
            double u=(double)i/w,v=(double)j/h;
            double n=Wash(i/33.0,j/3.4);
            double gx=u*(w-3),gy=j-1;
            double left=trail?1:(.014+Math.Abs(.52-v)*.039)*w;
            double right=w*(trail?.05:.019);
            double border=Math.Min(Math.Min(gx-left+v*5,w-2-gx-right-v*2),Math.Min(gy-2+u*1.2,h-6-gy-u*1.6));
            double alpha=Ease((border+1+Wash(i/14.0,j*.78)*2.4+2*n+Rand()*1.7)/3)*(.965+Rand()*.03+.04*n);
            if(trail)alpha*=1-Ease((u-.48+n*.09)/.55);
            return Tone(ink,4*n+Rand()*5-2,V(alpha*254)).ToArgb();
        });
    }
    public static void Generate(string module) {
        random=new Random(81072);atlas=new int[Width*Height];
        parts=new XElement("SpriteParts");sprites=new XElement("Sprites");
        Piece("silk",720,116,630,864,(g)=>{
            for(int n=0;n<900;n++) {
                int x=random.Next(630),y=random.Next(864);
                Ink(g,0xcfbc86,random.Next(1,7),.65f,x,y,x+random.Next(16,99),y);
            }
        },(x,y)=>{
            double dx=x/630.0-.45,dy=y/864.0-.42;
            return Tone(0x1b2a2a,(Rand()-.5)*4+Wash(x/63.0,y/113.0)*2+((y%3)==0?1.25:-.25)-
               18*(dx*dx+dy*dy)+Wash(x/5.5,y/41.0)+Wash(x/23.0,y/2.3)).ToArgb();
        });
        Piece("scroll",4,116,708,864,(g)=>{
            for(int n=0;n<7200;n++){
                int x=random.Next(708),y=random.Next(864);
                Ink(g,n%2==0?0x866a41:0xffffff,random.Next(3,17),.6f,x,y,x+random.Next(-3,14),y+(float)(Rand()*5-3));
            }
            // Fine ruled edge, left binding thread and mist behind the identifying mark.
            Block(g,0x7c5426,44,4,0,3,864);Block(g,0xfff8e4,90,8,0,2,864);
            Block(g,0x764628,54,12,0,1,864);Block(g,0x906835,42,696,0,1,864);
            for(int n=28;n<850;n+=40) {
                Ink(g,0x5e452b,79,.7f,7,n,7,n+25);
                Block(g,0x573c1f,70,6,n,2,2);
            }
            var st=g.Save();g.SetClip(new Rectangle(12,0,684,242));
            Ridges(g,708,202,0x4b594c,603,125,102,16,3);Geese(g,612,42,4,0x6f604b,70);g.Restore(st);
            st=g.Save();g.SetClip(new Rectangle(12,0,684,864));g.TranslateTransform(0,666);
            Ridges(g,708,198,0x6e5d47,143,169,89,12,3);g.Restore(st);
        },(x,y)=>{
            double edge=Math.Min(Math.Min(x,708-x),Math.Min(y,864-y));
            double age=Wash(x/55.0,y/121.0)*2.7+Wash(x/21.0,y/6.0)*1.45+Wash(x/4.2,y/36.0);
            double s=(Rand()-.5)*8+age+2-5.5*(x/708.0)-4.5*(y/864.0)-17*Math.Exp(-edge/10.0);
            return Tone(0xf4e9d0,s).ToArgb();
        });
        Piece("ridge",4,4,1800,104,(g)=>{
            // The gap between the colophon and the menu carries the strongest silhouette.
            Ridges(g,1800,104,0x122425,510,83,79,80,4);
            Ridges(g,1800,104,0x162326,1181,112,58,65,2);
            using(var sun=new SolidBrush(C(0xeeae6a,175)))g.FillEllipse(sun,560,20,32,32);
            Ridges(g,1800,104,0x0f2020,530,101,90,140,3);
            Tower(g,485,81,.96f,0x142627,225);Tower(g,448,96,.65f,0x182a2b,225);
            Pennant(g,507,82,30,0x7c3524,214);Pennant(g,513,85,24,0x7c3524,164);
            for(int i=0;i<78;i++){
                float x=(float)(393+Rand()*298);
                float y=82+(float)Math.Abs(x-484)*.24f+(float)Math.Cos(x*.1)*2;
                Pine(g,x,y,(float)Rand()*12+7,0x142626,175);
            }
            Polygon(g,0x162626,226,new PointF(358,105),new PointF(444,87),new PointF(480,76),
                new PointF(513,80),new PointF(553,91),new PointF(601,105));
            Geese(g,597,47,5,0x0f1c1e,199);
            for(int j=0;j<49;j++) {
                int x=random.Next(368,727),y=random.Next(46,93);
                Ink(g,0xede1ba,random.Next(3,24),.62f,x,y,x+random.Next(13,115),y-1);
            }
        },(x,y)=>{
            double dx=(x-536)/155.0;
            double a=Math.Exp(-dx*dx)*(.92-.4*Ease(y/100.0));
            a*=(1+.053*Wash(x/91.0,y/7.0))*Ease((x-395)/108.0);
            double k=Rand()*4-2+Wash(x/64.0,y/4.0)*1.5;
            return Color.FromArgb(255,V(26+155*a+k),V(41+134*a+k),V(40+108*a+k)).ToArgb();
        });
        Brush("choice",1360,116,676,78,0x30635d,true);
        Brush("tab",1360,202,224,62,0x345e57,false);
        Brush("action",1592,202,210,62,0x20534d,false);
        Brush("edict",1810,202,222,62,0x923c28,false);
        Brush("gold",1360,272,220,13,0xdcb871,false);
        Brush("lead",1592,272,212,13,0x96422c,true);
        Brush("line",1810,272,222,13,0x665232,true);
        Piece("portrait",1360,292,260,208,(g)=>{
            Ridges(g,260,208,0x173c3a,146,148,85,60,3);
            Pennant(g,39,164,85,0x96351c,161);
            Pennant(g,31,166,70,0xa43422,105);
            Pennant(g,48,171,59,0x842f21,96);
            Geese(g,164,62,4,0x12231d,146);
            for(int n=0;n<14;n++)Pine(g,random.Next(170,246),random.Next(162,200),(float)Rand()*36+14,0x163b39,131);
            Tower(g,203,150,.66f,0x2a3732,130);
            Ridges(g,260,208,0x162f31,69,190,75,179,3);
        },(x,y)=>{
            double r=Math.Sqrt(Math.Pow((x-130)/125.0,2)+Math.Pow((y-103)/99.0,2));
            double n=Wash(x/9.0,y/4.3)+Wash(x/32.0,y/30.0);
            return Tone(0x354e48,n*5+Rand()*5,V((1-Ease((r-.68+.05*n)/.32))*(76+55*r))).ToArgb();
        });
        Piece("medallion",1630,294,108,94,null,(x,y)=>{
            double u=x-52.5,v=y-46.5,r=Math.Sqrt(u*u+v*v);
            double noise=Wash(x/6.0,y/1.4)+Wash(x/12.0,y/9.7);
            double rim=1-Ease((r+noise*1.7-38)/5.8);
            double a=Clamp(.23+.2*Math.Sin(Math.Atan2(v,u)+.5));
            return Tone(0x9db4a6,noise*3,V((.14+a*.58+noise*.05)*rim*255)).ToArgb();
        });
        Piece("seal",1746,296,88,88,(g)=>{
            for(int id=0;id<4;id++){
                int d=8+id;
                Ink(g,0xffe1a5,164,1,d,9,d,78);Ink(g,0xffe1a5,164,1,87-d,10,87-d,78);
                Ink(g,0xffe1a5,164,1,10,d,77,d);Ink(g,0xffe1a5,164,1,10,87-d,77,87-d);
            }
            for(int i=0;i<360;i++){
                int x=random.Next(5,83),y=random.Next(6,81);
                Block(g,0x803025,122,x,y,1,1+(float)Rand()*3);
            }
        },(x,y)=>{
            int edge=Math.Min(Math.Min(x,87-x),Math.Min(y,87-y));
            double rough=Wash(x/5.2,y/3.1)*1.5+Rand()*2.5;
            double a=Ease((edge-2+rough)/2.5)*(.86+Rand()*.14);
            if(Rand()>.978)a*=.51;
            return Tone(0xa43c26,(Rand()-.5)*16+Wash(x/3.1,y/3.3)*11,V(a*255)).ToArgb();
        });
        Piece("lens",1846,296,44,44,(g)=>{
            using(var p=new Pen(C(0xe5c890),3.1f))g.DrawEllipse(p,5,5,23,23);
            Ink(g,0xe5c890,255,4.2f,24,24,37,37);
        });
        Piece("cross",1900,296,48,48,(g)=>{
            Polygon(g,0xeace99,249,new PointF(9,7),new PointF(13,9),new PointF(41,41),new PointF(36,39),new PointF(7,10));
            Polygon(g,0xeace99,249,new PointF(39,7),new PointF(41,11),new PointF(8,41),new PointF(10,36));
        });
        Piece("star",1960,296,56,56,(g)=>{
            var points=Enumerable.Range(0,10).Select(i=>new PointF(
                28+(float)Math.Sin(Math.PI*i/5)*(i%2==0?25:11),
                28-(float)Math.Cos(Math.PI*i/5)*(i%2==0?25:11))).ToArray();
            Polygon(g,0xffcf55,255,points);
            using(var p=new Pen(C(0x49321c),1.9f))g.DrawPolygon(p,points);
        });
        Piece("mountains",1360,510,676,300,(g)=>{
            using(var sun=new SolidBrush(C(0xb35936,142)))g.FillEllipse(sun,443,62,64,64);
            Ridges(g,676,300,0x2c4c48,373,223,155,126,3);
            Geese(g,360,103,6,0x302a20,185);
            Tower(g,174,212,1.48f,0x253a37,206);Tower(g,114,235,.81f,0x2d3833,165);
            Pennant(g,206,228,60,0x96351c,172);
            for(int i=0;i<62;i++) {
                float x=(float)Rand()*290;Pine(g,x,(float)Math.Abs(x-174)*.44f+215,(float)Rand()*34+12,0x223d37,156);
            }
            Ridges(g,676,300,0x112f2b,130,291,125,192,2);
        });
        Piece("knot",1646,400,118,32,(g)=>{
            for(int i=-1;i<=1;i++){
                int x=59+20*i;
                var poly=new[]{new PointF(x,4),new PointF(x+12,16),new PointF(x,28),new PointF(x-12,16)};
                using(var p=new Pen(C(0xba935b),2.2f))g.DrawPolygon(p,poly);
                if(i==0)Polygon(g,0xba935b,240,new PointF(x,10),new PointF(x+6,16),new PointF(x,22),new PointF(x-6,16));
            }
            Ink(g,0xba935b,167,2,1,16,26,16);Ink(g,0xba935b,167,2,92,16,117,16);
        });
        DrawAtlas43();
        string gui=Path.Combine(module,"GUI");
        string folder=Path.Combine(gui,"Folio");
        Directory.CreateDirectory(folder);
        using(var img=new Bitmap(Width,Height,PixelFormat.Format32bppArgb)){
            var b=img.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(atlas,0,b.Scan0,atlas.Length);img.UnlockBits(b);
            img.Save(Path.Combine(folder,Sheet+"_1.png"),ImageFormat.Png);
        }
        new XDocument(new XElement("SpriteData",new XElement("SpriteCategories",
            new XElement("SpriteCategory",new XElement("Name",Sheet),new XElement("SpriteSheetCount",1),
            new XElement("SpriteSheetSize",new XAttribute("ID",1),new XAttribute("Width",Width),new XAttribute("Height",Height)))),
            parts,sprites)).Save(Path.Combine(gui,"YiGuMusterFolioSpriteData.xml"));
    }
    public static void Main(string[] args){Generate(args.Single());}
}
