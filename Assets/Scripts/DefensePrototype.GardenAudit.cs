#if UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.IO;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        bool gardenAuditing,gardenAuditLegacy;
        System.Random draftRandom;
        public IEnumerator AuditWorkshop()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready) yield break;
            var saved=progress;
            var old=(basePage,selectedBaseSite,roomProbe,probePoint,probeClick,dockActive,receiptCount,Application.runInBackground);
            var end=new WaitForEndOfFrame();
            try
            {
                filmingGarden=Application.runInBackground=true;
                dockActive=false;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                progress.salvage=40;
                progress.training=4;
                progress.characterRanks[0]=progress.equipmentRanks[0]=0;
                EnterGardenSite(BaseSite.Salvage);
                yield return end;
                for(int i=0;i<2;i++)
                {
                    roomProbe=true;
                    probePoint=new Vector2(i==0?150:382,975);
                    probeClick=null;
                    yield return end;
                    roomProbe=false;
                    if(probeClick==null)throw new System.Exception("Workshop button "+i);
                    probeClick();
                    yield return end;
                }
                if(progress.salvage!=22 || progress.training!=3 || CharacterRank(0)!=1 || EquipmentRank(0)!=1)
                    throw new System.Exception("Workshop costs");
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes("Library/GardenBalance/Workshop.png",image.EncodeToPNG());
                Destroy(image);
            }
            finally
            {
                (basePage,selectedBaseSite,roomProbe,probePoint,probeClick,dockActive,receiptCount,Application.runInBackground)=old;
                progress=saved;
                filmingGarden=false;
            }
        }
        void ClaimGardenMilestones()
        {
            foreach(var reward in BaseTasks) ClaimBaseAchievement(reward);
            foreach(var reward in BaseAchievements) ClaimBaseAchievement(reward);
        }

        // Route 0 waits for a defeat. Route 1 invests on every visit.
        void InvestGarden()
        {
            ClaimGardenMilestones();
            foreach(var site in JoinOrder)
            {
                if(site==BaseSite.Command || !CanBuildSite(site))continue;
                ImproveBaseSite(site,BaseNow);
                if(story!=VillageStory.None) CloseStory();
            }
            ClaimGardenMilestones();
            for(int n=0;n<MaxCharacterRank+MaxEquipmentRank;n++)
            {
                int rank=CharacterRank(0), gear=EquipmentRank(0);
                if(CanUpgradeCharacter(0) && (gear==MaxEquipmentRank || WorkshopCost(rank)<=EquipmentCost(gear)))
                    UpgradeCharacter(0);
                else if(gear<MaxEquipmentRank && progress.salvage>=EquipmentCost(gear)) ImproveEquipment(0,FirepowerMode);
                else if(CanUpgradeCharacter(0)) UpgradeCharacter(0);
                else break;
                ClaimGardenMilestones();
            }
        }

        IEnumerator GardenRoute(int seed,int route,int count,string folder)
        {
            string file=folder+"route-"+seed+"-"+route+".csv";
            File.WriteAllText(file,"stage,attempt,won,seconds,wave,hp,kills,build,rank,gear,crew,sugarBefore,leavesBefore,reward,sugarAfter,leavesAfter,claimed,spent,rankAfter,gearAfter\n");
            var clock=System.Diagnostics.Stopwatch.StartNew();
            state=RunState.Ready;
            stageIndex=chapterIndex=0;
            gardenAuditLegacy=false;
            progress=new Progress{heardGardenEcho=true,stageBuilds=new int[Stages.Length],stageBuildWeapons=new int[Stages.Length]};
            EnsureCharacterRanks();
            InitializeBaseProgress();
            openingWeapon=requestedWeapon=PrecisionCannon;
            basePage=BasePage.None;
            int attempt=0;
            while(progress.clearedStages<count && attempt<4)
            {
                int stage=progress.clearedStages;
                stageIndex=stage;
                chapterIndex=stage/ChapterSize;
                attempt++;
                Random.InitState(4591+seed*919+stage*313+attempt-1);
                int sugar=progress.salvage,leaves=progress.training,rank=CharacterRank(0),gear=EquipmentRank(0);
                ResetRun();
                if(battleCardLevel!=0 || System.Array.Exists(gardenRanks,x=>x!=0)) throw new System.Exception("Carried cards");
                const float dt=1f/30;
                float t=0;
                string build="";
                var choose=new System.Random(seed+73+stage*83+attempt-1);
                while(t<500 && state!=RunState.Won && state!=RunState.Lost)
                {
                    if(state==RunState.Choosing)
                    {
                        int pick=choose.Next(3);
                        build+=gardenOffer[pick];
                        PickGardenSkill(pick);
                        if(state==RunState.Choosing) throw new System.Exception("Stuck pick "+build);
                    }
                    else if(state==RunState.Breaching) AdvanceGateBreach(dt);
                    else if(state==RunState.BetweenWaves)
                    {
                        AdvanceWaveTransition(dt);
                        ClearElements();
                    }
                    else if(state==RunState.Fighting)
                    {
                        AdvanceRun(dt);
                    }
                    else throw new System.Exception(state.ToString());
                    t+=dt;
                    if(clock.ElapsedMilliseconds>100)
                    {
                        uiAudio.Stop();
                        battleAudio.Stop();
                        yield return null;
                        if(File.Exists(folder+"stop"))yield break;
                        clock.Restart();
                    }
                }
                if(state!=RunState.Won && state!=RunState.Lost) throw new System.Exception("Route stalled");
                bool won=state==RunState.Won;
                int reward=runReward,w=Wave,killCount=kills,crew=deployedResidents,remaining=Mathf.RoundToInt(integrity);
                SettleFailedRun();
                SettleFailedRun();
                if(progress.salvage!=sugar+reward || progress.training!=leaves+(won?2:0) || progress.clearedStages!=stage+(won?1:0))
                    throw new System.Exception("Settlement mismatch");
                ReturnToBase();
                int claimedBefore=(int)progress.baseOperations.claimed;
                if(!won || route==1) InvestGarden();
                else if(stage==0)
                {
                    ImproveBaseSite(BaseSite.Salvage,BaseNow);
                    if(story!=VillageStory.None) CloseStory();
                }
                int claimed=0;
                void Sum(BaseAchievement a)
                {
                    if((claimedBefore & (int)a.Id)==0 && (progress.baseOperations.claimed & a.Id)!=0) claimed+=a.Parts;
                }
                foreach(var a in BaseTasks) Sum(a);
                foreach(var a in BaseAchievements) Sum(a);
                int spent=sugar+reward+claimed-progress.salvage;
                if(progress.salvage<0 || progress.training<0 || spent<0) throw new System.Exception("Negative balance");
                File.AppendAllText(file,System.FormattableString.Invariant(
                    $"{stage+1},{attempt},{(won?1:0)},{t:F1},{w},{remaining},{killCount},{build},{rank},{gear},{crew},{sugar},{leaves},{reward},{progress.salvage},{progress.training},{claimed},{spent},{CharacterRank(0)},{EquipmentRank(0)}\n"));
                if(won) attempt=0;
            }
            File.AppendAllText(file,progress.clearedStages==count?"Done\n":"Blocked\n");
        }
        public IEnumerator AuditGarden()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || gardenAuditing) yield break;
            const string folder="Library/GardenBalance/";
            if(!File.Exists(folder+"jobs.txt"))
            {
                Debug.LogWarning("Create Library/GardenBalance/jobs.txt first. See Docs/MiniatureGarden/Balance/Routes.md");
                yield break;
            }
            var settings=File.ReadAllLines(folder+"jobs.txt");
            string file=folder+"results.csv";
            File.WriteAllText(file,"legacy,stage,seed,growth,rank,gear,crew,won,wave,seconds,kills,cards,first,peak,hp,waves,build,bossSeconds,idle\n");
            var saved=progress;
            var village=(builtSite,builtAt,receiptCount,dockActive,basePage,selectedBaseSite,serviceGuest,serviceVisitStarted,serviceVisitTime);
            var old=(stageIndex,chapterIndex,openingWeapon,requestedWeapon,firstClear,Application.runInBackground,AudioListener.pause,Random.state,gardenCurve);
            var clock=System.Diagnostics.Stopwatch.StartNew();
            try
            {
                gardenAuditing=filmingGarden=true;
                Application.runInBackground=AudioListener.pause=true;
                // Optional isolated experiment. Never replace the shipping asset during a run.
                bool trial=settings[0]=="trial";
                gardenCurve=JsonUtility.FromJson<GardenCurve>(trial ? File.ReadAllText(folder+"trial.json") : Resources.Load<TextAsset>("MiniGarden/GardenBalance").text);
                progress=new Progress{heardGardenEcho=true,salvage=3000,training=200};
                InitializeBaseProgress();
                EnsureCharacterRanks();
                for(int i=0;i<14;i++) UpgradeCharacter(0);
                if(CharacterRank(0)!=14 || progress.training!=150) throw new System.Exception("Leaf cost curve");
                ResetCharacter(0);
                ResetCharacter(0);
                if(progress.salvage!=3000 || progress.training!=200) throw new System.Exception("Reset balance");
                progress.characterRanks[0]=6;
                progress.legacyCharacterRanks=2;
                ResetCharacter(0);
                if(progress.training!=204) throw new System.Exception("Old save refund");
                foreach(var row in settings)
                {
                    if(row.Length==0 || row=="trial") continue;
                    var fields=System.Array.ConvertAll(row.Split(','),int.Parse);
                    if(fields.Length<4) throw new System.ArgumentException("Expected mode,stage,seed,route");
                    draftRandom=null;
                    if(fields[0]==2)
                    {
                        var path=GardenRoute(fields[2],fields[3],fields[1],folder);
                        while(path.MoveNext()) yield return path.Current;
                        if(File.Exists(folder+"stop"))yield break;
                        continue;
                    }
                    bool paired=fields[0]>=3 && fields[0]<=7;
                    draftRandom=paired ? new System.Random(fields[2]*83+fields[1]*71) : null;
                    gardenAuditLegacy=fields[0]==1;
                    stageIndex=fields[1]-1;
                    chapterIndex=stageIndex/ChapterSize;
                    int seed=fields[2],growth=fields[3];
                    Random.InitState(4591+seed*919+stageIndex*313);
                    state=RunState.Ready;
                    progress=new Progress{clearedStages=stageIndex,heardGardenEcho=true,training=stageIndex*2,
                        stageBuilds=new int[Stages.Length],stageBuildWeapons=new int[Stages.Length]};
                    EnsureCharacterRanks();
                    InitializeBaseProgress();
                    for(int j=0;j<stageIndex;j++)progress.salvage+=Stages[j].VictoryReward;
                    if(growth>0)
                    {
                        foreach(var site in JoinOrder)
                            if(site!=BaseSite.Command && CanBuildSite(site)) ImproveBaseSite(site,BaseNow);
                        UpgradeCharacter(PrecisionCannon);
                        ImproveEquipment(PrecisionCannon,FirepowerMode);
                        for(int j=0;j<MaxCharacterRank;j++) UpgradeCharacter(PrecisionCannon);
                        for(int j=0;j<MaxEquipmentRank;j++) ImproveEquipment(PrecisionCannon,FirepowerMode);
                    }
                    openingWeapon=requestedWeapon=PrecisionCannon;
                    ResetRun();
                    if(gardenFocus!=Bloom.Seed) throw new System.Exception("Carried focus");
                    float dt=1f/(fields.Length>4?fields[4]:30);
                    float t=0,first=-1,bossAt=-1,bossTime=0,idle=0;
                    int peak=0;
                    string hp="",build="";
                    var choose=new System.Random(seed+73);
                    while(t<500 && state!=RunState.Won && state!=RunState.Lost && state!=RunState.Breaching)
                    {
                        if(state==RunState.Choosing)
                        {
                            if(first<0)first=t;
                            if(paired)
                            {
                                if(gardenOffer[0]==gardenOffer[1] || gardenOffer[0]==gardenOffer[2] || gardenOffer[1]==gardenOffer[2] ||
                                    System.Array.Exists(gardenOffer,k=>gardenRanks[k]>=5)) throw new System.Exception("Invalid draft");
                                if(fields[0]==4 && fields[2]==0 && build.Length<=4 && fields[1]==10 && growth==1)
                                {
                                    yield return new WaitForEndOfFrame();
                                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                                    File.WriteAllBytes(folder+"Draft"+build.Length+".png",shot.EncodeToPNG());
                                    Destroy(shot);
                                }
                            }
                            bool focus=FocusDraft;
                            int pick=fields[0]>=5 && focus?fields[0]-5:fields[0]>=4?GardenPlan():choose.Next(3);
                            build+=gardenOffer[pick];
                            PickGardenSkill(pick);
                            if(focus && (gardenFocus!=(Bloom)pick || gardenRanks[pick]==0)) throw new System.Exception("Focus failed");
                            if(state==RunState.Choosing) throw new System.Exception("Stuck pick "+build);
                        }
                        else if(state==RunState.Breaching) AdvanceGateBreach(dt);
                        else if(state==RunState.BetweenWaves)
                        {
                            AdvanceWaveTransition(dt);
                            ClearElements();
                        }
                        else if(state==RunState.Fighting)
                        {
                            AdvanceRun(dt);
                            peak=Mathf.Max(peak,enemies.Count);
                            if(enemies.Count==0)idle+=dt;
                            if(bossSpawned && bossAt<0)bossAt=t;
                            if(bossAt>=0 && bossTime==0 && !enemies.Exists(e=>e.Type==EnemyType.Boss || e.Type==EnemyType.Colossus))bossTime=t-bossAt;
                            if(state==RunState.BetweenWaves)hp+=Mathf.RoundToInt(integrity)+"/";
                        }
                        else throw new System.Exception(state.ToString());
                        t+=dt;
                        if(clock.ElapsedMilliseconds>100)
                        {
                            uiAudio.Stop();
                            battleAudio.Stop();
                            yield return null;
                            if(File.Exists(folder+"stop"))yield break;
                            clock.Restart();
                        }
                    }
                    File.AppendAllText(file,System.FormattableString.Invariant(
                        $"{fields[0]},{stageIndex+1},{seed},{growth},{CharacterRank(0)},{EquipmentRank(0)},{deployedResidents},{(state==RunState.Won?1:0)},{Wave},{t:F1},{kills},{battleCardLevel},{first:F1},{peak},{integrity:F1},{hp}{Mathf.RoundToInt(integrity)},{build},{bossTime:F1},{idle:F1}\n"));
                }
                File.AppendAllText(file,"Done\n");
            }
            finally
            {
                uiAudio.Stop();
                battleAudio.Stop();
                if(storyVoice) storyVoice.Stop();
                (stageIndex,chapterIndex,openingWeapon,requestedWeapon,firstClear,Application.runInBackground,AudioListener.pause,Random.state,gardenCurve)=old;
                progress=saved;
                (builtSite,builtAt,receiptCount,dockActive,basePage,selectedBaseSite,serviceGuest,serviceVisitStarted,serviceVisitTime)=village;
                draftRandom=null;
                gardenAuditing=gardenAuditLegacy=filmingGarden=false;
                state=RunState.Ready;
                ResetRun();
                state=RunState.Ready;
            }
        }

    }
}
#endif
