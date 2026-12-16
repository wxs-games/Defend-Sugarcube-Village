using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // All takes use one orthographic camera per resident. Keep its floor pivot
        // even when a hand, hat or prop changes the bounds of the packed frame.
        sealed class VillageTake
        {
            public readonly string name;
            readonly int perPage;
            readonly float pivotX, pivotY;
            public readonly Texture2D[] pages=new Texture2D[3];
            public AtlasCrop[] frames;
            bool attempted;

            // Shoe contact centres relative to the camera pivot, measured on the floor plane.
            readonly Vector2 leftSole, rightSole;
            public VillageTake(string name,int perPage,float x,float y,Vector2 leftSole,Vector2 rightSole)
            {
                this.name=name;
                this.perPage=perPage;
                pivotX=x;
                pivotY=y;
                this.leftSole=leftSole;
                this.rightSole=rightSole;
            }

            public void Draw(DefensePrototype game,int pose,float x,float foot,float size,float rail=0)
            {
                if(!attempted)
                {
                    attempted=true;
                    LoadCraftPages(pages,name);
                    if(!LoadLayout(name,pages,perPage,352,352,out frames))
                        Debug.LogError("Invalid village atlas: "+name);
                }
                if(frames==null) return;
                var crop=frames[pose];
                Rect r=crop.pixels, uv=crop.uv;
                float left=x+size*(r.x/352-pivotX), top=foot+size*(r.y/352-pivotY);
                float w=size*r.width/352, h=size*r.height/352;
                if(rail>0)
                {
                    float f=Mathf.Clamp01((rail-top)/h);
                    if(f<=0) return;
                    uv.yMin=uv.yMax-uv.height*f;
                    h*=f;
                }
                else
                {
                    game.GroundOval(game.GardenRect(x-size*.184f,foot-size*.038f,size*.368f,size*.069f),.21f);
                    void Shoe(Vector2 p)
                    {
                        float radius=name=="Pip" ? .083f : .062f;
                        game.GroundOval(game.GardenRect(x+size*(p.x-radius),foot+size*(p.y-.017f),
                            size*2*radius,size*.031f),.42f);
                    }
                    Shoe(leftSole);
                    Shoe(rightSole);
                }
                GUI.DrawTextureWithTexCoords(game.GardenRect(left,top,w,h),pages[pose/perPage],uv);
            }
        }

        readonly VillageTake pip=new VillageTake("Pip",40,.566719f,.877357f,new Vector2(-.124f,0),new Vector2(.089f,.015f));
        readonly VillageTake fern=new VillageTake("Fern",40,.466521f,.894465f,new Vector2(-.033f,.012f),new Vector2(.061f,-.007f));
        readonly VillageTake hazel=new VillageTake("Hazel",32,.48344f,.877973f,new Vector2(-.043f,.01f),new Vector2(.064f,0));
        readonly VillageTake kit=new VillageTake("Kit",40,.524687f,.888721f,new Vector2(-.074f,.004f),new Vector2(.058f,.009f));

        AudioClip padJab, padHook, scopeCatch, postmark, mapFold;
        BaseSite castSite;
        int castPaint=-5, castTick, previousCastTick;
        double castStart;
        MailSequence mail=new MailSequence();

        sealed class MailSequence
        {
            readonly System.Collections.Generic.Queue<(bool stamp,double start)> actions=new System.Collections.Generic.Queue<(bool,double)>();
            public bool Active => actions.Count>0;
            public double End { get; private set; } = -100;

            public void Add(bool stamp)
            {
                double start=System.Math.Max(GardenClock,End);
                actions.Enqueue((stamp,start));
                End=start+(stamp ? 36 : 24)/30.0;
            }

            public int Pose(double now,int tick,bool ready)
            {
                while(actions.Count>0)
                {
                    var action=actions.Peek();
                    int age=VillageTick(now-action.start);
                    if(age<(action.stamp ? 36 : 24)) return (action.stamp ? 60 : 96)+age;
                    actions.Dequeue();
                }
                int idle=Mathf.Min(tick,VillageTick(now-End));
                int cycle=idle%204;
                return ready && cycle<24 ? 96+cycle : (ready ? cycle-24 : idle)%60;
            }
        }
        bool castWorking, castAlert;
        bool LookoutAlert => NoticeLive || DailyTaskReady || (CurrentBaseTask() is BaseAchievement task && BaseAchievementReady(task.Id));

        bool MailReady(long now)
        {
            foreach(var job in progress.baseOperations.jobs)
                if(job.readyAt>0 && job.readyAt<=now) return true;
            return false;
        }

        static int VillageTick(double seconds) => (int)(seconds*30+.0001);
        static int MapTick(int cycle) => VillageTick(GardenClock%(cycle/30.0))%cycle;

        int BeginCastRoom(BaseSite site,bool working,bool alert)
        {
            if(craftRoomActive) StopCraftLoop();
            bool enter=castSite!=site || Time.frameCount-castPaint>1;
            if(enter || working!=castWorking)
            {
                castStart=GardenClock;
                castAlert=alert;
                castTick=-1;
            }
            if(enter)
            {
                void Load(ref AudioClip clip,string name)
                {
                    if(!clip) clip=Resources.Load<AudioClip>("MiniGarden/"+name);
                    AudioReady(clip);
                }
                if(site==BaseSite.Training) { Load(ref padJab,"PadJab"); Load(ref padHook,"PadHook"); }
                if(site==BaseSite.Lookout) Load(ref scopeCatch,"ScopeCatch");
                if(site==BaseSite.Post) Load(ref postmark,"Postmark");
                if(site==BaseSite.Post || site==BaseSite.Command) Load(ref mapFold,"MapFold");
            }
            castSite=site;
            castWorking=working;
            castPaint=Time.frameCount;
            previousCastTick=castTick;
            castTick=VillageTick(GardenClock-castStart);
            return castTick;
        }

        // Compare against the previous repaint so skipped poses still sound once.
        void CastContact(int at,AudioClip clip,float level)
        {
            if(previousCastTick>=0 && previousCastTick<at && castTick>=at && castTick-previousCastTick<12 &&
                uiAudio && !AudioListener.pause && AudioReady(clip))
            {
                uiAudio.PlayOneShot(clip,level);
#if UNITY_EDITOR
                if(recordingCast) castContacts.Add(clip.name);
#endif
            }
        }

        void DrawKeeper(int level,bool indoor)
        {
            if(indoor)
            {
                int tick=BeginCastRoom(BaseSite.Command,false,false);
                CastContact(26,mapFold,.28f);
                hazel.Draw(this,tick<36 ? 60+tick : (tick-36)%60,163,461,361);
                return;
            }
            var r=BuildingBounds(BaseSite.Command,level);
            int cycle=MapTick(216);
            int pose=cycle<180 ? cycle%60 : 60+cycle-180;
            if(level==1) hazel.Draw(this,pose,r.center.x-48,r.yMax-7,139);
            else
            {
                float rail=r.y+r.height*(level==2?.50f:.535f);
                hazel.Draw(this,pose,r.center.x+(level==2?39:4),rail+34,154,rail);
            }
        }

        void DrawWatch(int level,bool indoor)
        {
            bool ready=LookoutAlert;
            if(indoor)
            {
                int tick=BeginCastRoom(BaseSite.Lookout,false,ready);
                int offset=castAlert ? 30 : 0;
                if(tick<offset) fern.Draw(this,90+tick,525,452,390);
                else
                {
                    int pose=(tick-offset)%90;
                    CastContact(tick-pose+19,scopeCatch,.37f);
                    fern.Draw(this,pose,525,452,390);
                }
                return;
            }
            Rect r=BuildingBounds(BaseSite.Lookout,level);
            float rim=r.y+r.height*(level==1?.435f:level==2?.45f:.48f);
            int scan=MapTick(ready?210:180);
            fern.Draw(this,scan<180 ? scan%90 : 90+scan-180,
                r.center.x+(level==2?12:level==1?17:2),rim+36,135,rim);
            if(ready) GardenSignal(r.x+16,r.y+27+4*Mathf.Sin(4*Time.unscaledTime));
        }

        double gloveChange=-100;
        bool trainingOn,trainingRoom;
        int lastPracticePaint=-5;

        void DrawPractice(int level,bool indoor,long now)
        {
            bool running=ProductionAt(BaseSite.Training,now).Running;
            int tick=indoor ? BeginCastRoom(BaseSite.Training,running,false) : MapTick(168);
            bool continuous=trainingRoom==indoor && Time.frameCount-lastPracticePaint<=1;
            if(!continuous) gloveChange=-100;
            else if(trainingOn!=running)
            {
                // Only continue an in-view movement. Opening a resting gym should
                // never trigger an extra round, even when entering from the map.
                int elapsed=Mathf.Clamp(VillageTick(GardenClock-gloveChange),0,12);
                gloveChange=GardenClock-(12-elapsed)/30.0;
            }
            trainingRoom=indoor;
            lastPracticePaint=Time.frameCount;
            trainingOn=running;
            int settle=VillageTick(GardenClock-gloveChange);
            bool transition=settle>=0 && settle<12;
            if(gloveChange>=0 && !transition) tick=settle-12;
            int pose=transition ? (running ? 119-settle : 108+settle) : running ? tick%84 : 84+tick%24;
            float x=177,y=230,size=419;
            if(!indoor)
            {
                Rect ring=BuildingBounds(BaseSite.Training,level);
                x=ring.x+ring.width*(level==1?.416f:level==2?.415f:.398f);
                y=ring.y+ring.height*(level==1?.255f:level==2?.251f:.342f);
                size=ring.width*.495f;
            }
            pip.Draw(this,pose,x+.407f*size,y+.411f*size,size);
            if(!running || transition) return;
            if(indoor)
            {
                int start=castTick-pose;
                CastContact(start+17,padJab,.42f);
                CastContact(start+32,padHook,.43f);
                CastContact(start+58,padHook,.49f);
            }
            int age=pose-(pose>=58?58:pose>=32?32:17);
            if(age<0 || age>=7) return;
            // Brief flecks of straw travel outwards, never around the resting glove.
            for(int j=0;j<5;j++)
            {
                float a=2.06f+j*.5f, u=age/7f, r=size*(.065f+u*(.087f+.024f*(j%2)));
                float d=size*(.013f+.006f*(j%2))*(1-u);
                GardenBox(GardenRect(x+r*Mathf.Cos(a),y+r*Mathf.Sin(a)+size*.036f*u*u,d,d*.76f),
                    j%2==0 ? new Color32(255,244,190,255) : Honey,d*.24f);
            }
        }

        void DrawMail(bool indoor,long now)
        {
            bool ready=MailReady(now);
            int tick=indoor ? BeginCastRoom(BaseSite.Post,false,false) : MapTick(1020);
            int pose=mail.Pose(GardenClock,tick,ready);
            if(indoor && mail.Active)
            {
                if(pose<96) CastContact(castTick+75-pose,postmark,.54f);
                else CastContact(castTick+101-pose,mapFold,.39f);
            }
            if(indoor) kit.Draw(this,pose,452,470,412);
            else
            {
                kit.Draw(this,pose,622,1428,158);
                if(ready)
                {
                    Rect roof=BuildingBounds(BaseSite.Post,Occupied(BaseSite.Post));
                    GardenSignal(roof.xMax-61,roof.y+6+4*Mathf.Sin(Time.unscaledTime*3));
                }
            }
        }
    }
}
