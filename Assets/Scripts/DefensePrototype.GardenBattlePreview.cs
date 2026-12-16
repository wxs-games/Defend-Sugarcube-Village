#if UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.IO;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        public IEnumerator CaptureVillageNames()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            const string folder="Library/VillageNames/";
            Directory.CreateDirectory(folder);
            string log=folder+"check.txt";
            File.WriteAllText(log,"Manual preview copy, 24 fps\n");
            var saved=progress;
            var old=(basePage,selectedBaseSite,stageIndex,chapterIndex,choosingStage,swapResident,wasOnBaseMap);
            var flags=(dockActive,receiptCount,returningToTaskGuide,roomProbe,greeting);
            var settings=(Time.captureFramerate,Application.runInBackground);
            var end=new WaitForEndOfFrame();
            Texture2D frame=null;
            void Check(bool ok,string info)
            {
                File.AppendAllText(log,(ok?"OK ":"FAIL ")+info+"\n");
                if(!ok) throw new System.InvalidOperationException(info);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=24;
                Application.runInBackground=true;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                dockActive=returningToTaskGuide=roomProbe=false;
                receiptCount=0;
                progress.clearedStages=stageIndex=chapterIndex=progress.companionMask=0;
                foreach(var site in JoinOrder)
                {
                    var lot=GetBaseSite(site);
                    lot.level=site==BaseSite.Command?2:0;
                    lot.upgradeAt=0;
                }
                GardenAdventure();
                yield return end;
                Check(Screen.width==1080 && Screen.height==2340 && SelectedResidents()==0,"Solo opening");
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                foreach(var site in JoinOrder)
                {
                    var person=Resident(site);
                    Check(person.Name.Length<=3 && person.Title.Length<=4,person.Card);
                }
                for(int i=0;i<576;i++)
                {
                    if(i==72)
                    {
                        stageIndex=progress.clearedStages=1;
                        GetBaseSite(BaseSite.Salvage).level=1;
                        Check(SelectedResidents()==ResidentBit(BaseSite.Salvage),"First partner, six locked");
                    }
                    if(i>=120 && i<456 && (i-120)%48==0)
                    {
                        choosingStage=false;
                        selectedBaseSite=JoinOrder[(i-120)/48];
                        basePage=BasePage.Construction;
                        progress.clearedStages=14;
                        GetBaseSite(selectedBaseSite).level=2;
                        Check(Joined(selectedBaseSite),Resident(selectedBaseSite).Card);
                    }
                    if(i==456)
                    {
                        basePage=BasePage.None;
                        stageIndex=14;
                        GardenAdventure();
                        int expected=ResidentBit(BaseSite.Salvage)|ResidentBit(BaseSite.Storage)|
                            ResidentBit(BaseSite.Crops)|ResidentBit(BaseSite.Training);
                        Check(CompanionSlots==4 && SelectedResidents()==expected,"Full squad");
                    }
                    if(i==504 || i==524 || i==544)
                    {
                        int slot=(i-504)/20;
                        ChooseResident(JoinOrder[slot]);
                        ChooseResident(JoinOrder[slot+4]);
                        Check((SelectedResidents()&ResidentBit(JoinOrder[slot+4]))!=0,"Swap "+Resident(JoinOrder[slot+4]).Name);
                    }
                    yield return end;
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    File.WriteAllBytes(folder+i.ToString("D3")+".jpg",frame.EncodeToJPG(95));
                }
            }
            finally
            {
                StopCraftLoop();
                (Time.captureFramerate,Application.runInBackground)=settings;
                (basePage,selectedBaseSite,stageIndex,chapterIndex,choosingStage,swapResident,wasOnBaseMap)=old;
                (dockActive,receiptCount,returningToTaskGuide,roomProbe,greeting)=flags;
                progress=saved;
                if(frame) Destroy(frame);
                filmingGarden=false;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureBlooms()=>CaptureGardenCombat(false);
        public IEnumerator CaptureTurns()=>CaptureGardenCombat(true);

        System.Text.StringBuilder cueTrace;
        int soundFrame;
        void TraceSound(AudioClip clip,float gain)
        {
            if(cueTrace!=null) cueTrace.AppendLine(soundFrame+" "+clip.name+" "+Mathf.RoundToInt(1000*gain));
        }

        public IEnumerator CaptureGardenSound()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="D:/GardenStride-DOUYIN/GardenSound/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Village, battle and urgency. Controlled first wave and integrity.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                progress.heardGardenEcho=true;
                progress.clearedStages=15;
                foreach(var site in JoinOrder) GetBaseSite(site).level=1;
                yield return end;
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                Check(Screen.width==1080 && Screen.height==2340 && preparationLoop && battleLoop && lowIntegrityClip,"Portrait and music");
                Check(System.Array.TrueForAll(hulls,c=>c) && scatter && rustle && stomp && bough && bindWood && snapWood && chitter && scramble && System.Array.TrueForAll(uiSoundClips,c=>c),"Foley and UI");
                musicSource.time=0;
                cueTrace=new System.Text.StringBuilder();
                using(var mix=File.Create(path+"mix.f32"))
                for(int i=0;i<600;i++)
                {
                    soundFrame=i;
                    if(i==150)
                    {
                        PlayUiSound(UiSound.Click);
                        StartBattleFromBase();
                        gardenDraftDelay=60;
                        spawnDelay=.05f;
                    }
                    if(i==300) integrity=MaxIntegrity*.26f;
                    if(i==465) integrity=MaxIntegrity*.8f;
                    yield return end;
                    if(i==90) Check(musicSource.clip==preparationLoop && musicSource.isPlaying,"Village");
                    if(i==240) Check(musicSource.clip==battleLoop && musicSource.isPlaying && lowIntegrityAudio.isPlaying && lowIntegrityMix==0,"Battle");
                    if(i==425) Check(lowIntegrityMix>.98f,"Tension fade in");
                    if(i==589) Check(lowIntegrityMix<.02f,"Recovered");
                    cueTrace.AppendLine(i+" mix "+Mathf.RoundToInt(musicSource.volume*1000)+" "+Mathf.RoundToInt(lowIntegrityAudio.volume*1000));
                    CaptureRoomFrame(frame,mix,path,i,93);
                }
            }
            finally
            {
                if(cueTrace!=null) File.WriteAllText(path+"events.txt",cueTrace.ToString());
                cueTrace=null;
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureGardenBriar()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="D:/GardenStride-DOUYIN/GardenBriar/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Briar ranks 1,3,5. Controlled spawns, durability and cooldown.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                progress.heardGardenEcho=true;
                progress.clearedStages=15;
                foreach(var site in JoinOrder) GetBaseSite(site).level=0;
                StartBattleFromBase();
                spawnDelay=gardenDraftDelay=60;
                yield return end;
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                Check(Screen.width==1080 && Screen.height==2340 && scoutReady,"Portrait and stance");
                int grips=0;
                using(var mix=File.Create(path+"mix.f32"))
                for(int i=0;i<360;i++)
                {
                    int part=i/120;
                    if(i%120==0)
                    {
                        for(int j=-2;j<=2;j++)
                        {
                            SpawnEnemy(j%2==0?EnemyType.Heavy:EnemyType.Grunt,
                                new Vector2(.85f*j,2.4f+.12f*Mathf.Abs(j)-transform.InverseTransformPoint(spawnBand.position).y));
                            var testBug=enemies[enemies.Count-1];
                            testBug.Health=testBug.MaxHealth= j==0 ? 210 : 86;
                        }
                        gardenRanks[(int)Bloom.Vine]=part*2+1;
                        bloomWait[(int)Bloom.Vine]=.72f;
                    }
                    yield return end;
                    if(i%120==36)
                    {
                        int vines=0;
                        foreach(var b in blossoms) if(b.kind==Bloom.Vine) vines++;
                        Check(pathShown && briarSheet && vines>0,"Rank "+(part*2+1)+" sprouts "+vines);
                    }
                    foreach(var e in enemies) if(e.BriarTime>0 && e.IceTime>0) grips++;
                    CaptureRoomFrame(frame,mix,path,i,95);
                }
                Check(grips>0,"Bound enemy frames "+grips);
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureDepthStudy()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="Library/DepthBattle/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Stage 5. Same controlled formations, natural auto aim. Flat then depth.\n");
            var saved=progress;
            var originalRandom=Random.state;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                progress.heardGardenEcho=true;
                progress.clearedStages=4;
                progress.companionMask=ResidentBit(BaseSite.Salvage)|ResidentBit(BaseSite.Storage);
                foreach(var site in JoinOrder) GetBaseSite(site).level=1;
                for(int id=0;id<7;id++)
                {
                    var art=depthPages[id]??=new WatchPage(id,true);
                    Check(art.frames!=null && art.frames.Length==130,"Depth page "+id);
                }
                yield return end;
                recording=AudioRenderer.Start();
                Check(recording && Screen.width==1080 && Screen.height==2340,"Portrait audio "+AudioSettings.outputSampleRate);
                using(var mix=File.Create(path+"mix.f32"))
                for(int pass=0;pass<2;pass++)
                {
                    compareFlatField=pass==0;
                    state=RunState.Ready;
                    stageIndex=4;chapterIndex=0;
                    Random.InitState(12845);
                    gustTime=0;
                    StartBattleFromBase();
                    spawnDelay=gardenDraftDelay=60;
                    int contacts=0,poses=0,releases=0;
                    for(int i=0;i<450;i++)
                    {
                        if(i==8 || i==98 || i==190 || i==286 || i==365)
                        {
                            float band=transform.InverseTransformPoint(spawnBand.position).y;
                            for(int j=-2;j<=2;j++)
                            {
                                float x=j*1.12f;
                                float y=(i==8?3.8f:i==190?2.6f:5.35f)+.46f*Mathf.Abs(j);
                                SpawnEnemy(j==0?EnemyType.Heavy:Mathf.Abs(j)==2?EnemyType.Runner:EnemyType.Grunt,new Vector2(x,y-band));
                                if(Mathf.Abs(enemies[enemies.Count-1].Position.x-x)>.01f) contacts++;
                            }
                        }
                        if(state==RunState.Choosing) PickGardenSkill(GardenPlan());
                        yield return end;
                        if(i==1) Check(pathShown && battlefieldArt.enabled && !battlefieldArt.forceRenderingOff && battlefieldArt.isVisible && bankDepth==(pass==1) && depthThrow==bankDepth &&
                            Mathf.Abs(livingPlate.GetFloat("_Taper")-(bankDepth?GardenTaper:0))<.001f &&
                            deployedResidents==progress.companionMask,"Angle and party "+pass);
                        foreach(var e in enemies)
                        {
                            var range=FreeLane(e,e.Position.y,out float fit);
                            if(e.Position.x<range.x-.002f || e.Position.x>range.y+.002f || fit<=0)
                                Check(false,"Contact "+pass+" frame "+i);
                            poses++;
                        }
                        foreach(var shot in blossoms)
                            if(shot.kind==Bloom.Seed && shot.age==0)
                            {
                                if((shot.start-ReleasePoint()).sqrMagnitude>.000001f) Check(false,"Palm");
                                releases++;
                            }
                        CaptureRoomFrame(frame,mix,path,pass*450+i,94);
                    }
                    Check(poses>0 && contacts>0 && releases>0,$"Pass {pass} positions {poses} edge redirects {contacts} palm releases {releases}");
                }
            }
            finally
            {
                compareFlatField=false;
                Random.state=originalRandom;
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureGardenStance()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="D:/GardenStride-DOUYIN/Stance/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Stance, idle and throws. Controlled spawns. Natural targeting.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=60;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                progress.heardGardenEcho=true;
                progress.clearedStages=15;
                foreach(var site in JoinOrder) GetBaseSite(site).level=1;
                StartBattleFromBase();
                spawnDelay=gardenDraftDelay=60;
                yield return end;
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                Check(Screen.width==1080 && Screen.height==2340 && scoutReady,"Portrait and stance");
                int rests=0,left=0,right=0;
                int[] holds=new int[2];
                bool turn=false;
                using(var mix=File.Create(path+"mix.f32"))
                for(int i=0;i<840;i++)
                {
                    if(i==150 || i==365 || i==556)
                    {
                        float x=i==365?2.04f:-2.04f;
                        SpawnEnemy(EnemyType.Critter,new Vector2(x,2.16f-transform.InverseTransformPoint(spawnBand.position).y));
                    }
                    if(i==601) spawnDelay=.04f;
                    yield return end;
                    if(state!=RunState.Fighting) Check(false,"Unexpected state "+state);
                    if(readyTime>0)
                    {
                        holds[throwLeft?1:0]|=1<<(Mathf.FloorToInt(readyTime*12)%24);
                        rests++;
                    }
                    if(turningThrow && !turn)
                        File.AppendAllText(log,$"Pivot {i}, left {throwLeft}\n");
                    turn=turningThrow;
                    foreach(var shot in blossoms)
                        if(shot.kind==Bloom.Seed && shot.age==0)
                        {
                            if((shot.start-ReleasePoint()).sqrMagnitude>.000001f) Check(false,"Palm");
                            if(throwLeft) left++; else right++;
                        }
                    CaptureRoomFrame(frame,mix,path,i,95);
                }
                Check(holds[0]==0xffffff && holds[1]==0xffffff,"Both idle cycles "+rests);
                Check(left>0 && right>0,$"Palm releases left {left} right {right}");
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureGardenTerrain()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="D:/GardenStride-DOUYIN/Terrain/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Six chapter contour tests. Four recovery states. Controlled edge spawns.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                Check(Screen.width==1080 && Screen.height==2340,"Portrait");
                progress.heardGardenEcho=true;
                int contacts=0,poses=0;
                using(var mix=File.Create(path+"mix.f32"))
                for(int pass=0;pass<9;pass++)
                {
                    state=RunState.Ready;
                    int tier=pass<4?pass:(pass-4)%4;
                    chapterIndex=Mathf.Max(0,pass-3);
                    stageIndex=chapterIndex*ChapterSize;
                    progress.clearedStages=stageIndex+(tier==3?5:tier==2?3:tier);
                    for(int j=0;j<JoinOrder.Length;j++)
                        GetBaseSite(JoinOrder[j]).level=tier==3 || (tier==2 && j==0)?1:0;
                    StartBattleFromBase();
                    gardenDraftDelay=spawnDelay=60;
                    Check(recovery==tier && pathShown && livingPlate && battlefieldArt.sharedMaterial==livingPlate &&
                          battlefieldArt.sprite==gardenPaths[chapterIndex],"Plate "+chapterIndex+" restoration "+tier);
                    float wind=gustTime;
                    for(int i=0;i<120;i++)
                    {
                        if(i==0 || i==43 || i==79)
                        {
                            float band=transform.InverseTransformPoint(spawnBand.position).y;
                            for(int j=0;j<4;j++)
                            {
                                float x=(j%2==0?-1:1)*(j<2?3.3f:2.36f);
                                float y=(j<2?5.87f:6.69f)-(i==43?2.4f:0);
                                SpawnEnemy(j>=2?EnemyType.Critter:i==43?EnemyType.Heavy:EnemyType.Runner,new Vector2(x,y-band));
                                var last=enemies[enemies.Count-1];
                                if(Mathf.Abs(last.Position.x)<Mathf.Abs(x)-.04f) contacts++;
                            }
                        }
                        if(i==80) spawnDelay=.02f;
                        yield return end;
                        if(state!=RunState.Fighting) Check(false,"Unexpected "+state);
                        foreach(var e in enemies)
                        {
                            Vector2 range=FreeLane(e,e.Position.y,out float fit);
                            if(e.Position.x<range.x-.001f || e.Position.x>range.y+.001f || fit<=0)
                                Check(false,"Out of contour "+e.Type);
                            poses++;
                        }
                        CaptureRoomFrame(frame,mix,path,pass*120+i,93);
                    }
                    Check(gustTime-wind>3.8f,"Wind active "+chapterIndex);
                }
                Check(contacts>=54,"Redirected edge spawns "+contacts);
                Check(poses>1000,"Positions checked "+poses);
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureFinales()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="Library/GaitFilm/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Six chapter leaders. Early spawn and two escorts, rank 4, gear 1, no party or cards.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                progress.clearedStages=29;
                foreach(var site in JoinOrder) GetBaseSite(site).level=0;
                progress.heardGardenEcho=true;
                progress.characterRanks[0]=3;
                progress.equipmentRanks[0]=1;
                Check(Screen.width==1080 && Screen.height==2340,"Portrait");
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                using(var mix=File.Create(path+"mix.f32"))
                for(int pass=0;pass<6;pass++)
                {
                    state=RunState.Ready;
                    stageIndex=(pass+1)*ChapterSize-1;
                    chapterIndex=pass;
                    StartBattleFromBase();
                    gardenDraftDelay=spawnDelay=60;
                    SpawnStageBoss();
                    bossSpawned=true;
                    var boss=finaleLeader;
                    boss.Position=SolidContact(boss,new Vector2(0,3.4f));
                    float band=transform.InverseTransformPoint(spawnBand.position).y;
                    int observed=0,poses=0;
                    for(int i=0;i<180;i++)
                    {
                        if(i==58)
                            for(int side=-1;side<=1;side+=2)
                                SpawnEnemy(EnemyType.Heavy,new Vector2(side*1.54f,boss.Position.y+.22f-band));
                        yield return end;
                        if(i==2) Check(bankDepth && depthThrow && battlefieldArt.isVisible && pathShown && gardenPaths[pass]==battlefieldArt.sprite,"Chapter "+(pass+1));
                        foreach(var e in enemies)
                        {
                            var range=FreeLane(e,e.Position.y,out float fit);
                            if(e.Position.x<range.x-.003f || e.Position.x>range.y+.003f || fit<=0)Check(false,"Edge "+pass+" frame "+i);
                            var matrix=e.GardenBug.transform.localToWorldMatrix;
                            var x=matrix.MultiplyVector(Vector3.right);
                            var y=matrix.MultiplyVector(Vector3.up);
                            if(Mathf.Abs(x.magnitude-y.magnitude)>.001f || Mathf.Abs(Vector3.Dot(x.normalized,y.normalized))>.001f)
                                Check(false,$"Distortion {e.BugKind} frame {i}");
                            poses++;
                        }
                        if(trickCount>0 && (int)currentTrick==pass) observed++;
                        CaptureRoomFrame(frame,mix,path,pass*180+i,93);
                    }
                    Check(observed>0,$"Stage {stageIndex+1} {currentTrick} frames {observed} positions {poses} impacts {volleyHits} sap {sapGain:F1}");
                }
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        // The original 30-rig catalogue includes pre-finale Boss and Stormhorn.
        // Keep that asset audit separate from the six live encounter takes.
        bool catalogueTrails;
        public IEnumerator CaptureGardenTrails()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="D:/GardenStride-DOUYIN/Combat/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Stages 10,15,20,25,29. Controlled packs. Draft deferred.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                catalogueTrails=true;
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                progress.clearedStages=29;
                foreach(var site in JoinOrder) GetBaseSite(site).level=0;
                int[] stages={9,14,19,24,28};
                // Negative entries select a common species, non-negative are the reinforcement table.
                int[][] packs={
                    new[]{0,2,4,1,3,5,6},
                    new[]{7,8,9,10,11,2},
                    new[]{12,13,14,15,16,9},
                    new[]{-1,-2,-3,-5,-9,-10},
                    new[]{-11,-7,-8,13,11,7}
                };
                var masks=new int[TrailCount];
                int carrierSteps=0;
                Check(Screen.width==1080 && Screen.height==2340 && AudioSettings.speakerMode==AudioSpeakerMode.Stereo,"Portrait stereo");
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                using(var mix=File.Create(path+"mix.f32"))
                for(int pass=0;pass<5;pass++)
                {
                    state=RunState.Ready;
                    stageIndex=stages[pass];
                    chapterIndex=stageIndex/ChapterSize;
                    StartBattleFromBase();
                    gardenDraftDelay=spawnDelay=60;
                    var pack=packs[pass];
                    for(int i=0;i<240;i++)
                    {
                        if(i==0 || i==58)
                        {
                            int first=i==0?0:3,last=i==0?3:pack.Length;
                            for(int j=first;j<last;j++)
                            {
                                int key=pack[j];
                                var variant=key<0?null:HordeReinforcements[key];
                                var species=variant==null?(EnemyType)(-1-key):variant.Species;
                                float x=4.1f*((j-first)/(float)(last-first-1)-.5f);
                                float y=(i==0?2.6f:3.43f)+.37f*(j%2);
                                SpawnEnemyWithVariant(species,new Vector2(x,y-transform.InverseTransformPoint(spawnBand.position).y),variant);
                            }
                        }
                        if(i==108)
                        {
                            SpawnStageBoss();
                            var boss=enemies[enemies.Count-1];
                            boss.Position.y=3.36f;
                            spawnDelay=1.42f;
                            Check(pathShown && battlefieldArt.sprite==gardenPaths[chapterIndex] && blastWallFace.sprite==pathWall &&
                                  battlefieldArt.sharedMaterial==livingPlate && blastWallFace.sharedMaterial==gardenMaterial,
                                  "Garden plate "+battlefieldArt.sprite.name+" and rail");
                            Check(boss.BugKind>=4,"Stage "+(1+stageIndex)+" boss "+(boss.Variant?.ArtKey??boss.Type.ToString()));
                        }
                        yield return end;
                        if(state!=RunState.Fighting) Check(false,"Unexpected "+state);
                        foreach(var e in enemies)
                        {
                            if(!e.GardenBug || !e.GardenBug.enabled || e.BugKind<4 || !e.Body.forceRenderingOff ||
                               e.GroundShadow.forceRenderingOff!=(e.Type!=EnemyType.Moonwing)) Check(false,"Binding "+e.Type);
                            if(e.Position.y<4.6f && e.BugKind-4<masks.Length) masks[e.BugKind-4]|=1<<e.BugFrame;
                            if(e.Type==EnemyType.BuildCarrier && e.Position.y<4.6f && e.Position.y<e.BugOrigin.y-.001f &&
                               Mathf.Abs(e.Position.x-e.BugOrigin.x)<.001f)
                                carrierSteps|=1<<e.BugFrame;
                        }
                        CaptureRoomFrame(frame,mix,path,240*pass+i,92);
                    }
                }
                Check(carrierSteps==0xffff,"Carrier straight travel poses "+carrierSteps.ToString("X"));
                for(int k=0;k<masks.Length;k++)
                {
                    int used=0;
                    for(int j=0;j<24;j++) if((masks[k]&(1<<j))!=0) used++;
                    Check(used>=10,"Take "+k+" poses "+used);
                }
            }
            finally
            {
                catalogueTrails=false;
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureGardenStride()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="Library/GardenStride/Combat/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Stage 2 test copy. Isolated boss, slow and freeze, then the four movement types. Draft deferred.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                progress.clearedStages=stageIndex=1;
                foreach(var site in JoinOrder) GetBaseSite(site).level=0;
                StartBattleFromBase();
                gardenDraftDelay=spawnDelay=60;
                yield return end;
                Check(pathShown && Screen.width==1080 && Screen.height==2340 && AudioSettings.speakerMode==AudioSpeakerMode.Stereo,"Portrait stereo");
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                int[] frames=new int[4];
                float frozenPhase=0, frozenY=0;
                Enemy leader=null;
                using(var mix=File.Create(path+"mix.f32"))
                for(int i=0;i<450;i++)
                {
                    if(i==0)
                    {
                        SpawnStageBoss();
                        leader=enemies[enemies.Count-1];
                        leader.Position.y=2.85f;
                    }
                    if(i==54) leader.SlowTime=1.05f;
                    if(i==94)
                    {
                        frozenPhase=leader.BugPhase;
                        frozenY=leader.Position.y;
                        leader.IceTime=.38f;
                    }
                    if(i==104) Check(leader.BugPhase==frozenPhase && leader.Position.y==frozenY && leader.Health>0,"Freeze holds feet and ground");
                    if(i==130) Check(leader.BugPhase!=frozenPhase,"Resumes");
                    if(i==173 || i==239 || i==313)
                    {
                        float y=3.85f-transform.InverseTransformPoint(spawnBand.position).y;
                        SpawnEnemy(EnemyType.Heavy,new Vector2(-1.65f,y));
                        SpawnEnemy(EnemyType.Moonwing,new Vector2(1.65f,y-.18f));
                        SpawnEnemy(EnemyType.Runner,new Vector2(-.64f,y+.54f));
                        SpawnEnemy(EnemyType.Critter,new Vector2(.72f,y+.32f));
                    }
                    if(i==303) spawnDelay=.05f;
                    yield return end;
                    if(state!=RunState.Fighting) Check(false,"Unexpected "+state);
                    foreach(var e in enemies)
                    {
                        if(!e.GardenBug || !e.GardenBug.enabled) continue;
                        if(e.GroundShadow.forceRenderingOff!=(e.BugKind!=3)) Check(false,"Shadow mismatch");
                        frames[e.BugKind]|=1<<e.BugFrame;
                    }
                    if(i<175 && i%10==0) File.AppendAllText(log,$"Frame {i} y {leader.Position.y:F4} phase {leader.BugPhase:F4}\n");
                    CaptureRoomFrame(frame,mix,path,i,94);
                }
                for(int k=0;k<4;k++)
                {
                    int used=0;
                    for(int j=0;j<32;j++) if((frames[k]&(1<<j))!=0) used++;
                    Check(used>=10,"Take "+k+" poses "+used);
                }
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureVillageWatch()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="Library/CrewMotion/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Manual preview clone. Stage 15, two squads, normal spawns and cooldowns. Auto pick using GardenPlan.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                progress.clearedStages=14;
                stageIndex=14;
                chapterIndex=2;
                progress.heardGardenEcho=true;
                progress.characterRanks[0]=7;
                progress.equipmentRanks[0]=1;
                foreach(var site in JoinOrder)
                {
                    GetBaseSite(site).level=2;
                    GetBaseSite(site).upgradeAt=0;
                }
                foreach(var id in new[]{7,0,1,2,3,4,5,6})
                {
                    var art=watchPages[id]??=new WatchPage(id);
                    Check(art.frames!=null,"Loaded "+id);
                }
                yield return end;
                Check(Screen.width==1080 && Screen.height==2340 && AudioSettings.speakerMode==AudioSpeakerMode.Stereo,"Portrait stereo");
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                int seen=0,hits=0,specials=0,sounds=0,actions=0;
                using(var mix=File.Create(path+"mix.f32"))
                for(int pass=0;pass<2;pass++)
                {
                    progress.companionMask=0;
                    for(int j=0;j<4;j++) progress.companionMask|=ResidentBit(JoinOrder[j+3*pass]);
                    GardenAdventure();
                    for(int i=0;i<600;i++)
                    {
                        if(i==60)
                        {
                            choosingStage=false;
                            StartBattleFromBase();
                            Check(deployedResidents==progress.companionMask,"Squad "+pass+" mask "+deployedResidents);
                        }
                        if(i>=60 && state==RunState.Choosing) PickGardenSkill(GardenPlan());
                        yield return end;
                        if(i>=60)
                        {
                            if((crewSkills&~specials)!=0 || (crewHits&~hits)!=0)
                                File.AppendAllText(log,$"Frame {pass*600+i} normal={crewHits} special={crewSkills} clock={guardClock:F2} kills={kills} HP={integrity:F1}\n");
                            seen|=castSeen;
                            if((actionSeen&~actions)!=0) File.AppendAllText(log,$"Frame {pass*600+i} actions={actionSeen}\n");
                            actions|=actionSeen;
                            hits|=crewHits;
                            specials|=crewSkills;
                            sounds|=crewCues;
                        }
                        CaptureRoomFrame(frame,mix,path,600*pass+i,94);
                    }
                    foreach(var site in JoinOrder)
                        if(Deployed(site)) File.AppendAllText(log,$"{site} damage={crewTotals[(int)site]:F1}\n");
                    File.AppendAllText(log,$"Pass {pass} state={state} kills={kills} wave={Wave}\n");
                    state=RunState.Ready;
                    if(pass==0) ReturnToBase();
                }
                Check(seen==127,"All poses "+seen);
                Check(actions==16383,"All action releases "+actions);
                Check(hits==127,"All attacks hit "+hits);
                Check(specials==127,"All skills resolved "+specials);
                Check(sounds==16383,"All cues played "+sounds);
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureVillageMuster()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="Library/VillageMuster/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Manual preview clone. Roster and field poses.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                void Snap(string name)
                {
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    File.WriteAllBytes(path+name+".png",frame.EncodeToPNG());
                }
                progress.clearedStages=stageIndex=1;
                progress.companionMask=0;
                foreach(var site in JoinOrder)
                {
                    GetBaseSite(site).level=site==BaseSite.Salvage?1:0;
                    GetBaseSite(site).upgradeAt=0;
                }
                GardenAdventure();
                yield return end;
                Check(watchPages[7]?.frames?.Length==64 && SelectedResidents()==ResidentBit(BaseSite.Salvage),"First pair");
                Snap("Pair");
                progress.clearedStages=14;
                foreach(var site in JoinOrder) GetBaseSite(site).level=2;
                for(int pass=0;pass<2;pass++)
                {
                    progress.companionMask=0;
                    for(int j=0;j<4;j++) progress.companionMask|=ResidentBit(JoinOrder[j+3*pass]);
                    GardenAdventure();
                    yield return end;
                    Check(SelectedResidents()==progress.companionMask,"Squad "+pass);
                    Snap("Squad"+pass);
                    choosingStage=false;
                    StartBattleFromBase();
                    gardenDraftDelay=60; // Keep the draft overlay out of the field screenshot.
                    for(int j=0;j<32;j++) yield return end;
                    Check(deployedResidents==progress.companionMask && state==RunState.Fighting,"Field "+pass+" "+state+" active="+deployedResidents+" selected="+progress.companionMask);
                    Snap("Field"+pass);
                    state=RunState.Ready;
                }
            }
            finally
            {
                if(story!=VillageStory.None) CloseStory();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        public IEnumerator CaptureVillageEcho()
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path="Library/VillageEcho/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Manual preview clone. Editor jumps to first victory at frame 155.\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                progress.clearedStages=progress.companionMask=0;
                progress.heardGardenEcho=false;
                var workshop=GetBaseSite(BaseSite.Salvage);
                workshop.level=workshop.stock=workshop.shipment=0;
                workshop.upgradeAt=0;
                GardenAdventure();
                yield return end;
                Check(Screen.width==1080 && Screen.height==2340 && AudioSettings.speakerMode==AudioSpeakerMode.Stereo,"Portrait stereo");
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                using(var mix=File.Create(path+"mix.f32"))
                for(int i=0;i<450;i++)
                {
                    if(i==30)
                    {
                        choosingStage=false;
                        StartBattleFromBase();
                        gardenDraftDelay=60;
                        Check(story==VillageStory.Echo && storyFrames.Length==48,"Opening 48 poses");
                    }
                    if(i==60) Check(storyRolling && AudioReady(storyVoice.clip) && elapsed==0 && enemies.Count==0,"Opening holds combat");
                    if(i==105) Check(story==VillageStory.None && state==RunState.Fighting && elapsed>0,"Battle resumed");
                    if(i==155)
                    {
                        for(int k=enemies.Count-1;k>=0;k--) ReleaseEnemy(k);
                        wave=CurrentStage.Waves;
                        EndRun(true);
                        Check(firstClear && storyVoice.clip && storyVoice.clip.name=="EchoDistant","Victory echo");
                    }
                    if(i==220) OpenFirstWorkshop();
                    if(i==265)
                    {
                        int before=progress.salvage;
                        ImproveBaseSite(BaseSite.Salvage,BaseNow);
                        Check(GetBaseSite(BaseSite.Salvage).level==1 && before-progress.salvage==BuildSiteCost(BaseSite.Salvage,0),"Built workshop");
                        Check(story==VillageStory.Rivet && storyFrames.Length==72,"Repair 72 poses");
                    }
                    if(i==300) Check(storyRolling && AudioReady(storyVoice.clip),"Rivet sound loaded");
                    if(i==370) Check(story==VillageStory.None,"Repair completed");
                    if(i==402) GardenAdventure();
                    yield return end;
                    CaptureRoomFrame(frame,mix,path,i,94);
                }
                choosingStage=false;
                ApplyBaseSiteUpgrade(BaseSite.Salvage,BaseNow);
                Check(story==VillageStory.None,"No replay on upgrade");
                progress.clearedStages=stageIndex=chapterIndex=0;
                StartBattleFromBase();
                Check(story==VillageStory.None,"No replay on retry");
                progress.heardGardenEcho=false;
                StartBattleFromBase();
                Check(story==VillageStory.Echo,"New save opens");
                CloseStory();
                Check(story==VillageStory.None && progress.heardGardenEcho && state==RunState.Fighting,"Skip resumes");
            }
            finally
            {
                if(story!=VillageStory.None) CloseStory();
                if(recording) AudioRenderer.Stop();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }

        IEnumerator CaptureGardenCombat(bool turns)
        {
            if (!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            string path=turns?"Library/GardenTurns/":"Library/GardenBlooms/", log=path+"checks.txt";
            Directory.CreateDirectory(path);
            File.WriteAllText(log,turns?"First wave, natural auto targeting, draft deferred\n":"Test save, opening wave, scheduled draft and skill offers\n");
            var saved=progress;
            var screen=(stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            var selection=(openingWeapon,requestedWeapon,swapResident,retryStageFromBase);
            bool recording=false;
            Texture2D frame=null;
            void Check(bool ok,string name)
            {
                File.AppendAllText(log,(ok?"OK ":"FAILED ")+name+"\n");
                if(!ok) throw new System.InvalidOperationException(name);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=turns?60:30;
                Application.runInBackground=true;
                dockActive=false;
                stageIndex=chapterIndex=0;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                progress.heardGardenEcho=true;
                LoadBloomArt();
                StartBattleFromBase();
                yield return end;
                Check(Screen.width==1080 && Screen.height==2340 && AudioSettings.speakerMode==AudioSpeakerMode.Stereo,"Portrait stereo");
                Check(pathShown && AutoGarden && scoutThrow && scoutTurn && scoutLeft && throwTrack[4]==13 && bloomSheet && System.Array.TrueForAll(bloomSounds,AudioReady),"Scene, glyphs and seven sounds");
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                recording=AudioRenderer.Start();
                Check(recording,"Audio "+AudioSettings.outputSampleRate);
                int left=0,right=0;
                bool turning=false;
                if(turns) gardenDraftDelay=60;
                int seen=0,throws=0,chosen=0;
                using(var mix=File.Create(path+"mix.f32"))
                for(int i=0;i<(turns?840:600);i++)
                {
                    if(turns)
                    {
                        yield return end;
                        if(state!=RunState.Fighting) Check(false,"Unexpected state "+state);
                        if(turningThrow && !turning)
                        {
                            File.AppendAllText(log,$"Turn {i} {(throwLeft?"left":"right")}\n");
                            if(throwLeft) left++; else right++;
                        }
                        turning=turningThrow;
                        foreach(var shot in blossoms)
                            if(shot.kind==Bloom.Seed && shot.age==0)
                            {
                                if((shot.start-ReleasePoint()).sqrMagnitude>.000001f) Check(false,"Wrong handoff");
                                throws++;
                                File.AppendAllText(log,$"Release {i} {shot.start.x:F3} {shot.start.y:F3}\n");
                            }
                        CaptureRoomFrame(frame,mix,path,i,94);
                        continue;
                    }
                    // Hold off natural drafts and bring the next group forward in the preview only.
                    gardenDraftDelay=60;
                    if(enemies.Count==0 && state==RunState.Fighting) spawnDelay=Mathf.Min(.2f,spawnDelay);
                    int n=(i-77)/84;
                    if(i>=77 && n<5 && (i-77)%84==0)
                    {
                        OfferGardenDraft();
                        for(int j=0;j<3;j++) gardenOffer[j]=(n+j)%5;
                    }
                    if(state==RunState.Choosing && (i<77 || n>=5 || (i-77)%84>=27))
                    {
                        PickGardenSkill(0);
                        chosen++;
                        gardenDraftDelay=60;
                    }
                    yield return end;
                    foreach(var b in blossoms)
                    {
                        if(b.kind==Bloom.Seed)
                        {
                            if(b.age==0) throws++;
                        }
                        else seen|=1<<(int)b.kind;
                    }
                    CaptureRoomFrame(frame,mix,path,i,93);
                }
                if(turns) Check(left>0 && right>0 && throws>0,$"Switched left {left}, right {right}, released {throws}");
                else Check(throws>0 && seen==31 && chosen>=5 && Overgrowth,"Throws "+throws+", skills "+seen+", picks "+chosen+", dew + vine");
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                (Application.runInBackground,Time.captureFramerate)=settings;
                if(frame) Destroy(frame);
                roomProbe=choosingStage=filmingGarden=false;
                probeClick=null;
                basePage=BasePage.None;
                state=RunState.Ready;
                progress=saved;
                (openingWeapon,requestedWeapon,swapResident,retryStageFromBase)=selection;
                (stageIndex,chapterIndex,selectedBaseSite,builtSite,builtAt,serviceGuest,serviceVisitStarted,serviceVisitTime)=screen;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                ResetRun();
                state=RunState.Ready;
            }
            File.AppendAllText(log,"Done\n");
        }
    }
}
#endif
