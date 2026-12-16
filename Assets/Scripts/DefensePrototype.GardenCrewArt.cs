using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        Texture2D crewAtlas;
        void FlightTile(int tile,Vector2 p,float width,float tilt,float ratio=1,float opacity=1)
        {
            if(!crewAtlas)crewAtlas=Resources.Load<Texture2D>("MiniGarden/CrewFlight");
            if(!crewAtlas || width<.4f)return;
            var old=GUI.matrix;
            var tint=GUI.color;
            GUI.color=new Color(1,1,1,Mathf.Clamp01(opacity));
            GUI.matrix=old*Matrix4x4.TRS(p,Quaternion.Euler(0,0,tilt),Vector3.one)*Matrix4x4.Translate(-p);
            GUI.DrawTextureWithTexCoords(new Rect(p.x-width/2,p.y-width*ratio/2,width,width*ratio),crewAtlas,new Rect(tile*.25f,0,.25f,1));
            GUI.matrix=old;
            GUI.color=tint;
        }

        static Vector2 CrewArc(CrewShot s,Vector2 from,Vector2 to,float f)
        {
            float wave=Mathf.Sin(f*Mathf.PI);
            Vector2 v=Vector2.Lerp(from,to,f);
            float side=from.x<270?1:-1;
            switch(s.site)
            {
                case BaseSite.Command: v.x+=wave*34*Mathf.Sin(f*7);break;
                case BaseSite.Storage: v.y-=wave*83;break;
                case BaseSite.Crops: v.x+=side*wave*36;v.y-=wave*28;break;
                case BaseSite.Post:
                    v.x+=side*wave*(s.sequence>=3?-90:44+s.sequence*20);
                    v.y-=wave*(s.sequence>=3?-62:43);
                    break;
                case BaseSite.Training:v.x+=(s.sequence==1?-1:1)*19*wave;break;
            }
            return v;
        }

        void DrawCrewEffects(BaseSite site,float x,float foot)
        {
            int id=(int)site;
            ref var a=ref crewStates[id];
            float act=guardClock-guards[id].action;
            var hand=new Vector2(x+(x<270?11:-11),foot-(GardenDepth?65:54));
            if(a.skill && act>.17f && act<1.46f)
            {
                var tint=GUI.color;
                GUI.color=new Color(1,1,1,Grow((act-.17f)/.12f)*Vanish(act,1.46f));
                PrepareRooms();
                var badge=new Rect(x-41,foot-(GardenDepth?128:112)-5*Grow(act),82,24);
                GardenBox(badge,Pine,9);
                int size=roomLight.fontSize;
                roomLight.fontSize=15;
                GUI.Label(badge,CrewSkills[id],roomLight);
                roomLight.fontSize=size;
                GUI.color=tint;
            }
            if(a.skill && site!=BaseSite.Training && site!=BaseSite.Post)Signature(site,x,foot);
            if(a.skill && site==BaseSite.Post && act<.88f)
                for(int n=0;n<3;n++)Emblem(13,hand+new Vector2(0,-(act-.24f)*80),41*Grow((act-.18f)*5),-112+22*n,Vanish(act,.82f));
            if(site==BaseSite.Storage && crewShield>0 && shieldEnd>guardClock)
            {
                Vector2 rail=FieldPixel(new Vector2(0,GateY));
                for(int n=-3;n<=3;n++)if(Mathf.Abs(n)*2<crewShield)
                    FlightTile(2,rail+new Vector2(n*53,-5),24,0,.95f,Vanish(guardClock,shieldEnd));
            }
            if(site==BaseSite.Lookout && markedBug!=null && guardClock<markEnd)
            {
                Vector2 centre=FieldPixel(EnemyAimPoint(markedBug));
                float offset=30+Mathf.Sin(guardClock*6)*3;
                Emblem(11,centre+new Vector2(-offset,-22),24,0,Vanish(guardClock,markEnd));
                Emblem(11,centre+new Vector2(offset,-22),24,-90,Vanish(guardClock,markEnd));
            }
            if(guardClock<rallyEnd)
                Emblem(14,new Vector2(x+19*Mathf.Sin(guardClock*5+id),foot-(GardenDepth?93:77)),16,-15,Vanish(guardClock,rallyEnd));
            foreach(var s in crewShots)
            {
                if(s.site!=site || s.power==0)continue;
                float age=guardClock-s.start;
                if(age<0)continue;
                float f=Mathf.Clamp01(age/s.duration);
                bool relay=site==BaseSite.Salvage && s.sequence>0 || site==BaseSite.Post && s.sequence>=3;
                var from=relay?FieldPixel(s.from):hand;
                var to=FieldPixel(s.point);
                var p=CrewArc(s,from,to,f);
                var behind=CrewArc(s,from,to,Mathf.Max(0,f-.06f));
                float dir=Bearing(p-behind);
                float w=s.skill?1.27f:1;
                if(!s.hit)
                {
                    switch(site)
                    {
                        case BaseSite.Command:
                            for(int j=1;j<=3;j++)Emblem(3,CrewArc(s,from,to,Mathf.Max(0,f-.061f*j)),11-2*j,dir+45,.68f);
                            FlightTile(0,p,27,dir,.79f+.2f*Mathf.Sin(age*47));
                            break;
                        case BaseSite.Salvage:
                            Emblem(0,behind,47*w,dir,.92f,.47f);
                            FlightTile(3,p,31*w,dir,.78f);
                            break;
                        case BaseSite.Storage:
                            FootShade(p.x,Mathf.Lerp(from.y,to.y,f)+9,22,7,.21f);
                            FlightTile(2,p,33,320*f);
                            break;
                        case BaseSite.Training:
                            Emblem(9,behind,36*w,dir+90,.81f);
                            Emblem(8,p,34*w,dir+90);
                            break;
                        case BaseSite.Lookout:
                            Emblem(10,behind,53*w,dir+45);
                            Emblem(11,p,34*w,dir+45);
                            break;
                        case BaseSite.Crops:
                            Emblem(1,behind,22,dir+45);
                            Emblem(7,p,25*w,300*f);
                            break;
                        case BaseSite.Post:
                            Emblem(13,behind,31,dir);
                            FlightTile(1,p,32*w,dir);
                            break;
                    }
                    continue;
                }
                float t=Mathf.Clamp01((age-s.duration)/.43f);
                float fade=1-t*t;
                if(site==BaseSite.Crops && s.skill)
                    for(int k=-1;k<=1;k++)
                        BriarFrame((k+1)*36+Mathf.Min(35,(int)(36*t)),to+new Vector2(k*40,4),63,fade);
                if(site==BaseSite.Lookout && s.skill)
                    Emblem(10,to+(to-from).normalized*(t*285),81,Bearing(to-from)+45,fade);
                if(site==BaseSite.Training && s.skill)
                    Emblem(9,to-Vector2.up*t*70,105*Grow(t*5),0,fade);
                if(site==BaseSite.Salvage)Emblem(2,to,(36+26*t)*w,dir,fade);
                if(site==BaseSite.Storage)Emblem(17,to,62*Grow(t*6),0,fade);
                for(int j=0;j<(s.skill?6:4);j++)
                {
                    var ray=Polar(j*2.4f+id);
                    var tip=to+ray*(10+32*(2*t-t*t))*w+Vector2.up*(27*t*t-13*t);
                    if(site==BaseSite.Storage)FlightTile(2,tip,12*fade,230*t);
                    else if(site==BaseSite.Post)FlightTile(1,tip,15*fade,Bearing(ray));
                    else Emblem(site==BaseSite.Crops?6:site==BaseSite.Lookout?11:site==BaseSite.Training?9:3,
                        tip,(s.skill?23:15)*fade,Bearing(ray)+45+44*t,fade);
                }
            }
        }
    }
}
