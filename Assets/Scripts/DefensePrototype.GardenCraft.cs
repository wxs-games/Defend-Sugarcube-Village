using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // One second per compact sheet. Offsets refer to the original 336 x 388 canvas.
        AtlasCrop[] smithCrops, gardenerCrops, replyCrops;
        readonly Texture2D[] smithPages=new Texture2D[4], gardenerPages=new Texture2D[5];
        static void LoadCraftPages(Texture2D[] pages,string role)
        {
            for(int i=0;i<pages.Length;i++)
                pages[i]=Resources.Load<Texture2D>("MiniGarden/"+role+(i==0?"":i.ToString()));
        }
        AudioSource craftLoop;
        AudioClip smithRoomClip, gardenerRoomClip;
        int craftRoomPaint;
        bool craftRoomActive, craftIsSmith;
        double craftRoomStart;

        // AudioSource.time advances in DSP blocks. Drive the poses from the
        // continuous game clock. Allow two 1024-sample blocks at startup.
        static double GardenClock => Time.captureFramerate>0 ? Time.timeAsDouble : Time.unscaledTimeAsDouble;
        static float GardenLoopTime(AudioSource source,ref double start,float duration)
        {
            double now=GardenClock;
            float t=Mathf.Repeat((float)((now-start)%duration),duration);
#if !UNITY_WEBGL || UNITY_EDITOR
            // Mini-game audio adapters can report a frozen playback cursor even
            // while playing. Never let it rewind the WebGL animation clock.
            if(source && source.isPlaying)
            {
                float audio=source.time;
                float drift=Mathf.Repeat(audio-t+duration*.5f,duration)-duration*.5f;
                if(Mathf.Abs(drift)>.055f)
                {
                    // Ease ordinary corrections so the planted foot never goes
                    // backwards. A long interruption needs an immediate seek.
                    float limit=.1f*Mathf.Max(0,Time.unscaledDeltaTime);
                    float correction=Mathf.Abs(drift)>.25f ? drift : Mathf.Clamp(drift,-limit,limit);
                    start-=correction;
                    t=Mathf.Repeat(t+correction,duration);
                }
            }
#endif
            return t;
        }

        void StopCraftLoop()
        {
            if(craftLoop) craftLoop.Stop();
            craftRoomActive=false;
        }

        float CraftRoomTime(bool smith)
        {
            craftRoomPaint=Time.frameCount;
            if(!craftRoomActive || craftIsSmith!=smith)
            {
                StopCraftLoop();
                craftIsSmith=smith;
                craftRoomStart=GardenClock;
                craftRoomActive=true;
                if(!craftLoop)
                {
                    craftLoop=gameObject.AddComponent<AudioSource>();
                    craftLoop.playOnAwake=false;
                    craftLoop.loop=true;
                    craftLoop.spatialBlend=0;
                    craftLoop.volume=.42f;
                }
                if(smith && !smithRoomClip) smithRoomClip=Resources.Load<AudioClip>("MiniGarden/SmithRoom");
                if(!smith && !gardenerRoomClip) gardenerRoomClip=Resources.Load<AudioClip>("MiniGarden/GardenerRoom");
                craftLoop.clip=smith ? smithRoomClip : gardenerRoomClip;
            }
            if(!craftLoop.isPlaying && AudioReady(craftLoop.clip) && !AudioListener.pause)
            {
                craftLoop.time=Mathf.Repeat((float)(GardenClock-craftRoomStart),craftLoop.clip.length);
                craftLoop.Play();
            }
#if UNITY_EDITOR
            if(craftCaptureFrame>=0) return craftCaptureFrame/30f;
#endif
            return GardenLoopTime(craftLoop,ref craftRoomStart,smith ? smithPages.Length : gardenerPages.Length);
        }

        Texture2D gardenerReply;

        void DrawCraft(bool smith,float centre,float foot,float height,bool running,bool inRoom,int scoutFrame=-1,float activationTime=0)
        {
            var pages=smith ? smithPages : gardenerPages;
            if(!pages[0])
            {
                string role=smith?"Smith":"Gardener";
                LoadCraftPages(pages,role);
                if(!LoadLayout(role,pages,30,336,388,out var layout)) Debug.LogError("Invalid layout: "+role);
                if(smith) smithCrops=layout; else gardenerCrops=layout;
            }
            float time=activationTime;
            if(running) time=inRoom ? CraftRoomTime(smith) : Time.unscaledTime;
            else if(inRoom && craftRoomActive) StopCraftLoop();
            int frame=Mathf.FloorToInt(Mathf.Repeat(time,pages.Length)*30f+.0001f)%(pages.Length*30);
            bool reply=false;
            if(!smith && scoutFrame>=0)
            {
                // The two residents use one clock. The 72-frame insert picks up
                // the pour at 102, then rejoins the next lift at 36. On a quiet
                // visit the same interval is used to lower and refill the can.
                if(!gardenerReply)
                {
                    gardenerReply=Resources.Load<Texture2D>("MiniGarden/GardenerReply");
                    if(!LoadLayout("GardenerReply",new[]{gardenerReply},72,208,240,out replyCrops))
                        Debug.LogError("Invalid gardener reply layout");
                }
                int visit=scoutFrame-128;
                reply=!quietVisit && visit>=0 && visit<72 && gardenerReply && replyCrops!=null;
                frame=reply ? visit : (scoutFrame+124+Mathf.Clamp((visit-10)/5,0,12))%150;
            }
            var sheet=reply ? gardenerReply : pages[frame/30];
            var crops=reply?replyCrops:smith?smithCrops:gardenerCrops;
            if(!sheet || crops==null) return;
            var crop=crops[frame];
            float w=height*312f/360;
            // The fixed crop preserves the props and both planted feet through the cycle.
            float left=centre-w*.5f;
            float y=foot-height*.96f;
            GroundOval(GardenRect(left+.078f*w,y+.87f*height,.431f*w,.066f*height),.29f);
            GroundOval(GardenRect(left+(smith?.44f:.537f)*w,y+.921f*height,(smith?.32f:.42f)*w,.05f*height),.32f);
            var r=crop.pixels;
            float sx=w/(reply?208:336), sy=height/(reply?240:388);
            GUI.DrawTextureWithTexCoords(GardenRect(left+r.x*sx,y+r.y*sy,r.width*sx,r.height*sy),sheet,crop.uv);
        }
    }
}
