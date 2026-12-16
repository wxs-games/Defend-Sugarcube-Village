using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private bool showLoadout;
        private Texture2D valley, outpostAtlas, frontSites;
        private BaseSite builtSite;
        private float builtAt = -10, payoutAt = -10;
        private Vector2 payoutOrigin;
        private BaseSite payoutSite;
        private int payoutCount;
        private enum MapPart { Command, Dish, Workshop, Academy, Depot, Equipment, Truck, Lift, Worker }
        // Pixel bounds in the original 1254-square atlas, top-left origin.
        private static readonly Rect[] MapSprites = {
            new Rect(10,53,433,352), new Rect(464,83,342,315), new Rect(839,92,403,300),
            new Rect(12,478,399,315), new Rect(440,476,390,314), new Rect(858,482,386,300),
            new Rect(47,857,335,326), new Rect(442,867,362,311), new Rect(939,879,205,282)
        };

        private void MapSprite(MapPart part, Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            // Front-facing sites share a baseline and the same orientation as the plot edges.
            int tile = (int)part - (int)MapPart.Workshop;
            if (tile >= 0 && tile < 4)
            {
                if (!frontSites) frontSites = Resources.Load<Texture2D>("Outpost/Front");
                if (frontSites)
                {
                    GUI.DrawTextureWithTexCoords(area,frontSites,
                        new Rect((tile%2)*.5f, tile<2 ? .5f : 0, .5f, .5f));
                    return;
                }
            }
            Rect src = MapSprites[(int)part];
            GUI.DrawTextureWithTexCoords(area, outpostAtlas,
                new Rect(src.x/1254, 1-src.yMax/1254, src.width/1254, src.height/1254));
        }

        private static void MapLine(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b-a;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg),Vector3.one) * Matrix4x4.Translate(-a);
            Fill(new Rect(a.x,a.y-width/2,delta.magnitude,width),color);
            GUI.matrix = previous;
        }

        private void DrawMachinery(BaseSite site, Rect r, float time)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (site == BaseSite.Command) DrawDish(r, time);
            float dy = r.height / 135f;
            if (site == BaseSite.Salvage)
            {
                float phase = Mathf.Repeat(time * .48f, 1f);
                float size = Mathf.SmoothStep(0,1,Mathf.Min(phase,1-phase)*7);
                float y = r.y + (95+23*phase)*dy;
                float w = (19+7*phase)*size;
                Fill(new Rect(r.center.x-23,r.y+86*dy,46,11*dy),
                    new Color(1,.81f,.34f,.22f+.18f*Mathf.Sin(time*7)));
                if (w > 4)
                {
                    Fill(new Rect(r.center.x-w/2,y-6*size,w,11*size),Ink);
                    Fill(new Rect(r.center.x-w/2+1,y-5*size,w-2,8*size),Steel);
                    Fill(new Rect(r.center.x-w/2+1,y-5*size,w-2,3*size),Color.white);
                    Fill(new Rect(r.center.x-2,y-5*size,4,8*size),Amber);
                }
            }
            if (site == BaseSite.Training)
            {
                float offset = Mathf.Sin(time*2.4f)*21;
                float span = Mathf.Sqrt(484-offset*offset);
                float y = r.y+(35+offset)*dy;
                Fill(new Rect(r.center.x-span,y-2,span*2,4),new Color(.3f,1,1,.32f));
                Fill(new Rect(r.center.x-span,y-.7f,span*2,1.4f),Mint);
            }
        }

        private void DrawSiteExtensions(BaseSite site, Rect r, int level, float time)
        {
            if (level < 2 || Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < level - 1; i++)
            {
                bool left = i == 0;
                float x = left ? r.x + 30 : r.xMax - 30;
                float y = r.y;
                switch (site)
                {
                    case BaseSite.Command:
                        x += left ? 14 : -14;
                        Vector2 hub = new Vector2(x, y+109);
                        Vector2 foot = new Vector2(x+(left ? 38 : -38), y+170);
                        MapLine(hub,foot,17,Ink);
                        MapLine(hub,foot,11,Steel);
                        Fill(new Rect(x-8,y+107,16,96),Ink);
                        Fill(new Rect(x-5,y+107,10,90),Steel);
                        Fill(new Rect(x-5,y+137,10,5),Amber);
                        MapSprite(MapPart.Dish, new Rect(x-40, y+54, 80, 74));
                        break;
                    case BaseSite.Salvage:
                        x = r.x + 33 + i*24;
                        y -= 15 - i*12;
                        Fill(new Rect(x-10,y,20,84),Ink);
                        Fill(new Rect(x-7,y+3,14,80),Steel);
                        Fill(new Rect(x-5,y+3,4,80),Vibe20.Slate);
                        for (int j=0; j<3; j++) Fill(new Rect(x-7,y+6+j*13,14,5),Amber);
                        Fill(new Rect(x-12,y,24,5),Ink);
                        break;
                    case BaseSite.Training:
                        x = left ? r.x+29 : r.xMax-34;
                        y += 19;
                        Fill(new Rect(x-3,y-8,6,78),Ink);
                        Fill(new Rect(x-1,y-6,2,74),Steel);
                        float flutter = Mathf.Sin(time*3+i)*2;
                        for (int j=0; j<5; j++)
                        {
                            float offset = j*flutter/4;
                            Fill(new Rect(x+2+j*5,y-6+offset,5,20-j*2),Ink);
                            Fill(new Rect(x+2+j*5,y-4+offset,5,16-j*2),Mint);
                        }
                        break;
                    case BaseSite.Storage:
                        x = left ? r.x+14 : r.xMax-14;
                        DrawBox(x, y+104);
                        DrawBox(x+(left ? 22 : -22), y+114);
                        DrawBox(x, y+84);
                        break;
                }
            }
        }

        private void DrawBuiltSite(BaseSite site, MapPart part, Rect r, int level, long now, bool onMap)
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime;
            if (site != BaseSite.Storage && (onMap || site != BaseSite.Command))
                DrawSiteExtensions(site,r,level,t);
            MapSprite(part,r);
            if (site == BaseSite.Storage) DrawSiteExtensions(site,r,level,t);
            if (level == 0 || (!onMap && site == BaseSite.Command)) return;
            bool running = !BaseSiteProduces(site) || ProductionAt(site,now).Running;
            if (running) DrawMachinery(site,r,running ? t : 0);
        }

        private void DrawBaseInterior(float safeTop, float footer)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!valley) valley = Resources.Load<Texture2D>("Outpost/Valley");
            if (!outpostAtlas) outpostAtlas = Resources.Load<Texture2D>("Outpost/Parts");
            // Keep the original terrace, horizon, and lighting of the home map.
            if(!fieldLining) fieldLining=FieldArt("Lining");
            GUI.DrawTexture(new Rect(0,275,540,LayoutHeight-275),fieldLining);
            float edge = basePage == BasePage.Repairs ? 281 : 298;
            GUI.DrawTextureWithTexCoords(new Rect(0,0,540,edge), valley, new Rect(0,1-(77+edge)/810,1,edge/810));
            DrawGroundShadow(new Rect(120,216,300,64));
            float height = Mathf.Clamp(220-safeTop,146,212);
            if (basePage == BasePage.Construction && selectedBaseSite is BaseSite.Storage or BaseSite.Salvage
                && GetBaseSite(selectedBaseSite).level > 0)
                DrawIndustrialRoom(selectedBaseSite == BaseSite.Storage,safeTop);
            else if (basePage == BasePage.Construction)
                DrawGardenHeader(selectedBaseSite,height);
            else if(basePage is BasePage.Tasks or BasePage.Operations or BasePage.Activity)
                DrawGardenHeader(basePage==BasePage.Tasks?BaseSite.Lookout:basePage==BasePage.Activity?BaseSite.Crops:BaseSite.Post,height);
            else if (basePage == BasePage.None || basePage == BasePage.Trials)
                DrawEquipmentGallery(new Rect(270-height*.77f,274-height,height*1.54f,height));
            else
            {
                int sprite = basePage is BasePage.Tasks or BasePage.Achievements ? 1 :
                    basePage is BasePage.Operations or BasePage.Activity ? 0 : 2;
                if (!serviceArt) serviceArt = Resources.Load<Texture2D>("Outpost/Facilities");
                float width = height * (sprite==1 ? .83f : sprite==0 ? 1.26f : 1.36f);
                if (serviceArt) DrawServiceMotion(new Rect(270-width/2,274-height,width,height),sprite,Time.unscaledTime);
            }
            Fill(new Rect(0,edge,540,5),Ink);
            Fill(new Rect(0,edge+5,540,2),Vibe20.Slate);
            Fill(new Rect(32,edge,86,5),Vibe20.Gold);
            Fill(new Rect(0,footer-12,540,LayoutHeight-footer+12),Steel);
            Fill(new Rect(0,footer-12,540,1),Vibe20.Slate);
        }

        private void DrawPlot(BaseSite site, MapPart part, Rect r, long now)
        {
            BaseSiteProgress data = GetBaseSite(site);
            float t = Time.unscaledTime;
            bool vacant = data.level == 0;
            if (vacant)
            {
                float y = r.yMax-68;
                for (int i=0;i<4;i++)
                {
                    Vector2 a = new Vector2(r.center.x+95*Mathf.Cos(i*Mathf.PI/2),y+37*Mathf.Sin(i*Mathf.PI/2));
                    Vector2 b = new Vector2(r.center.x+95*Mathf.Cos((i+1)*Mathf.PI/2),y+37*Mathf.Sin((i+1)*Mathf.PI/2));
                    for(int j=0;j<7;j++)
                        MapLine(Vector2.Lerp(a,b,j/7f),Vector2.Lerp(a,b,(j+.68f)/7f),3,Mint);
                }
                float size = 44+4*Mathf.Sin(t*3);
                Fill(new Rect(r.center.x-size/2,y-size/2,size,size),Ink);
                Fill(new Rect(r.center.x-12,y-3,24,6),Mint);
                Fill(new Rect(r.center.x-3,y-12,6,24),Mint);
            }
            else
            {
                float age = site==builtSite ? t-builtAt : 10;
                if (age<.65f)
                {
                    float reveal = Mathf.SmoothStep(0,1,age/.65f);
                    GUI.BeginGroup(new Rect(r.x,r.yMax-r.height*reveal,r.width,r.height*reveal));
                    MapSprite(part,new Rect(0,-r.height*(1-reveal),r.width,r.height));
                    GUI.EndGroup();
                    Fill(new Rect(r.x,r.yMax-r.height*reveal,r.width,3),Mint);
                }
                else
                {
                    DrawBuiltSite(site, part, r, data.level, now, true);
                }
            }
            if (data.upgradeAt > 0)
            {
                var sign = new Rect(r.center.x-82,site == BaseSite.Storage ? r.y+10 : r.yMax-10,164,34);
                Fill(sign,Ink);
                Fill(new Rect(sign.x,sign.y,3,sign.height),Amber);
                GUI.Label(sign,now>=data.upgradeAt ? "验收升级" : $"施工中 · {data.upgradeAt-now} 秒",homeWeaponStatusStyle);
            }
            Rect hit = new Rect(r.x, vacant ? r.yMax-112 : r.y,r.width,(vacant ? 112 : r.height)+27);
            if (!vacant && site == BaseSite.Storage) hit.yMax = r.yMax;
            if (GUI.Button(hit,GUIContent.none,GUIStyle.none))
            {
                selectedBaseSite = site;
                basePage = BasePage.Construction;
                PlayUiSound(UiSound.Click);
            }
        }

        private void DrawDutyCrew(long now)
        {
            int index = ActiveCrewJob();
            if (index < 0) return;
            var job = progress.baseOperations.jobs[index];
            bool ready = now >= job.readyAt;
            if (!ready && Event.current.type == EventType.Repaint)
            {
                // Reconstruct travel from the saved departure, including time spent off the map.
                double secondsLeft = (job.readyAt * 1000 - System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) / 1000d;
                float elapsed = Mathf.Max(0, BaseJobs[index].Seconds - (float)secondsLeft);
                // Stay on the shoulders of the road, clear of the supply truck and plot signs.
                bool station = job.crewToStation;
                bool left = index == 0 || station;
                float down = Mathf.Clamp01(elapsed / 4.2f);
                float across = Mathf.Clamp01((elapsed - 4.2f) / 1.2f);
                float x = left ? Mathf.Lerp(231, station ? 202 : 181, across) : 307;
                float y = Mathf.Lerp(386, left ? 570 : 546, down);
                float phase = (y - 386 + (left ? 231 - x : 0)) / 168;
                DrawWalker(x, y, left, (left ? across : down) >= 1 ? 1 : Mathf.Repeat(phase, 1));
            }
            string status = ready ? "领取委托" : $"同行 {job.readyAt - now}秒";
            DrawButton(new Rect(26, 537, 138, 48), status, ready ? Mint : Steel, () =>
            {
                guidedOperation = index;
                basePage = BasePage.Operations;
            });
        }

        private Texture2D serviceArt, serviceGround;

        private Material galleryProjection;
        private static readonly int ProjectionPhase = Shader.PropertyToID("_ProjectionPhase");

        private void DrawEquipmentGallery(Rect building, bool rotate = false)
        {
            MapSprite(MapPart.Equipment, building);
            int choice = stageIndex == 0 ? openingWeapon : requestedWeapon;
            if (choosingCharacterGrowth) choice = growthWeapon;
            float reveal = 1;
            if (rotate)
            {
                const float interval = 3.2f;
                float clock = Mathf.Repeat(Time.unscaledTime,interval*3);
                choice = Mathf.FloorToInt(clock/interval);
                float phase = clock-choice*interval;
                reveal = Mathf.SmoothStep(0,1,Mathf.Min(phase,interval-phase)/.36f);
            }
            if (!galleryProjection)
            {
                Shader shader = Resources.Load<Shader>("DefenseUI/GalleryProjection");
                if (shader && shader.isSupported) galleryProjection = new Material(shader);
            }
            Rect display = new Rect(building.x+building.width*.30f,building.y+building.height*.29f,
                building.width*.40f,building.height*.54f);
            DrawUnitDisplay(display,choice,reveal);
        }


        private void DrawFacility(Rect area, int sprite, BasePage page, bool reward = false)
        {
            if (Event.current.type == EventType.Repaint)
            {
                if (page != BasePage.Tasks && !serviceGround)
                    DrawGroundShadow(new Rect(area.x, area.yMax-41, area.width, 39));
                Rect building = new Rect(area.x, area.y, area.width, area.height-17);
                if (sprite < 0) DrawEquipmentGallery(building,true);
                else
                {
                    if (!serviceArt) serviceArt = Resources.Load<Texture2D>("Outpost/Facilities");
                    if (serviceArt && page == BasePage.Tasks) DrawFloatingTower(building,Time.unscaledTime);
                    else if (serviceArt) DrawServiceMotion(building, sprite, Time.unscaledTime);
                }
                if (reward)
                {
                    float x = building.xMax-27;
                    float y = building.y+(page == BasePage.Tasks ? 0 : 25)+2*Mathf.Sin(Time.unscaledTime*4);
                    MapLine(new Vector2(x-7,y-7),new Vector2(x+7,y+7),20,Ink);
                    MapLine(new Vector2(x-6,y-6),new Vector2(x+6,y+6),17,Vibe20.Gold);
                    Fill(new Rect(x-2,y-8,4,10),Ink);
                    Fill(new Rect(x-2,y+4,4,4),Ink);
                }
            }
            if (page == BasePage.Tasks) area.yMin -= 36;
            if (!GUI.Button(area, GUIContent.none, GUIStyle.none)) return;
            PlayUiSound(UiSound.Click);
            returningToTaskGuide = false;
            guidedOperation = NoGuidedOperation;
            if (page == BasePage.Tasks) guidePage = -1;
            if (page == BasePage.Repairs) { OpenService(); return; }
            if (page == BasePage.None) showLoadout = true;
            else basePage = page;
        }

        private Material valleyBreeze;
        private static readonly int BreezeTime = Shader.PropertyToID("_BreezeTime");

        private void DrawValley(Rect area, float time)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!valleyBreeze)
            {
                Shader wind = Resources.Load<Shader>("DefenseUI/ValleyBreeze");
                if (wind && wind.isSupported) valleyBreeze = new Material(wind);
            }
            GUI.DrawTexture(area,valley);
            if (!valleyBreeze) return;
            valleyBreeze.SetFloat(BreezeTime,time);
            DrawWindStrip(area,0,178,540,100);
            DrawWindStrip(area,0,662,66,87);
            DrawWindStrip(area,474,662,66,87);
        }

        private void DrawWindStrip(Rect area,float x,float y,float w,float h)
        {
            Rect target = new Rect(x,area.y+y*area.height/810,w,h*area.height/810);
            Rect uv = new Rect(x/540,1-(y+h)/810,w/540,h/810);
            Graphics.DrawTexture(target,valley,uv,0,0,0,0,valleyBreeze);
        }

        private void DrawOutpost(float safeTop,float footer)
        {
            if (!valley) valley = Resources.Load<Texture2D>("Outpost/Valley");
            if (!outpostAtlas) outpostAtlas = Resources.Load<Texture2D>("Outpost/Parts");
            // Share the system menu row on narrow screens. Reserve the entire row
            // when three full resource slots cannot fit to its left.
            bool compact = menuLeft >= 384 && menuLeft < 534;
            float top = Mathf.Max(64,compact ? Mathf.Max(statusInset+58,safeTop) : safeTop+54);
            float bottom = footer-154;
            long now = BaseNow;
            float time = Time.unscaledTime;
            DrawValley(new Rect(0,top,540,bottom-top),time);
            // Extend the foreground road beneath the two lower service yards.
            GUI.DrawTextureWithTexCoords(new Rect(0,bottom,540,footer-bottom),valley,
                new Rect(0,ForegroundRoadFraction,1,-ForegroundRoadFraction));
            // Keep the apron aligned with the scaled valley and the fixed-height foreground.
            if (!serviceGround) serviceGround = Resources.Load<Texture2D>("Outpost/ServiceGround");
            if (serviceGround && Event.current.type == EventType.Repaint)
            {
                float apron = 90 * (bottom-top)/810f;
                GUI.DrawTextureWithTexCoords(new Rect(0,bottom-apron,540,apron),serviceGround,
                    new Rect(0,154f/244,1,90f/244));
                GUI.DrawTextureWithTexCoords(new Rect(0,bottom,540,154),serviceGround,
                    new Rect(0,0,1,154f/244));
            }
            HandleTaskGesture(top,bottom);
            var matrix = GUI.matrix;
            GUI.matrix = matrix*Matrix4x4.TRS(new Vector3(0,top,0),Quaternion.identity,new Vector3(1,(bottom-top)/810f,1));
            if (!dockActive && time - pickupStarted >= HandoffDuration && GetBaseSite(BaseSite.Storage).level > 0)
                StartDockBatch(now, System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            // Reserve badge input before the adjacent plots, then paint above the map.
            Rect workshop = new Rect(12,367,208,125);
            Rect academy = new Rect(319,360,208,132);
            Rect depot = new Rect(320,524,208,135);
            DrawStockOverlays(workshop,academy,depot,now,time,false);
            TerraceSlice(new Rect(128,330,224,64),0,0,224,64);
            DrawPlot(BaseSite.Command,MapPart.Command,new Rect(75,78,318,257),now);
            bool taskReady = DailyTaskReady || (CurrentBaseTask() is BaseAchievement task && BaseAchievementReady(task.Id));
            DrawFacility(new Rect(374,154,151,192),1,BasePage.Tasks,taskReady);
            DrawStaff(StaffRole.Radio,53,338,39,4,time+1.2f,3.1f,2.6f);
            DrawStaff(StaffRole.Inspector,337,338,38,2,time+3.4f,2.1f,3.7f);
            DrawPlot(BaseSite.Salvage,MapPart.Workshop,workshop,now);
            DrawPlot(BaseSite.Training,MapPart.Academy,academy,now);
            DrawPlot(BaseSite.Storage,MapPart.Depot,depot,now);
            DrawFacility(new Rect(28,682,144,119),2,BasePage.Repairs);
            DrawServiceMarker();
            DrawLoadingDock(time);
            DrawSupplyTruck(time, (footer-top)*810f/(bottom-top));
            DrawCourier(time);
            DrawDutyCrew(now);
            DrawStockOverlays(workshop,academy,depot,now,time,true);
            GUI.matrix = matrix;
            DrawPanelSkin(new Rect(0,0,540,top),hudPanelSkin);
            float currencyStart = compact ? Mathf.Clamp((menuLeft-372)*.5f,6,22) : 158;
            if (!compact) GUI.Label(new Rect(14,top-54,156,50),"边界基地",homeStageTitleStyle);
            DrawCurrency(0,currencyStart,top,"烬钢",progress.salvage);
            DrawCurrency(1,currencyStart,top,"战术芯片",progress.training);
            DrawCurrency(2,currencyStart,top,"辉晶",progress.baseOperations.crystals);
            if (GUI.Button(new Rect(currencyStart+246,top-53,128,51),GUIContent.none,GUIStyle.none)) EnterSupply(2);
            DrawCourier(top,time);
            BaseProgress data = progress.baseOperations;
            bool claimable = data.supplyClaimDay != SupplyDay || FreeSupplyReady;
            foreach (BaseJobProgress job in data.jobs)
                claimable |= job.readyAt > 0 && now >= job.readyAt;
            DrawFacility(new Rect(43,bottom-6,211,154),0,BasePage.Operations,claimable);
            DrawStaff(StaffRole.Marshal,173,bottom+98,43,2,time+.5f,1.65f,2.1f);
            DrawFacility(new Rect(375,bottom+12,161,132),-1,BasePage.None);
            DrawPanelSkin(new Rect(0,footer-4,540,1174-footer),hudPanelSkin);
            DrawButton(new Rect(16,footer,162,80),$"第 {stageIndex+1} 关",Steel,()=>{
                chapterIndex=stageIndex/ChapterSize;
                choosingStage=true;
            });
            string start = retryStageFromBase==stageIndex ? $"重试第 {stageIndex+1} 关" : "开始战斗";
#if UNITY_EDITOR
            if (battleCaptureArmed && stageIndex==TraceStage) start="开始战斗 · 录制首波";
#endif
            DrawPrimaryAction(new Rect(189,footer,335,80),start,StartBattleFromBase);
            DrawLiveTask();
            if(time-payoutAt<.85f)
            {
                Vector2 position = Vector2.Lerp(new Vector2(payoutOrigin.x,top+payoutOrigin.y*(bottom-top)/810f),new Vector2(payoutSite==BaseSite.Salvage?199:323,top-28),(time-payoutAt)/.85f);
                DrawStockBadge(new Rect(position.x-52,position.y-25,104,50),payoutSite,payoutCount,1);
            }
        }
    }
}
