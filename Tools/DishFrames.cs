using System;
using System.Drawing;
using System.Drawing.Drawing2D;


class DishFrames
{
    const string Ink = "#151932", Gold = "#ee872f", Dark = "#343d61";
    static Graphics g;
    static double yaw, tilt;
    static PointF Project(double x, double y, double z)
    {
        double forward = z*Math.Cos(tilt)-y*Math.Sin(tilt);
        double depth = forward*Math.Cos(yaw)-x*Math.Sin(yaw);
        return new PointF((float)(128+x*Math.Cos(yaw)+forward*Math.Sin(yaw)),
            (float)(128-(z*Math.Sin(tilt)+y*Math.Cos(tilt))*.95+depth*.312));
    }
    static PointF Rim(double angle, double radius, double offset=0)
    {
        return Project(radius*Math.Cos(angle),radius*Math.Sin(angle),radius*radius*.0019+offset);
    }
    static void Shape(PointF[] points,string color,float line=0)
    {
        using(var brush=new SolidBrush(ColorTranslator.FromHtml(color)))g.FillPolygon(brush,points);
        if(line>0) using(var pen=new Pen(ColorTranslator.FromHtml(Ink),line))g.DrawPolygon(pen,points);
    }
    static void Rod(PointF p,PointF q,float width,string color)
    {
        using(var pen=new Pen(ColorTranslator.FromHtml(color),width)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawLine(pen,p,q);
        }
    }
    static void Disc(PointF point,float radius,string color)
    {
        using(var brush=new SolidBrush(ColorTranslator.FromHtml(color)))
            g.FillEllipse(brush,point.X-radius,point.Y-radius,2*radius,2*radius);
    }
    static void Mount(double angle,PointF collar)
    {
        var foot=Rim(angle,86);
        var socket=Rim(angle,86,6);
        Disc(foot,9,Ink);
        Disc(foot,6.5f,Dark);
        Rod(foot,socket,12,Ink);
        Disc(socket,7,Ink);
        Disc(socket,5,Gold);
        Rod(socket,collar,9,Ink);
        Rod(socket,collar,4.5f,"#7784a2");
        Disc(socket,3.5f,Ink);
        Disc(socket,2,"#e6daca");
    }
    static PointF[] Ring(double radius,double offset)
    {
        var points=new PointF[120];
        for(int i=0;i<120;i++)points[i]=Rim(i*Math.PI/60,radius,offset);
        return points;
    }
    static void Render(double a)
    {
        yaw=a;
        tilt=.80+.12*Math.Cos(a*3);
        var axis=Project(0,0,-13);
        var foot=new PointF(128,221);
        foreach(int side in new[]{-1,1}){
            var anchor=new PointF(128+side*31,222);
            var hinge=new PointF(128,167);
            Rod(anchor,hinge,16,Ink);
            Rod(anchor,hinge,10,"#626e90");
        }
        Rod(foot,axis,37,Ink);
        Rod(foot,axis,29,Dark);
        Rod(new PointF(92,226),new PointF(164,226),19,Ink);
        Rod(new PointF(93,224),new PointF(163,224),10,"#687393");
        foreach(int x in new[]{98,158}){
            Disc(new PointF(x,225),5,Ink);
            Disc(new PointF(x,225),3,Gold);
        }
        Shape(Ring(100,-19),Dark,5);
        Shape(Ring(104,-10),Gold,4);
        Shape(Ring(105,0),"#e9d9c5",5);
        Shape(Ring(99,0),"#abb0c3",2);
        var face=Ring(98,0);
        var light=new PointF[71];
        Array.Copy(face,light,70);
        light[70]=Project(-24,15,6);
        Shape(light,"#d5cbbf");
        for(int k=0;k<12;k++){
            double t=k*Math.PI/6;
            for(int j=0;j<7;j++)Rod(Rim(t,j*14),Rim(t,(j+1)*14),1,"#62657c");
        }
        Shape(Ring(23,0),Dark,4);
        Shape(Ring(16,8),Gold,3);
        var hub=Project(0,0,100);
        // Attach to the receiver collar, behind the front cap.
        var collar=Project(0,0,76);
        for(int k=0;k<3;k++) Mount(k*Math.PI*2/3+Math.PI/6,collar);
        Disc(collar,20,Ink);
        Disc(collar,16,Dark);
        Rod(Project(0,0,81),hub,36,Ink);
        Rod(Project(0,0,81),hub,29,Gold);
        Shape(Ring(17,109),Ink,3);
        Shape(Ring(13,111),"#ffbb56");
        Shape(Ring(8,113),"#fff4ce");
    }
    static void Main(string[] args)
    {
        using(var sheet=new Bitmap(2048,2048))
        using(g=Graphics.FromImage(sheet)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            for(int i=0;i<64;i++){
                g.ResetTransform();
                g.TranslateTransform(i%8*256,i/8*256);
                Render(-1.15+2.30*i/63);
            }
            sheet.Save(args[0],System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}


