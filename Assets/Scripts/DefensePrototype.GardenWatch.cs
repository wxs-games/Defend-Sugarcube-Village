using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Pages 0..6 follow BaseSite. Each has two independent camera views.
        // Page 7 holds the eight front-facing roster takes.
        const int BasicStart=21, BasicCount=18, SpecialStart=BasicStart+BasicCount, SpecialCount=26;
        const int FramesPerView=SpecialStart+SpecialCount;
        const int BasicRelease=8, SpecialRelease=12;
        sealed class WatchPage
        {
            public Texture2D sheet;
            public AtlasCrop[] frames;
            public WatchPage(int id,bool depth=false)
            {
                string key=id==7?"WatchLine":(depth?"DepthWatch":"Watch")+id;
                sheet=Resources.Load<Texture2D>("MiniGarden/"+key);
                if(!sheet || !LoadLayout(key,new[]{sheet},id==7?64:2*FramesPerView,208,208,out frames))
                    Debug.LogError("Invalid watch atlas: "+key);
            }
        }
        readonly WatchPage[] depthPages=new WatchPage[7];
        readonly WatchPage[] watchPages=new WatchPage[8];
        struct GuardMotion
        {
            public float action, scan, nextScan;
            public Vector2 hit;
            public Enemy focus;
        }
        readonly GuardMotion[] guards=new GuardMotion[7];
        float guardClock;

#if UNITY_EDITOR
        int castSeen, scanSeen, actionSeen;
#endif
        void ResetWatch()
        {
            guardClock=0;
#if UNITY_EDITOR
            castSeen=actionSeen=scanSeen=signaturesSeen=0;
#endif
            for(int i=0;i<guards.Length;i++)
                guards[i]=new GuardMotion{action=-10,scan=-10,nextScan=.05f+i*.095f};
        }

        void StepWatch(float dt)
        {
            guardClock+=dt;
            if(deployedResidents==0) return;
            float nearest=float.PositiveInfinity;
            foreach(var e in enemies)
                if(e.Health>0 && e.Type!=EnemyType.BuildCarrier)
                    nearest=Mathf.Min(nearest,e.Position.y-EnemyStopY(e));
            if(nearest>5f) return;
            foreach(var site in JoinOrder)
            {
                int i=(int)site;
                ref var guard=ref guards[i];
                if(!Deployed(site) || guardClock<guard.nextScan || nearest>4.9f-.36f*((i*5)%7)) continue;
                // Stagger reactions if a whole group crosses the threshold together.
                guard.scan=guardClock+.046f*((i*3)%7);
                guard.nextScan=guardClock+3.05f+.31f*i;
            }
        }

        int GuardPose(int id,bool field)
        {
            float t=field?guardClock:(float)(GardenClock%10000);
            float depth=1;
            if(field)
            {
                var g=guards[id];
                float action=t-g.action;
                float rate=crewStates[id].rate;
                bool skill=crewStates[id].skill;
                int count=skill?SpecialCount:BasicCount;
                float sample=action*rate;
                if(sample>=0 && sample<count)
                {
#if UNITY_EDITOR
                    if(sample>=(skill?SpecialRelease:BasicRelease))
                    {
                        castSeen|=1<<id;
                        actionSeen|=1<<(id+(skill?7:0));
                    }
#endif
                    return (skill?SpecialStart:BasicStart)+(int)sample;
                }
                float scan=(t-g.scan)*17;
                float restTime=scan<0?-scan/17:(scan-13)/17;
                depth=Mathf.SmoothStep(0,1,Mathf.Min(action-count/rate,restTime)*3);
                if(scan>=0 && scan<13)
                {
#if UNITY_EDITOR
                    if(scan>=3) scanSeen|=1<<id;
#endif
                    return 8+(int)scan;
                }
            }
            // One half breath is sampled from the rigidly planted pose.
            float phase=t/(2.19f+.137f*((id*3)%7))+.237f*id;
            return Mathf.RoundToInt(7*depth*Mathf.Abs(Mathf.Sin(phase*Mathf.PI)));
        }

        void DrawWatch(int id,float x,float foot,float height,bool field)
        {
            int page=field?id:7;
            bool depth=field && GardenDepth;
            var pages=depth?depthPages:watchPages;
            var art=pages[page]??=new WatchPage(page,depth);
            if(art.frames==null) return;
            int pose=GuardPose(id,field);
            int frame=(field?(x<270?FramesPerView:0):id*8)+pose;
            var crop=art.frames[frame];
            var r=crop.pixels;
            // Lock the origin to the resting soles even when the mallet lifts.
            var rest=art.frames[frame-pose].pixels;
            float scale=height*.93f/(rest.height-10);
            var area=new Rect(x+(r.x-104)*scale,foot+(r.y-rest.yMax+5)*scale,r.width*scale,r.height*scale);
            if(field)
            {
                FootShade(x+height*.05f,foot-height*.01f,height*.65f,height*.175f,.32f);
                FootShade(x,foot-height*.013f,height*.43f,height*.097f,.40f);
            }
            else GroundOval(new Rect(x-height*.246f,foot-height*.068f,height*.492f,height*.082f),.23f);
            GUI.DrawTextureWithTexCoords(area,art.sheet,crop.uv);
        }
    }
}
