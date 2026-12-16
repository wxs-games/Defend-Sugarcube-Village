using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        enum VillageStory { None, Echo, Rivet }
        VillageStory story;
        Texture2D[] storyPages;
        AtlasCrop[] storyFrames;
        AudioSource storyVoice;
        double storyBegan,storyRequested;
        bool storyRolling;
        int StoryPose => storyRolling ? Mathf.Max(0,(int)((GardenClock-storyBegan)*24+.0001)) : 0;

        void PrepareStoryVoice()
        {
            if(!storyVoice)
            {
                storyVoice=gameObject.AddComponent<AudioSource>();
                storyVoice.playOnAwake=false;
                storyVoice.spatialBlend=0;
                storyVoice.volume=.82f;
            }
            storyVoice.Stop();
        }

        void PlayGardenAnswer()
        {
            PrepareStoryVoice();
            storyVoice.clip=Resources.Load<AudioClip>("MiniGarden/EchoDistant");
            if(AudioReady(storyVoice.clip)) storyVoice.PlayDelayed(.6f);
        }

        void StartStory(VillageStory take)
        {
            if(story!=VillageStory.None || !AutoGarden) return;
            bool echo=take==VillageStory.Echo;
            string key=echo?"EchoMilo":"EchoDuke";
            var pages=new Texture2D[echo?2:3];
            LoadCraftPages(pages,key);
            if(!LoadLayout(key,pages,24,352,352,out var layout))
            {
                Debug.LogError("Invalid story atlas "+key);
                return;
            }
            PrepareRooms();
            PrepareStoryVoice();
            storyVoice.clip=Resources.Load<AudioClip>(echo?"MiniGarden/EchoKnock":"MiniGarden/EchoRivet");
            AudioReady(storyVoice.clip);
            storyPages=pages;
            storyFrames=layout;
            story=take;
            storyRequested=GardenClock;
            storyRolling=false;
            StopScoutSteps();
            StopCraftLoop();
            if(echo)
            {
                progress.heardGardenEcho=true;
                SaveProgress();
            }
        }

        void CloseStory()
        {
            if(story==VillageStory.Rivet && builtSite==BaseSite.Salvage)
                builtAt=Time.unscaledTime-.55f;
            story=VillageStory.None;
            if(storyVoice) { storyVoice.Stop(); storyVoice.clip=null; }
            storyRolling=false;
            storyPages=null;
            storyFrames=null;
        }

        bool AdvanceStory()
        {
            if(story==VillageStory.None) return false;
            if(!storyRolling)
            {
                bool ready=AudioReady(storyVoice.clip);
                if(!ready && GardenClock-storyRequested<.4) return true;
                storyBegan=GardenClock;
                storyRolling=true;
                if(ready) storyVoice.Play();
            }
            if(StoryPose<storyFrames.Length) return true;
            CloseStory();
            return false;
        }

        void DrawStory(float safeTop)
        {
            int i=Mathf.Min(StoryPose,storyFrames.Length-1);
            bool echo=story==VillageStory.Echo, smith=!echo && i<48;
            float mid=LayoutHeight*.48f;
            float height=Mathf.Min(392,LayoutHeight*.44f);
            float foot=mid+height*.38f;
            Fill(new Rect(0,0,540,LayoutHeight),Pine);
            if(echo)
            {
                if(!pathTexture) pathTexture=Resources.Load<Texture2D>("MiniGarden/GardenPath");
                GUI.DrawTexture(new Rect(0,0,540,LayoutHeight),pathTexture,ScaleMode.ScaleAndCrop);
            }
            else
            {
                for(int tile=0;tile<LayoutHeight;tile+=296)
                    GUI.DrawTextureWithTexCoords(new Rect(0,tile,540,296),roomsB,new Rect(.504f,.006f,.49f,.487f));
                float w=height*1.78f;
                GUI.DrawTextureWithTexCoords(new Rect((540-w)/2,mid-height*.56f,w,height*1.13f),
                    roomsA,new Rect(.502f,.503f,.496f,.493f));
            }
            float size=height*(smith?1.08f:.95f);
            float centre=smith?277:270;
            float baseY=foot-size*(smith?.83f:.904f);
            GroundOval(new Rect(centre-size*.25f,foot-12,size*.5f,27),.29f);
            var crop=storyFrames[i];
            var r=crop.pixels;
            float k=size/352;
            GUI.DrawTextureWithTexCoords(new Rect(centre-size*.5f+r.x*k,baseY+r.y*k,r.width*k,r.height*k),
                storyPages[i/24],crop.uv);
            float titleY=mid-height*.55f-46;
            GardenFrame(new Rect(116,titleY,308,55),19);
            GUI.Label(new Rect(120,titleY+3,300,48),echo?"村口小径 · 三声回响":"工匠工坊 · 一枚帽扣",roomLight);
            float y=mid+height*.53f;
            RoomPanel(new Rect(28,y,484,116));
            GUI.Label(new Rect(55,y+13,434,36),smith?SmithCard.Card:ScoutCard.Card,roomHeading);
            GUI.Label(new Rect(55,y+55,434,40),echo?"我敲三下……听，那边也回了三下！":
                smith?"扣子松了。来，我给你敲紧。":"这下跑多快都不会掉了！",roomBody);
            if(echo)
            {
                for(int j=0;j<3;j++)
                {
                    bool lit=(i>=1+j*5 && i<14)||(i>=17+j*5 && i<32)||i>=35+j*5;
                    HudPip(420+j*17,y+31,lit?10:6,lit?Honey:Bark);
                }
            }
            RoomButton(new Rect(394,safeTop+26,116,50),"跳过",Mint,CloseStory);
        }
    }
}
