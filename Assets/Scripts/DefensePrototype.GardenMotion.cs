using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private void GardenSignal(float x,float y)
        {
            Rect r=GardenRect(x-27,y-31,54,62);
            GardenBox(r,Bark,16);
            GardenBox(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),Honey,14);
            GUI.Label(r,"!",primaryButtonStyle);
        }

        readonly Texture2D[] scoutPages = new Texture2D[4];
        const int PatrolFrames=288;
        Texture2D scoutQuiet;
        struct AtlasCrop
        {
            public Rect uv, pixels;
        }
        AtlasCrop[] scoutCrops;

        bool LoadScoutLayout()
        {
            return LoadLayout("Scout",scoutPages,72,224,256,out scoutCrops,scoutQuiet,40);
        }

        static bool LoadLayout(string role,Texture2D[] pages,int perPage,int tileW,int tileH,
            out AtlasCrop[] result,Texture2D extra=null,int extraCount=0)
        {
            result=null;
            var data=Resources.Load<TextAsset>("MiniGarden/"+role+"Layout");
            var crops=new AtlasCrop[pages.Length*perPage+extraCount];
            int count=pages.Length+(extraCount>0?1:0);
            if(!data || data.bytes.Length!=count*4+crops.Length*12) return false;
            using(var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(data.bytes)))
            {
                for(int p=0;p<count;p++)
                {
                    var page=p==pages.Length ? extra : pages[p];
                    int width=reader.ReadUInt16(), height=reader.ReadUInt16();
                    if(!page || page.width!=width || page.height!=height) return false;
                    for(int i=0;i<(p==pages.Length?extraCount:perPage);i++)
                    {
                        int x=reader.ReadUInt16(), y=reader.ReadUInt16();
                        int w=reader.ReadUInt16(), h=reader.ReadUInt16();
                        int left=reader.ReadUInt16(), top=reader.ReadUInt16();
                        if(w==0 || h==0 || x+w>width || y+h>height || left+w>tileW || top+h>tileH) return false;
                        crops[p*perPage+i]=new AtlasCrop {
                            pixels=new Rect(left,top,w,h),
                            uv=new Rect((float)x/width,(float)(height-y-h)/height,(float)w/width,(float)h/height)
                        };
                    }
                }
            }
            result=crops;
            return true;
        }
        // A pass is shared by both residents. Restarting the footstep loop
        // (room, ad, interrupted audio) must not restart the social timer.
        struct GardenGreeting
        {
            double next;
            bool decided;
            public bool Waving { get; private set; }

            public void RestartWalk()
            {
                Waving=false;
                decided=false;
            }

            public void Observe(int pose, bool present, double now, System.Random random)
            {
                // Rearm well away from the insert so audio drift around 128
                // cannot change either resident's gesture in mid-animation.
                if(pose<100) RestartWalk();
                if(pose<128 || decided) return;
                decided=true;
                if(!present || pose>=140) return;
                if(next==0) next=now+random.Next(25,56);
                if(now<next) return;
                Waving=true;
                next=now+random.Next(90,181);
            }
        }

        GardenGreeting greeting;
        readonly System.Random greetingTiming=new System.Random();
        bool quietVisit => !greeting.Waving;
        float[] scoutTrack;
        AudioSource scoutSteps;
        int scoutPaint;
        bool patrolActive;
        double patrolStart;
        float patrolTime;

        void StopScoutSteps()
        {
            if(scoutSteps) scoutSteps.Stop();
            patrolActive=false;
        }

        float ScoutTime()
        {
            if(Event.current.type!=EventType.Repaint) return patrolTime;
            scoutPaint=Time.frameCount;
            if(!scoutSteps)
            {
                scoutSteps=gameObject.AddComponent<AudioSource>();
                scoutSteps.playOnAwake=false;
                scoutSteps.spatialBlend=0;
                scoutSteps.loop=true;
                scoutSteps.volume=.34f;
                scoutSteps.clip=Resources.Load<AudioClip>("MiniGarden/ScoutSteps");
            }
            if(!patrolActive)
            {
                patrolStart=GardenClock;
                greeting.RestartWalk();
                patrolActive=true;
            }
            if(rewardAd!=RewardAd.None)
            {
                StopScoutSteps();
                return patrolTime;
            }
            // The scene must keep moving on devices whose audio is still locked.
            patrolTime=GardenLoopTime(scoutSteps,ref patrolStart,PatrolFrames/30f);
            if(!scoutSteps.isPlaying && AudioReady(scoutSteps.clip) && !AudioListener.pause)
            {
                scoutSteps.time=Mathf.Min(patrolTime,scoutSteps.clip.length-.001f);
                scoutSteps.Play();
            }
            return patrolTime;
        }

        // Tools/atelier_stride.py emits one record per rendered pose. The same
        // world-space contacts drive Blender, the footsteps, shadows and input.
        int ScoutPose(float seconds)
        {
            if(scoutTrack==null)
            {
                var data=Resources.Load<TextAsset>("MiniGarden/ScoutTrack");
                scoutTrack=new float[PatrolFrames*8];
                if(data && data.bytes.Length==scoutTrack.Length*sizeof(float))
                    System.Buffer.BlockCopy(data.bytes,0,scoutTrack,0,scoutTrack.Length*sizeof(float));
                else
                {
                    Debug.LogError("Missing or invalid scout floor track");
                    for(int n=0;n<PatrolFrames;n++)
                    {
                        scoutTrack[n*8]=419;
                        scoutTrack[n*8+1]=1138;
                    }
                }
            }
            return Mathf.FloorToInt(seconds*30f+.0001f)%PatrolFrames;
        }

        private void DrawScout(int pose)
        {
            if(!scoutPages[0])
            {
                LoadCraftPages(scoutPages,"Scout");
                scoutQuiet=Resources.Load<Texture2D>("MiniGarden/ScoutQuiet");
                if(!LoadScoutLayout()) Debug.LogError("Missing or invalid Scout atlas layout");
            }
            int offset=pose*8;
            float x=scoutTrack[offset],foot=scoutTrack[offset+1];
            bool quiet=quietVisit && pose>=128 && pose<168 && scoutQuiet;
            var sheet=quiet ? scoutQuiet : scoutPages[pose/72];
            if(!sheet || scoutCrops==null)
            {
                return;
            }
            for(int j=offset+2;j<=offset+5;j+=3)
                GroundOval(GardenRect(scoutTrack[j]-10,scoutTrack[j+1]-4,20,8),.32f*scoutTrack[j+2]);

            // Same orthographic scale, focal height and elevation as the Cycles camera.
            const float h=5.8f*28.3f, w=h*224f/256;
            var crop=scoutCrops[quiet ? PatrolFrames+pose-128 : pose];
            var r=crop.pixels;
            const float scale=h/256;
            GUI.DrawTextureWithTexCoords(GardenRect(x-w/2+r.x*scale,foot-h*.8398f+r.y*scale,
                r.width*scale,r.height*scale),sheet,crop.uv);
        }

        private void DrawGardenPeople(float t,long now,float scoutTime)
        {
            int hall=Occupied(BaseSite.Command), tower=Occupied(BaseSite.Lookout);
            if(hall>0) DrawKeeper(hall,false);
            if(tower>0) DrawWatch(tower,false);

            int mill=Occupied(BaseSite.Salvage);
            if(mill>0)
                DrawCraft(true,mill==3?610:634,916,125,ProductionAt(BaseSite.Salvage,now).Running,false);
            int scoutFrame=ScoutPose(scoutTime);
            int bed=Occupied(BaseSite.Crops);
            greeting.Observe(scoutFrame,bed>0,GardenClock,greetingTiming);
            if(bed>0)
                DrawCraft(false,bed==3?576:582,1040,121,true,false,scoutFrame);
            int gym=Occupied(BaseSite.Training);
            if(gym>0) DrawPractice(gym,false,now);

            // The patrol is in the foreground at the edge of the training ring.
            if(Occupied(BaseSite.Storage)>0) DrawFreightBram();
            DrawScout(scoutFrame);
            if(Occupied(BaseSite.Post)>0) DrawMail(false,now);
        }
    }
}
