#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Copy to Assets/Scripts only for an isolated manual preview test.
        private static readonly string HomeRun = Path.GetFullPath("Build/RewardChecks");
        [MenuItem("Tools/Defense/Check reward flows")]
        private static void CheckSupplyFlows()
        {
            var game = FindObjectOfType<DefensePrototype>();
            if (!EditorApplication.isPlaying || game == null || !game.manualOutpostPreview ||
                game.state != RunState.Ready || game.rewardAd != RewardAd.None || game.progress.supply.checkedIn)
            {
                Debug.LogError("Start a fresh manual outpost preview before running reward checks.");
                return;
            }
            Directory.CreateDirectory(HomeRun);
            File.WriteAllText(Path.Combine(HomeRun,"checks.txt"),"");
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            game.StartCoroutine(game.CheckHome());
        }

        private void Check(bool passed,string title)
        {
            File.AppendAllText(Path.Combine(HomeRun,"checks.txt"),(passed?"PASS ":"FAIL ")+title+"\n");
        }

        private IEnumerator Snap(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(HomeRun,name+".jpg"),tex.EncodeToJPG(95));
            Destroy(tex);
        }

        private void FinishPreviewAd(RewardAd placement)
        {
            OpenAd(placement);
            Check(rewardAd==placement,placement+" allowed");
            AdvanceAd(8f);
            RequestAdClose();
        }

        private IEnumerator CheckHome()
        {
            if(!manualOutpostPreview) yield break;
            yield return new WaitForEndOfFrame();
            string save=PlayerPrefs.GetString(ProgressKey);
            noticeUntil=0;
            Check(!UseLiveAds && AdsAvailable,"editor only simulation");
            long now=BaseNow;
            EnterSupply(0);
            previewRewardedAds=false;
            Check(captionStyle==null || captionStyle.CalcSize(new GUIContent("每半小时 1 烬钢")).x<230,"idle hint fits");
            OpenAd(RewardAd.Supplies);
            Check(rewardAd==RewardAd.None && !UseLiveAds,"no demo in disabled mode");
            yield return Snap("noads");
            previewRewardedAds=true;
            LeaveBasePage();
            Depot.lastSeen=now-18*3600;
            ResumeSupply(now);
            ResumeSupply(now);
            Check(Cargo==12,"overnight cap and duplicate resume");
            yield return Snap("base");
            EnterSupply(0);
            yield return Snap("gifts");
            int crystals=progress.baseOperations.crystals;
            SignIn();SignIn();
            Check(Depot.checkedIn && Depot.stamps==1 && progress.baseOperations.crystals==crystals+20,"welcome once");
            int n=progress.salvage;
            OpenPatrolCargo(); OpenPatrolCargo();
            Check(progress.salvage==n+4,"drone free once");
            int tr=progress.training;
            CollectIdle();CollectIdle();
            Check(progress.salvage==n+16 && progress.training==tr+3 && Cargo==0,"free offline loot");
            OpenAd(RewardAd.Offline);
            Check(rewardAd==RewardAd.None,"no double tap from free to video");
            yield return new WaitForSecondsRealtime(1.05f);
            yield return Snap("bonus");
            Check(homeWeaponStatusStyle.CalcSize(new GUIContent("累计上限 6 小时 · 每满 2 小时另得 1 战术芯片")).x<476,"idle footer fits");
            OpenAd(RewardAd.Offline);
            AdvanceAd(2f);
            yield return Snap("ad");
            RequestAdClose();
            Check(confirmAdExit && progress.salvage==n+16,"early exit no extra");
            CancelAd();
            Check(OfflineBonusReady && progress.salvage==n+16,"kept free drop");
            FinishPreviewAd(RewardAd.Offline);GrantAdReward();
            Check(!OfflineBonusReady && progress.salvage==n+28 && progress.training==tr+6,"exactly one bonus");
            OpenAd(RewardAd.Drone);
            FinishDouyinAd(false);
            Check(DroneBonusReady && rewardAd==RewardAd.None,"SDK close early");
            OpenAd(RewardAd.Drone);
            FailDouyinAd("automated error path");
            Check(DouyinAdFailed && DroneBonusReady,"failure leaves offer");
            yield return Snap("retry");
            RetryDouyinAd();
            OpenAd(RewardAd.BaseCrystals);
            Check(rewardAd==RewardAd.Drone,"retry and no concurrent ad");
            FinishDouyinAd(true);FinishDouyinAd(true);
            Check(!DroneBonusReady && progress.salvage==n+32,"drone retry success");
            FinishPreviewAd(RewardAd.BaseCrystals);
            OpenAd(RewardAd.BaseCrystals);
            Check(rewardAd==RewardAd.None && progress.baseOperations.crystals==crystals+30,"crystal daily cap");
            FinishPreviewAd(RewardAd.Supplies);
            Check(!SuppliesAvailable && progress.salvage==n+40,"supply daily cap");
            DispatchBaseJob(0,BaseNow,SupplyDay);
            BeginService(0);
            adService=0;adServiceEnd=Fleet[0].readyAt;
            FinishPreviewAd(RewardAd.ServiceRush);
            Check(Fleet[0].readyAt==0 && DutyScore==2,"service and job count");
            EnterSupply(1);
            yield return Snap("duty");
            Depot.dutyDays=3;
            ClaimShift(false);ClaimShift(false);ClaimShift(true);ClaimShift(true);
            Check(Depot.dutyDays==4 && Depot.weekClaimed && progress.baseOperations.crystals==crystals+42,"daily and weekly once");
            EnterSupply(2);
            yield return Snap("shop");
            var current=progress;
            var migrated=JsonUtility.FromJson<Progress>("{\"salvage\":18,\"baseOperations\":{\"welcomeBoostClaimed\":true,\"crystals\":9}}");
            progress=migrated;
            progress.supply ??= new SupplyLedger();
            ResumeSupply(BaseNow);
            SignIn();
            Check(progress.salvage==22 && progress.baseOperations.crystals==9,"legacy welcome not paid twice");
            progress=current;
            Exchange(2);
            Check(!Depot.auroraOwned,"confirm required");
            Exchange(2);
            int after=progress.baseOperations.crystals;
            Exchange(2);Exchange(2);
            Check(Depot.auroraOn && after==crystals+7 && after==progress.baseOperations.crystals,"permanent cosmetic");
            Exchange(1);Exchange(1);Exchange(1);Exchange(1);
            Check(progress.baseOperations.crystals==after-6 && progress.training==tr+11,"exchange once");
            LeaveBasePage();
            yield return Snap("paint");
            var copy=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(progress));
            Check(copy.supply.weekClaimed && copy.supply.auroraOwned && copy.supply.bonusUsed,"save round trip");
            state=RunState.Won;runReward=10;bonusClaimed=false;
            previewRewardedAds=false;
            OpenAd(RewardAd.DoubleVictory);
            Check(rewardAd==RewardAd.None && !bonusClaimed, "free only win");
            state=RunState.Lost;wave=2;
            Check(!CanRetryWave, "no ad retry in disabled mode");
            state=RunState.Won;
            previewRewardedAds=true;
            n=progress.salvage;
            FinishPreviewAd(RewardAd.DoubleVictory);
            OpenAd(RewardAd.DoubleVictory);
            Check(bonusClaimed && progress.salvage==n+10 && rewardAd==RewardAd.None,"victory once");
            state=RunState.Lost;wave=2;failureRewardSettled=false;usedWaveRetry=false;
            FinishPreviewAd(RewardAd.RetryWave);
            Check(usedWaveRetry && state==RunState.ChoosingWaveControl && Mathf.Abs(integrity-MaxIntegrity*.65f)<.01f,"retry 65 percent");
            state=RunState.Ready;
            RefreshSupply(now+8*86400);
            Check(!Depot.checkedIn && Depot.auroraOwned && Depot.stamps==1 && Depot.dutyDays==0 && Depot.duties==0 && !Depot.droneOpened,"rollover");
            for(int j=1;j<7;j++){SignIn();RefreshSupply(now+(8+j)*86400);}
            Check(Depot.stamps==7,"seven day cycle");
            Check(save==PlayerPrefs.GetString(ProgressKey),"real save unchanged");
            Debug.Log("Reward checks complete: "+Path.Combine(HomeRun,"checks.txt"));
            EditorApplication.isPlaying=false;
        }
    }
}
#endif
