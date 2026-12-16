using System;
using System.Drawing;
using System.Drawing.Drawing2D;
class PickupArt {
 static Color C(string hex) {return ColorTranslator.FromHtml("#"+hex);}
 static Graphics g;
 static void Capsule(int x,int y,int w,int h,string color){
  using(var path=new GraphicsPath()){
   path.AddArc(x,y,h,h,90,180);path.AddArc(x+w-h,y,h,h,270,180);path.CloseFigure();
   using(var b=new SolidBrush(C(color)))g.FillPath(b,path);
  }
 }
 static void Art(bool gold,bool pointer){
  string ink="14192f",edge=gold?"ffbc53":"59dbe7",hi=gold?"fff1bc":"dbfcff";
  Capsule(3,10,89,35,ink);
  Capsule(3,8,89,35,edge);
  Capsule(5,10,85,31,"222c49");
  Capsule(9,11,77,14,"354563");
  Capsule(2,4,43,43,ink);
  Capsule(2,2,43,43,ink);
  Capsule(4,4,39,39,edge);
  Capsule(5,5,37,33,hi);
  Capsule(6,7,35,34,gold?"c88a52":"487da5");
  Capsule(7,7,33,29,gold?"ffe7ae":"c6eff4");
  if(pointer){
   int x=gold?24:71;
   using(var brush=new SolidBrush(C(ink)))g.FillPolygon(brush,new[]{new Point(x-11,43),new Point(x+11,43),new Point(x,54)});
   using(var brush=new SolidBrush(C(edge)))g.FillPolygon(brush,new[]{new Point(x-8,42),new Point(x+8,42),new Point(x,51)});
  }
  Capsule(49,10,23,1,hi);
 }
 static void Main(string[] args){
 using(var img=new Bitmap(384,864))
 using(g=Graphics.FromImage(img)){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  g.ScaleTransform(4,4);
  for(int row=0;row<4;row++){
   Art(row%2==0,row<2);
   g.TranslateTransform(0,54);
  }
  img.Save(args[0],System.Drawing.Imaging.ImageFormat.Png);
 }}
}
