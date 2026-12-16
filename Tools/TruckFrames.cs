using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Orthographic projection. Local axes are right, forward, and height.
class TruckFrames
{
    const string Ink="#16172e", Cream="#95a2b6", Side="#475776", Orange="#f59534";
    static Graphics canvas;
    static double sin, cos;
    static PointF P(double x,double z,double h)
    {
        return new PointF((float)(80+2*(x*cos+z*sin)), (float)(98+2*(.68*(z*cos-x*sin)-.733*h)));
    }
    static void Panel(string color, params PointF[] points)
    {
        using(var brush=new SolidBrush(ColorTranslator.FromHtml(color))) canvas.FillPolygon(brush,points);
        using(var pen=new Pen(ColorTranslator.FromHtml(Ink),1.9f)) canvas.DrawPolygon(pen,points);
    }
    static void Box(double x,double x1,double z,double z1,double h,double h1,string top,string side,string front)
    {
        Panel(side,P(x,z,h),P(x,z1,h),P(x,z1,h1),P(x,z,h1));
        Panel(front,P(x,z1,h),P(x1,z1,h),P(x1,z1,h1),P(x,z1,h1));
        Panel(top,P(x,z,h1),P(x1,z,h1),P(x1,z1,h1),P(x,z1,h1));
    }
    static void Wheel(int x,int z)
    {
        var ring = new PointF[24];
        for(int radius=5;radius>=2;radius-=3){
            for(int i=0;i<24;i++){
                double a=i*Math.PI/12;
                ring[i]=P(x,z+radius*Math.Cos(a),5+radius*Math.Sin(a));
            }
            Panel(radius==5?Ink:Side,ring);
        }
    }
    static void Render(double angle)
    {
        sin=Math.Sin(angle);
        cos=Math.Cos(angle);
        using(var shadow=new SolidBrush(Color.FromArgb(105,12,16,36)))
            canvas.FillPolygon(shadow,new[]{P(-15,-26,0),P(14,-26,0),P(14,25,0),P(-15,25,0)});
        Box(-11,11,-24,23,5,10,Ink,Ink,Ink);
        foreach(int z in new[]{-17,-6,16}){
            Box(-12,-8,z-4,z+4,1,8,Ink,Ink,Ink);
            Box(8,12,z-4,z+4,1,8,Ink,Ink,Ink);
            Wheel(-13,z);
        }
        const string Hull="#394965", Edge="#72809b", Rust="#ad4925";
        // Reinforced supply pod with external rails and transverse tie-down bands.
        Box(-14,14,-25,5,9,27,Hull,Side,Ink);
        Box(-15,15,-25,5,8,12,Edge,Ink,Hull);
        foreach(int z in new[]{-24,-16,-6,2})
            Box(-15,15,z,z+2,12,29,Edge,Hull,Ink);
        foreach(int x in new[]{-14,11})
            Box(x,x+3,-25,5,27,30,Hull,Side,Ink);
        Box(-9,9,-19,0,28,30,Side,Ink,Hull);
        Panel(Orange,P(-1,-18,30),P(6,-18,30),P(1,-11,30),P(5,-11,30),
            P(-5,-1,30),P(-2,-9,30),P(-6,-9,30));
        Box(-13,13,6,24,7,23,Edge,Hull,Side);
        Panel("#213249",P(-12,24,14),P(12,24,14),P(11,24,22),P(-11,24,22));
        Panel("#567491",P(-10,24,16),P(-5,24,21),P(8,24,21),P(3,24,16));
        Box(-1,1,24,25,14,22,Side,Ink,Ink);
        Box(-14,14,6,23,23,25,Hull,Side,Ink);
        Box(-8,8,8,17,25,27,Side,Ink,Ink);
        for(int z=10;z<17;z+=3) Box(-6,6,z,z+1,27,28,Ink,Ink,Ink);
        Box(-15,15,23,28,5,9,Edge,Ink,Hull);
        Box(-7,7,24,26,9,14,Ink,Ink,Ink);
        foreach(int x in new[]{-13,8}){
            Box(x,x+5,24,26,10,14,Orange,Orange,"#fff0be");
            Box(x,x+5,17,21,25,28,"#ffd372",Rust,Orange);
            Box(x,x+5,26,29,5,9,Orange,Rust,Rust);
        }
        foreach(int x in new[]{-9,6}) Box(x,x+3,25,29,5,15,Hull,Ink,Ink);
    }
    static void Main(string[] args)
    {
        using(var sheet=new Bitmap(1280,640))
        using(canvas=Graphics.FromImage(sheet)){
            canvas.SmoothingMode=SmoothingMode.AntiAlias;
            for(int frame=0;frame<32;frame++){
                canvas.ResetTransform();
                canvas.TranslateTransform(160*(frame%8),160*(frame/8));
                Render(frame*.46/31);
            }
            sheet.Save(args[0],System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
