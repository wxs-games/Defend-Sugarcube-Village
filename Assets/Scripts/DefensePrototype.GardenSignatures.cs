using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        Texture2D signatureSheet;
#if UNITY_EDITOR
        int signaturesSeen;
#endif
        // Single batched atlas, all paths are in portrait coordinates (down is +Y).
        void Emblem(int tile,Vector2 p,float w,float degrees=0,float alpha=1,float aspect=1)
        {
            if(w<.6f || alpha<=0 || p.y<0) return;
            if(!signatureSheet) signatureSheet=Resources.Load<Texture2D>("MiniGarden/GardenSignatures");
            if(!signatureSheet) return;
            var matrix=GUI.matrix;
            var color=GUI.color;
            GUI.color=new Color(color.r,color.g,color.b,color.a*Mathf.Clamp01(alpha));
            if(degrees!=0)
                GUI.matrix=matrix*Matrix4x4.TRS(p,Quaternion.Euler(0,0,degrees),Vector3.one)*Matrix4x4.Translate(-p);
            GUI.DrawTextureWithTexCoords(new Rect(p.x-w*.5f,p.y-w*aspect*.5f,w,w*aspect),signatureSheet,
                new Rect(tile%4*.25f,(4-tile/4)*.2f,.25f,.2f));
            GUI.matrix=matrix;
            GUI.color=color;
#if UNITY_EDITOR
            if(tile<16) signaturesSeen|=1<<(tile/2);
#endif
        }
        static float Grow(float t)=>Mathf.SmoothStep(0,1,t);
        static float Vanish(float t,float span)=>Grow((span-t)/.23f);
        static Vector2 Flight(Vector2 a,Vector2 b,float t,float h)
        {
            t=Mathf.Clamp01(t);
            return Vector2.Lerp(a,b,t)-Vector2.up*(4*h*t*(1-t));
        }
        static float Bearing(Vector2 d)=>Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;

        void AcornWake(Vector2 a,Vector2 b,float t)
        {
            // Follow the same parabolic path as the thrown seed.
            Vector2 Point(float s)=>Vector2.Lerp(a,b,s)-Vector2.up*(61*Mathf.Sin(s*Mathf.PI));
            var head=Point(t);
            float k=Mathf.Sin(t*Mathf.PI);
            var mid=Point(Mathf.Max(0,t-.08f));
            Emblem(0,mid,43*k,Bearing(head-mid),.95f,.63f);
            if(t>.19f) Emblem(1,Point(t-.19f),13*k,t*420,.91f);
        }

        void Signature(BaseSite site,float x,float foot)
        {
            ref var g=ref guards[(int)site];
            float t=guardClock-g.action;
            if(site==BaseSite.Salvage)t-=.6f;
            if(site==BaseSite.Lookout)t-=.4f;
            if(t<0 || t>2.15f) return;
            var rail=FieldPixel(new Vector2(0,GateY));
            var hero=FieldPixel(HeroFoot);
            var hand=new Vector2(x,foot-(GardenDepth?66:55));
            float side=x>270?-1:1;
            var target=FieldPixel(g.hit);
            switch(site)
            {
                case BaseSite.Salvage:
                {
                    // A hot metal flash marks the original contact, even on a fatal hit.
                    float v=Mathf.Clamp01(t/.51f);
                    Emblem(2,target,85*(.45f+.65f*Grow(t/.1f)),v*50,1-Grow(t/.31f));
                    for(int n=0;n<9;n++)
                    {
                        float a=n*2.4f;
                        Vector2 d=Polar(a);
                        Vector2 tip=target+d*((16+50*(1-(1-v)*(1-v)))*(n%2==0?1:.72f));
                        tip.y+=v*v*49-21*v;
                        Emblem(3,tip,26*(1-v*v),Bearing(d)+45+v*37,1-v,.68f);
                    }
                    float lift=Grow((t-.15f)/.25f);
                    Emblem(0,hand+new Vector2(-side*14,-34*lift),65,side*(-80+147*lift),lift*Vanish(t,.68f));
                    break;
                }
                case BaseSite.Storage:
                {
                    // Plates rise in pairs from the central joint out to the thread spools.
                    for(int n=-3;n<=3;n++)
                    {
                        float age=t-.24f-Mathf.Abs(n)*.092f;
                        float v=Grow(age/.19f);
                        var p=rail+new Vector2(n*53,22*(1-v)-5*Mathf.Sin(v*Mathf.PI));
                        Emblem(5,p,47*v,0,Vanish(age,1.02f),.86f);
                    }
                    float shield=Grow((t-.18f)/.34f);
                    var seal=Flight(hand,rail,shield,38);
                    Emblem(4,seal,62*Grow((t-.18f)/.18f),12*(shield-1),Vanish(t,1.66f));
                    break;
                }
                case BaseSite.Crops:
                {
                    float stem=Grow((t-.22f)/.36f);
                    if(stem<1) Emblem(1,Flight(hand,rail,stem,45),33*Grow((t-.19f)/.19f),stem*290);
                    for(int n=-4;n<=4;n++)
                    {
                        float a=t-.49f-Mathf.Abs(n)*.083f;
                        float k=Grow(a/.22f);
                        var root=rail+new Vector2(n*43,Mathf.Sin(n*1.5f)*4);
                        Emblem(6,root,60*k,n%2==0?18:35,Vanish(a,1.15f),.88f);
                        if(n%2==0)
                        {
                            float bloom=Grow((a-.15f)/.19f);
                            Emblem(7,root-Vector2.up*12*bloom,(n==0?42:31)*bloom,70*bloom,Vanish(a,1.21f));
                        }
                    }
                    break;
                }
                case BaseSite.Training:
                {
                    float v=Grow((t-.07f)/.21f);
                    float heading=Bearing(target-hand)+90;
                    var fist=Flight(hand,target,v,17);
                    for(int n=1;n<=3;n++)
                    {
                        float f=Grow((t-.07f-n*.033f)/.21f);
                        Emblem(9,Flight(hand,target,f,17),47-n*6,heading,.75f*f*Vanish(t,.54f),.64f);
                    }
                    Emblem(8,fist,44*Grow(t/.14f),heading,Vanish(t,.49f));
                    float shock=Grow((t-.24f)/.33f);
                    Emblem(9,target-Vector2.up*(shock*41),90*shock,0,1-shock,.76f);
                    break;
                }
                case BaseSite.Lookout:
                {
                    if(t>1.08f) break;
                    if(g.focus==null || g.focus.Health<=0 || !g.focus.Body.gameObject.activeSelf) break;
                    target=FieldPixel(EnemyAimPoint(g.focus));
                    float swipe=Grow((t-.16f)/.23f);
                    float reach=Mathf.Clamp(g.focus.Size*LayoutHeight/(2*PortraitCameraSize),46,128);
                    Vector2 dir=new Vector2(-.8f,.6f);
                    Emblem(10,target+dir*((swipe-.5f)*reach),reach*1.18f,0,swipe*Vanish(t,.58f));
                    for(int i=0;i<3;i++)
                    {
                        float f=Mathf.Clamp01((t-.28f-i*.045f)/.66f);
                        Vector2 d=new Vector2((i-1)*32-12,-reach*.38f-12*i);
                        var tip=target+d*f+new Vector2(9*Mathf.Sin(f*6+i),54*f*f);
                        Emblem(11,tip,(i==1?26:17)*Grow(f*6),i*83+168*f,1-f*f);
                    }
                    break;
                }
                case BaseSite.Post:
                {
                    var dest=hero-Vector2.up*62;
                    float v=Grow((t-.23f)/.48f);
                    var letter=Flight(hand,dest,v,54);
                    for(int n=1;n<=3;n++)
                    {
                        var trail=Flight(hand,dest,Grow((t-.23f-.041f*n)/.48f),54);
                        Emblem(13,trail,(40-6*n)*Grow(t/.38f),Bearing(letter-trail)-12,Vanish(t,.79f));
                    }
                    Emblem(12,letter,36*Grow((t-.18f)/.18f),side*(v*35-20),Vanish(t,.86f));
                    float spread=Grow((t-.64f)/.29f);
                    for(int s=-1;s<=1;s+=2)
                        Emblem(13,hero+new Vector2(s*(21+spread*30),-43-17*spread),42*spread,s<0?166:-14,Vanish(t,1.34f));
                    break;
                }
                case BaseSite.Command:
                {
                    float flag=Grow((t-.25f)/.31f);
                    Emblem(15,rail-Vector2.up*(flag*38),48*flag,4*Mathf.Sin(9*t),Vanish(t,1.94f));
                    for(int n=0;n<5;n++)
                    {
                        float a=t-.28f-n*.11f;
                        float v=Mathf.Clamp01(a/.94f);
                        var p=Flight(hand,new Vector2(270+side*177,foot-57),v,62);
                        p.y+=9*Mathf.Sin(10*v+n);
                        Emblem(14,p,(n%2==0?29:21)*Grow(a/.16f),-22+23*Mathf.Sin(9*v),Vanish(a,.96f));
                    }
                    break;
                }
            }
        }
    }
}
