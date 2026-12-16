using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Bake the pickup and loaded walk in local coordinates. Feet at (0,0), Y down.
// Build with csc /out:Carry.exe Tools\CarryFrames.cs and run from project root.
class CarryFrames
{
    const string Ink="#171930", Suit="#ff892c", Skin="#ffd4a5", Boot="#414361";
    static Graphics g;
    static Image parcel;
    static float Ease(float t, float a, float b)
    {
        float p = Math.Max(0, Math.Min(1, (t-a)/(b-a)));
        return p*p*(3-2*p);
    }
    static float Sin(float t) { return (float)Math.Sin(t*Math.PI); }
    static float Cos(float t) { return (float)Math.Cos(t*Math.PI); }
    static void Oval(float x,float y,float w,float h,string fill,float line=0)
    {
        using(var b=new SolidBrush(ColorTranslator.FromHtml(fill))) g.FillEllipse(b,x-w/2,y-h/2,w,h);
        if(line>0) using(var p=new Pen(ColorTranslator.FromHtml(Ink),line)) g.DrawEllipse(p,x-w/2,y-h/2,w,h);
    }
    static void Line(float x,float y,float u,float v,float width,string color)
    {
        using(var p=new Pen(ColorTranslator.FromHtml(color),width)){
            p.StartCap=p.EndCap=LineCap.Round;
            g.DrawLine(p,x,y,u,v);
        }
    }
    static void Leg(float foot,float height,float hip,float hipY,float direction,float depth,bool near)
    {
        float ankleY=-2.6f-height+depth;
        float dx=foot-hip,dy=ankleY-hipY;
        float len=(float)Math.Sqrt(dx*dx+dy*dy);
        float bend=(float)Math.Sqrt(Math.Max(0, 39-len*len*.25f));
        float knee=(foot+hip)*.5f+direction*bend*dy/len;
        float ky=(ankleY+hipY)*.5f-direction*bend*dx/len;
        string cloth=near?Suit:"#b5542c";
        Line(hip,hipY,knee,ky,7,Ink);
        Line(knee,ky,foot,ankleY,6.8f,Ink);
        Line(hip,hipY,knee,ky,5,cloth);
        Line(knee,ky,foot,ankleY,4.6f,cloth);
        Line(foot,ankleY-2,foot+direction*2,ankleY,5.6f,Ink);
        Line(foot,ankleY-2,foot+direction*2,ankleY,3.4f,Boot);
    }
    static void Arm(float shoulder,float sy,float hand,float hy,float outward)
    {
        float elbow=(shoulder+hand)/2+outward;
        float ey=(sy+hy)/2+3;
        Line(shoulder,sy,elbow,ey,6,Ink);
        Line(elbow,ey,hand,hy,5.7f,Ink);
        Line(shoulder,sy,elbow,ey,4,Suit);
        Line(elbow,ey,hand,hy,3.7f,"#d3692d");
    }
    static void Head(float x,float y,float facing,float look)
    {
        GraphicsState state=g.Save();
        g.TranslateTransform(x,y);
        g.RotateTransform(facing*look);
        Oval(0,0,24,17,Ink);
        Oval(3*facing,1,19,14,Skin,1.2f);
        Oval(4*facing-3,1.4f,2,4,Ink);
        Oval(4*facing+3,1.4f,2,4,Ink);
        Line(5*facing-1,4.5f,5*facing+1,4.5f,.85f,Ink);
        Oval(0,-7,27,14,"#fff5df",1.5f);
        Line(2*facing,-12,5*facing,-5,2.6f,Suit);
        float brim=2*facing;
        Line(brim-14,-3+facing,brim+14,-3-facing,5,Ink);
        Line(brim-14,-3+facing,brim+14,-3-facing,3.2f,"#fff4dc");
        Line(brim-13,-3+facing,brim+13,-3-facing,1,Suit);
        g.Restore(state);
    }
    // Rotate the four corners in the ground plane; draw the two visible sides.
    static void Panel(string color, params PointF[] points)
    {
        using(var brush=new SolidBrush(ColorTranslator.FromHtml(color))) g.FillPolygon(brush,points);
        using(var pen=new Pen(ColorTranslator.FromHtml(Ink),1.05f)) g.DrawPolygon(pen,points);
    }
    static void Carton(float x,float y,float turn)
    {
        if (turn==0 || turn==1) {
            g.DrawImage(parcel,x-14,y-27,28,28);
            return;
        }
        PointF[] bottom=new PointF[4], top=new PointF[4];
        for(int i=0;i<4;i++){
            float angle=i*.5f-turn;
            float u=x+13*Cos(angle), v=y-5+4.6f*Sin(angle);
            top[i]=new PointF(u,v-16.5f);
            bottom[i]=new PointF(u,v);
        }
        for(int i=0;i<4;i++){
            int j=(i+1)%4;
            if (top[i].X<=top[j].X) continue;
            float shade=top[j].Y-top[i].Y;
            Panel(shade>0?"#aa6a35":"#dea458",top[i],top[j],bottom[j],bottom[i]);
            float width=top[i].X-top[j].X;
            if(width>3){
                float m=(top[i].X+top[j].X)*.5f,n=(top[i].Y+top[j].Y)*.5f;
                if(i%2==1) Line(m,n+1,m,n+15,Math.Min(width*.22f,3),"#495775");
                else Line(m-width*.13f,n+7,m+width*.13f,n+7-shade*.25f,2.8f,"#ffedd0");
            }
        }
        Panel("#ffe3ab",top);
        Line((top[1].X+top[2].X)/2,(top[1].Y+top[2].Y)/2,
            (top[3].X+top[0].X)/2,(top[3].Y+top[0].Y)/2,2,"#9196aa");
    }
    static void Draw(float t,float stride)
    {
        float down=Ease(t,.1f,.84f);
        float grip=Ease(t,.28f,.84f);
        float up=Ease(t,1.03f,1.86f);
        float squat=down-up;
        float turn=Ease(t,2.04f,3.16f);
        float front=Sin(turn);
        float face=-Cos(turn);
        float step=Sin(stride*2);
        float stepLift=-3.4f*step;
        float bob=.8f*Math.Abs(step)+1.1f*Math.Abs(Sin(turn*2));
        float hipY=-14+6*squat-bob;
        float hip=3*squat-1.8f*face*up;
        float torso=hip-5*squat-1.3f*face*up;
        float shoulderY=hipY-6+2*squat;
        float x=-23*(1-up)+18*face*up;
        float y=-1-6*up+2.5f*front-bob+.6f*Sin(Ease(t,1.83f,2.06f));
        float foot=stride<.5f?5-20*stride:-5+20*(stride-.5f)-3*Sin(4*stride);
        float shift=2*Sin(2*turn);
        Leg(-foot-1,Math.Max(0,-stepLift)+Math.Max(0,shift),hip,hipY,face,-1,false);
        Leg(foot+1,Math.Max(0,stepLift)+Math.Max(0,-shift),hip,hipY,face,0,true);
        Oval(torso,shoulderY+3,15,15,Suit,1.5f);
        Line(hip-4,hipY,hip+4,hipY,2.4f,Ink);
        Head(torso-2*squat,shoulderY-10+squat-2*up-1.5f*front,face,20*squat+4*up);
        float gripWidth=11-3*Sin(turn*2)*Sin(turn*2);
        float handY=(shoulderY+7)*(1-grip)+(y-4)*grip;
        for(int side=-1;side<=1;side+=2){
            float shoulder=torso+side*6;
            float contact=x+side*gripWidth;
            if (side*face>0) contact-=face*12;
            float hand=shoulder*(1-grip)+contact*grip;
            Arm(shoulder,shoulderY,hand,handY,side*2.3f);
        }
        Carton(x,y,turn);
        for(int side=-1;side<=1;side+=2){
            float hand=(torso+side*6)*(1-grip)+(x+side*gripWidth)*grip;
            if (side*face>0 && front<.4f && grip>.85f) continue;
            Oval(hand,handY,5.5f,5.2f,Boot,1);
            Oval(hand,handY-.6f,4.2f,3.5f,"#ecb079");
        }
    }
    static void Main()
    {
        using(parcel=Image.FromFile("Assets/Resources/Outpost/Parcel.png"))
        using(var sheet=new Bitmap(1920,1600))
        using(g=Graphics.FromImage(sheet)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            for(int i=0;i<100;i++){
                g.ResetTransform();
                g.TranslateTransform(i%10*192+96,i/10*160+142);
                g.ScaleTransform(2.45f,2.45f);
                Draw(i<76?i/24f:3.2f,i<76?0:(i-76)/24f);
            }
            sheet.Save("Assets/Resources/Outpost/Carry.png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
