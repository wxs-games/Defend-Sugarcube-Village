using System;
using System.Drawing;
using System.Drawing.Drawing2D;

class YardFrames
{
    const string Ink="#171930", Skin="#ffd4a5", Boot="#414361";
    static int job;
    static string Suit="#ff892c", shade="#b34c27", helmet="#fff4dc";
    static Graphics g;
    static void Gear(float x,float y,float w,float h,string color)
    {
        using(var b=new SolidBrush(Paint(color)))g.FillRectangle(b,x,y,w,h);
        using(var pen=new Pen(Paint(Ink),3))g.DrawRectangle(pen,x,y,w,h);
    }
    static void WorkArm(float bob,float action)
    {
        var shoulder=new PointF(51,73+bob);
        if(job==1){
            float x=53+5*action,y=89+bob-30*action;
            Limb(shoulder,new PointF(41,81+bob),13,Suit);
            Limb(new PointF(41,81+bob),new PointF(x,y),12,Suit);
            Stroke(new PointF(x-5,y-9),new PointF(x-9,y-23),4,Ink);
            Gear(x-10,y-12,16,24,"#384559");
            Oval(x,y+4,14,13,Skin,3);
        }else if(job==2){
            Gear(78,65+bob,31,24,"#263957");
            Gear(81,68+bob,25,16,"#5ee5da");
            Limb(shoulder,new PointF(62,88+bob),13,Suit);
            var finger=new PointF(80+16*action,82+bob-9*action);
            Limb(new PointF(62,88+bob),finger,11,Suit);
            Oval(finger.X,finger.Y,13,13,Skin,3);
        }else{
            var elbow=new PointF(35,79+bob-12*action);
            var palm=new PointF(27-10*action,93+bob-42*action);
            Limb(shoulder,elbow,13,Suit);
            Limb(elbow,palm,12,Suit);
            Oval(palm.X,palm.Y,16,17,"#fff1c4",3);
        }
    }
    static Color Paint(string color) { return ColorTranslator.FromHtml(color); }
    static void Oval(float x,float y,float w,float h,string fill,float outline=0)
    {
        using(var brush=new SolidBrush(Paint(fill))) g.FillEllipse(brush,x-w/2,y-h/2,w,h);
        if(outline>0) using(var pen=new Pen(Paint(Ink),outline)) g.DrawEllipse(pen,x-w/2,y-h/2,w,h);
    }
    static void Stroke(PointF a,PointF b,float w,string color)
    {
        using(var pen=new Pen(Paint(color),w)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawLine(pen,a,b);
        }
    }
    static void Limb(PointF a,PointF b,float w,string color)
    {
        Stroke(a,b,w+5,Ink);
        Stroke(a,b,w,color);
    }
    static void Leg(double phase,float hip,bool near,bool idle)
    {
        float t=(float)(phase%1);
        float swing=Math.Max(0,2*t-1);
        // During stance, match horizontal speed to 64px of travel per stride.
        float dx=t<.5f ? 16-64*t : -16+32*swing-10*(float)Math.Sin(2*Math.PI*swing);
        float lift=12*(float)Math.Sin(Math.PI*swing);
        if(idle){ dx=near?-9:9; lift=0; }
        float depth=near?0:-3;
        var joint=new PointF(62,hip);
        var ankle=new PointF(62+dx,117-lift+depth);
        var knee=new PointF(62+dx*.5f+lift*.73f+2,(hip+ankle.Y)/2);
        string color=near?Suit:shade;
        Stroke(joint,knee,19,Ink);
        Stroke(knee,ankle,18,Ink);
        Stroke(joint,knee,14,color);
        Stroke(knee,ankle,13,color);
        Limb(new PointF(ankle.X,ankle.Y-5),ankle,12,Boot);
        Limb(ankle,new PointF(ankle.X+8,ankle.Y),10,Boot);
        Stroke(new PointF(ankle.X-4,ankle.Y+5),new PointF(ankle.X+12,ankle.Y+5),3,Ink);
    }
    static void Arm(float x,float y,float offset)
    {
        var hand=new PointF(x+offset,y+16-Math.Abs(offset)*.28f);
        Limb(new PointF(x,y),hand,13,Suit);
        Oval(hand.X,hand.Y,13,14,Skin,3);
    }
    static void Draw(int i)
    {
        bool idle=i>=24;
        double phase=idle?0:i/24.0;
        float bob=idle?0:(float)(2*Math.Cos(4*Math.PI*phase));
        float reach=idle?1:(float)(17*Math.Cos(2*Math.PI*phase));
        Arm(76,72+bob,reach);
        Leg(phase+.5,93+bob,false,idle);
        Leg(phase,93+bob,true,idle);
        Oval(64,78+bob,39,39,Suit,4);
        Stroke(new PointF(51,88+bob),new PointF(78,88+bob),6,Ink);
        Stroke(new PointF(73,70+bob),new PointF(73,83+bob),3,"#fff0bb");
        float work=idle?(float)Math.Pow(Math.Sin((i-24)*Math.PI/16),2):0;
        if(job==1) Gear(32,65+bob,16,25,"#375982");
        if(job==3) Stroke(new PointF(54,78+bob),new PointF(79,78+bob),6,"#ffdc55");
        if(job==0 || (!idle && job!=2)) Arm(51,72+bob,-reach);
        else WorkArm(bob,work);
        if(job==1 && idle && work>.6f) Oval(43,71-bob-30*work,5,5,"#63ffd9");
        g.TranslateTransform(0,bob);
        Oval(64,47,65,46,Ink);
        Oval(73,49,49,37,Skin,3);
        Oval(48,53,13,14,Skin,3);
        Oval(77,51,6,11,Ink);
        Oval(92,50,5,10,Ink);
        Oval(71,56,9,4,"#f3996c");
        Stroke(new PointF(83,58),new PointF(87,57),2,Ink);
        Oval(62,25,73,37,helmet,4);
        Stroke(new PointF(66,10),new PointF(76,32),7,Suit);
        Limb(new PointF(28,41),new PointF(105,33),9,helmet);
        Stroke(new PointF(31,40),new PointF(101,33),3,Suit);
        if(job==1){
            Limb(new PointF(39,49),new PointF(39,24),6,"#394363");
            Oval(42,51,22,24,"#37476b",4);
            Oval(42,51,11,12,"#78dffd");
            Stroke(new PointF(47,58),new PointF(70,64),4,Ink);
        }
        if(job==2){
            Gear(63,43,37,14,"#253757");
            Stroke(new PointF(70,48),new PointF(91,47),4,"#73e5e5");
        }
        if(job==3)Oval(39,27,16,16,"#ffe299",3);
    }
    static void Main(string[] args)
    {
        if(args.Length>1){
            using(var people=new Bitmap(1024,2048))
            using(g=Graphics.FromImage(people)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                for(job=1;job<=3;job++){
                    Suit=job==1?"#4582be":job==2?"#309887":"#d64d39";
                    shade=job==1?"#304772":job==2?"#205766":"#872f34";
                    helmet=job==1?"#accbea":job==2?"#e2f0e8":"#ffc33e";
                    for(int i=0;i<40;i++){
                        int frame=(job-1)*40+i;
                        g.ResetTransform();
                        g.TranslateTransform(128*(frame%8),128*(frame/8));
                        Draw(i);
                    }
                }
                people.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);
            }
            return;
        }
        using(var sheet=new Bitmap(1024,512))
        using(g=Graphics.FromImage(sheet)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            for(int i=0;i<=24;i++){
                g.ResetTransform();
                g.TranslateTransform(128*(i%8),128*(i/8));
                Draw(i);
            }
            g.ResetTransform();
            using(var brush=new SolidBrush(Color.FromArgb(126,14,15,35))) g.FillEllipse(brush,132,390,120,114);
            sheet.Save(args[0],System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}

