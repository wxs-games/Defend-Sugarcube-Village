using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private Texture2D gardenPlate, gardenHud;
        private float gardenTop, gardenScale;
        private static readonly Color Pine = new Color32(0,79,70,255);
        private static readonly Color Honey = new Color32(255,196,95,255);
        private static readonly Color Bark = new Color32(80,43,28,255);

        // Authored in the 910 x 1728 village illustration. Project both input and art
        // through the same transform so the platform safe area doesn't shift hotspots.
        private Rect GardenRect(float x,float y,float w,float h) =>
            new Rect(x*540/910, gardenTop+y*gardenScale,w*540/910,h*gardenScale);

        private static void GardenBox(Rect rect,Color color,float radius)
        {
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,ImguiSwatch(color),0,radius);
        }

        private static void GardenFrame(Rect r,float radius)
        {
            GardenBox(r,Bark,radius);
            r.xMin+=1.6f; r.yMin+=1.6f; r.xMax-=1.6f; r.yMax-=1.6f;
            GardenBox(r,Honey,radius-1);
            r.xMin+=2; r.yMin+=2; r.xMax-=2; r.yMax-=2;
            GardenBox(r,Pine,radius-3);
        }

        private void GardenIcon(Rect target,float x,float y,float w,float h)
        {
            GUI.DrawTextureWithTexCoords(target,gardenHud,new Rect(x/912,1-(y+h)/368,w/912,h/368));
        }

        private bool GardenTap(Rect r)
        {
            if(!GUI.Button(r,GUIContent.none,GUIStyle.none)) return false;
            PlayUiSound(UiSound.Click);
            returningToTaskGuide=false;
            guidedOperation=NoGuidedOperation;
            return true;
        }

        private void GardenResource(int i,int value,float y)
        {
            float x=30+i*144;
            RoomIcon(new Rect(x,y+10,37,37),i);
            GUI.Label(new Rect(x+39,y+5,92,46),value.ToString(),value>=100000?homeWeaponStatusStyle:buttonStyle);
            Fill(new Rect(x+132,y+14,1.5f,29),new Color32(55,184,141,255));
            if(GardenTap(new Rect(x,y,130,56))) EnterSupply(i==2 ? 2 : 0);
        }

        private void GardenSite(BaseSite site,Rect hit,long now)
        {
            BaseSiteProgress data=GetBaseSite(site);
            if(data.level==0 || data.upgradeAt>0 || (site==builtSite && Time.unscaledTime-builtAt<1.2f))
            {
                string mark=data.level==0 ? "+" : data.upgradeAt>now ? $"{data.upgradeAt-now}秒" :
                    data.upgradeAt>0 ? "验收" : $"Lv.{data.level}";
                float w=data.level==0?39:82;
                Rect badge=new Rect(hit.center.x-w/2,data.level==0 ? hit.yMax-hit.height*.32f-19 : hit.yMax-40,w,38);
                GardenFrame(badge,18);
                GUI.Label(badge,mark,data.level==0?buttonStyle:homeWeaponStatusStyle);
            }
            if(GardenTap(hit)) EnterGardenSite(site);
        }

        private void EnterGardenSite(BaseSite site)
        {
            receiptCount=0;
            var data=GetBaseSite(site);
            if((int)site>=(int)BaseSite.Lookout && data.level>0 && data.upgradeAt==0)
            {
                OpenGardenService(site);
                return;
            }
            selectedBaseSite=site;
            basePage=BasePage.Construction;
        }

        private void GardenStock(BaseSite site,long now)
        {
            bool inbound=dockActive && dockSource==site;
            int count=inbound ? GetBaseSite(site).shipment : SiteStock(site,now);
            if(count<=0) return;
            BaseSite owner=inbound ? BaseSite.Storage : site;
            int level=Occupied(owner);
            if(level==0) return;
            Rect roof=BuildingBounds(owner,level);
            float x=roof.center.x-(owner==BaseSite.Training?75:0);
            float y=roof.y-31;
            int wait=inbound ? DockSecondsLeft() : 0;
            Vector2 p=GardenRect(x,y,0,0).position;
            Rect r=new Rect(p.x-43,p.y-24,86,46);
            GardenFrame(r,23);
            RoomIcon(new Rect(r.x+7,r.y+7,32,32),site==BaseSite.Salvage?0:1);
            GUI.Label(new Rect(r.x+37,r.y+2,43,42),wait>0?$"{wait}秒":$"+{count}",homeWeaponStatusStyle);
            if(!GardenTap(r)) return;
            if(wait>0) EnterGardenSite(BaseSite.Storage);
            else if(inbound) ReceiveParcel(site,p);
            else
            {
                int earned=ClaimSiteStock(site,now);
                if(earned>0) ShowStockPayout(site,p,earned);
            }
        }

        private void GardenAdventure()
        {
            swapResident=null;
            chapterIndex=stageIndex/ChapterSize;
            choosingStage=true;
        }

        bool ShowingVillage => basePage==BasePage.None && !choosingCharacterGrowth && !choosingStage && !showLoadout;

        void DrawVillageBackdrop(Rect viewport,float scale,float safeTop,float safeBottom)
        {
            gardenScale=LayoutWidth/910;
            gardenTop=(safeTop+LayoutHeight-84-safeBottom-1586*gardenScale)*.5f;
            if(Event.current.type!=EventType.Repaint) return;
            if(!gardenPlate) gardenPlate=Resources.Load<Texture2D>("MiniGarden/clearing");
            Vector2 size=PortraitSurface();
            float dx=Mathf.Max(0,(size.x-viewport.width)*.5f/scale);
            float dy=Mathf.Max(0,(size.y-viewport.height)*.5f/scale);
            Rect screen=new Rect(-dx,-dy,LayoutWidth+2*dx,LayoutHeight+2*dy);
            if(!gardenPlate) { Fill(screen,Pine); return; }

            // Extend the table above the path and below the toolbar, keeping
            // the road and sign exactly aligned with the original hotspots.
            const float split=560f;
            float pathStart= gardenTop+gardenScale*split;
            float footer=gardenTop+gardenScale*1586;
            VillageStrip(screen,screen.yMin,pathStart,0,split);
            VillageStrip(screen,pathStart,footer,split,1586);
            VillageStrip(screen,footer,screen.yMax,1586,1728);
        }

        void VillageStrip(Rect screen,float top,float bottom,float from,float to)
        {
            Rect uv=new Rect(0,1-to/1728f,1,(to-from)/1728f);
            if(screen.xMin>=-.01f)
            {
                GUI.DrawTextureWithTexCoords(new Rect(screen.xMin,top,screen.width,bottom-top),gardenPlate,uv);
                return;
            }
            // Keep the sign, the garden road and the building lots in the fixed centre.
            const float rim=80f, edge=rim/LayoutWidth;
            float h=bottom-top;
            GUI.DrawTextureWithTexCoords(new Rect(screen.xMin,top,rim-screen.xMin,h),gardenPlate,new Rect(0,uv.y,edge,uv.height));
            GUI.DrawTextureWithTexCoords(new Rect(rim,top,LayoutWidth-2*rim,h),gardenPlate,new Rect(edge,uv.y,1-2*edge,uv.height));
            GUI.DrawTextureWithTexCoords(new Rect(LayoutWidth-rim,top,rim-screen.xMin,h),gardenPlate,new Rect(1-edge,uv.y,edge,uv.height));
        }

        private void DrawGarden(float safeTop,float safeBottom)
        {
            if(!roomKit) roomKit=Resources.Load<Texture2D>("MiniGarden/roomKit");
            if(!gardenHud) gardenHud=Resources.Load<Texture2D>("MiniGarden/Hud");
            float footer=LayoutHeight-84-safeBottom;

            long now=BaseNow;
            float t=Time.unscaledTime;
            float scoutTime=ScoutTime();
            HandleTaskGesture(safeTop+64,footer);
            if(!dockActive && t-pickupStarted>=HandoffDuration && GetBaseSite(BaseSite.Storage).level>0)
                StartDockBatch(now,System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            if(Event.current.type==EventType.Repaint) { BeginPorterPaint(); DrawGardenPlots(t); DrawGardenPeople(t,now,scoutTime); }
            // Reserve input for floating controls before the larger plots below them.
            NoticeAtmosphere(safeTop+60,footer-safeTop-60);
            NoticeBanner(safeTop);
            GardenStock(BaseSite.Salvage,now);
            GardenStock(BaseSite.Training,now);
            // Follow the character all the way up the path, including the red cap.
            int poseOffset=ScoutPose(scoutTime)*8;
            if(GardenTap(GardenRect(scoutTrack[poseOffset]-50,scoutTrack[poseOffset+1]-134,100,151))) showLoadout=true;
            for(int i=0;i<Lots.Length;i++)
            {
                Rect lot=Lots[i];
                GardenSite((BaseSite)i,GardenRect(lot.x,lot.y,lot.width,lot.height),now);
            }
            GardenIcon(GardenRect(635,1458,107,57),350,230,107,57);
            if(GardenTap(GardenRect(580,1430,220,155))) GardenAdventure();

            GardenFrame(new Rect(14,safeTop+2,512,56),20);
            GardenResource(0,progress.salvage,safeTop+2);
            GardenResource(1,progress.training,safeTop+2);
            GardenResource(2,progress.baseOperations.crystals,safeTop+2);
            GardenIcon(new Rect(465,safeTop+10,44,40),261,153,76,63);
            if(GardenTap(new Rect(455,safeTop+2,69,56))) OpenService();

            GardenIcon(new Rect(0,footer,540,84),1,1,908,140);
            if(GardenTap(new Rect(0,footer,142,84))) { selectedBaseSite=BaseSite.Command; basePage=BasePage.Construction; }
            if(GardenTap(new Rect(142,footer,128,84))) showLoadout=true;
            if(GardenTap(new Rect(270,footer,128,84))) EnterSupply(0);
            if(GardenTap(new Rect(398,footer,142,84))) GardenAdventure();
            DrawLiveTask();
            if (builtSite != BaseSite.Command && t-builtAt is >= .43f and < 3.7f && GetBaseSite(builtSite).level == 1)
            {
                var banner=new Rect(44,footer-72,452,56);
                GardenFrame(banner,19);
                var person=Resident(builtSite);
                GUI.Label(banner,$"{person.Name}加入守卫队 · {person.Trait}",homeWeaponStatusStyle);
            }
            float age=(t-payoutAt)/.75f;
            if(age<1)
            {
                bool sugar=payoutSite==BaseSite.Salvage;
                Vector2 p=Vector2.Lerp(payoutOrigin,new Vector2(sugar?49:193,safeTop+30),age);
                GardenBox(new Rect(p.x-21,p.y-21,42,42),Pine,21);
                RoomIcon(new Rect(p.x-15,p.y-15,30,30),sugar?0:1);
            }
        }
    }
}
