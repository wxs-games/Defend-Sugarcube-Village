using System;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [Serializable]
        private sealed class SupplyLedger
        {
            public long lastSeen, idleSeconds;
            public int day, week, stamps, duties, dutyDays;
            public bool welcomeToday, checkedIn, droneOpened, droneBonus, shiftClaimed, weekClaimed;
            public int bonusCargo, dailyGoods;
            public bool bonusUsed, auroraOwned, auroraOn;
        }

        private SupplyLedger Depot => progress.supply;
        private const int CargoInterval = 1800, CargoLimit = 12;
        private const int PatrolSteel = 4;
        private int Cargo => (int)(Depot.idleSeconds / CargoInterval);
        private int supplyTab, exchangeSelection = -1;
        private string supplyReceipt;
        private float receiptUntil, nextPresence, allowExtraAt;
        private bool supplyPaused, supplyUnfocused, away;
        private static readonly int[] SignValues = { 4, 2, 3, 6, 2, 4, 10 };
        private static readonly int[] SignTypes = { 0, 1, 2, 0, 1, 2, 2 };
        private static readonly string[] CurrencyNames = { "烬钢", "战术芯片", "辉晶" };

        // Day boundaries use UTC, just like SupplyDay and the repair orders.
        private void RefreshSupply(long now)
        {
            var d = Depot;
            int today = (int)(now / 86400);
            if (today <= d.day) return;
            int week = (today + 3) / 7; // Monday
            if (week != d.week)
            {
                d.week = week;
                d.dutyDays = 0;
                d.weekClaimed = false;
            }
            d.day = today;
            d.duties = d.dailyGoods = d.bonusCargo = 0;
            d.welcomeToday = d.droneOpened = d.droneBonus = d.checkedIn = d.shiftClaimed = d.bonusUsed = false;
            exchangeSelection = -1;
        }

        private void ResumeSupply(long now)
        {
            var d = Depot;
            RefreshSupply(now);
            if (d.lastSeen > 0 && now > d.lastSeen)
            {
                long gap = Math.Min(now-d.lastSeen, CargoLimit*CargoInterval);
                // Ignore transient focus changes, including normal video playback.
                if (gap >= 60) d.idleSeconds += gap;
            }
            d.idleSeconds = Math.Min(Math.Max(0,d.idleSeconds), CargoLimit*CargoInterval);
            d.lastSeen = Math.Max(d.lastSeen, now);
            nextPresence = Time.realtimeSinceStartup + 45;
        }

        private void OnApplicationQuit() { if (progress?.supply != null) SaveProgress(); }
        private void OnApplicationPause(bool paused) { supplyPaused = paused; SyncPresence(); }
        private void OnApplicationFocus(bool focused) { supplyUnfocused = !focused; SyncPresence(); }

        private void SyncPresence()
        {
            if (progress?.supply == null || away == (supplyPaused || supplyUnfocused)) return;
            away = !away;
            if (away) Depot.lastSeen = Math.Max(Depot.lastSeen,BaseNow);
            else ResumeSupply(BaseNow);
            SaveProgress();
        }

        private void TickSupply()
        {
            if (away || progress?.supply == null || Time.realtimeSinceStartup < nextPresence) return;
            long now = BaseNow;
            // Some WebGL hosts suspend the update loop without sending a pause.
            if (now - Depot.lastSeen > 100) ResumeSupply(now);
            else RefreshSupply(now);
            nextPresence = Time.realtimeSinceStartup + 45;
            SaveProgress();
        }

        private enum Duty { Order, Job, Growth, Service, Defence }
        private static readonly string[] DutyNames = { "完成维修订单", "派出经营委托", "建设、升级或装配", "保养装备", "完成一场防守" };
        private int DutyScore
        {
            get
            {
                int score = 0;
                for (int i=0; i<DutyNames.Length; i++)
                    if ((Depot.duties & (1<<i)) != 0) score++;
                return score;
            }
        }

        private void LogDuty(Duty duty)
        {
            if (progress?.supply == null) return;
            RefreshSupply(BaseNow);
            Depot.duties |= 1 << (int)duty;
        }

        private bool FreeSupplyReady => !progress.baseOperations.welcomeBoostClaimed ||
            !Depot.checkedIn || !Depot.droneOpened || Cargo > 0 || (!Depot.shiftClaimed && DutyScore>=2)
            || (!Depot.weekClaimed && Depot.dutyDays>=4);

        private bool CanCollect()
        {
            if (state != RunState.Ready || rewardAd != RewardAd.None || DouyinAdFailed) return false;
            RefreshSupply(BaseNow);
            return true;
        }

        private void Deliver(int steel, int chips, int crystals, string receipt)
        {
            progress.salvage += steel;
            progress.training += chips;
            progress.baseOperations.crystals += crystals;
            SaveProgress();
            supplyReceipt = receipt;
            receiptUntil = Time.unscaledTime + 2.4f;
            PlayUiSound(UiSound.UpgradeConfirm);
        }

        private void SignIn()
        {
            if (!CanCollect() || Depot.checkedIn) return;
            if (!progress.baseOperations.welcomeBoostClaimed)
            {
                progress.baseOperations.welcomeBoostClaimed = true;
                Depot.welcomeToday = true;
                Depot.stamps = 1;
                Depot.checkedIn = true;
                Deliver(0,0,WelcomeCrystalReward,$"开工赠礼  +{WelcomeCrystalReward} 辉晶");
                return;
            }
            int i = Depot.stamps % 7;
            int n = SignValues[i], type = SignTypes[i];
            Depot.stamps++;
            Depot.checkedIn = true;
            Deliver(type==0?n:0,type==1?n:0,type==2?n:0,$"签到  +{n} {CurrencyNames[type]}");
        }

        private void OpenPatrolCargo()
        {
            if (!CanCollect() || Depot.droneOpened) return;
            allowExtraAt = Time.unscaledTime + .9f;
            Depot.droneOpened = true;
            Deliver(PatrolSteel,0,0,$"空投已回收  +{PatrolSteel} 烬钢");
        }

        private void CollectIdle()
        {
            if (!CanCollect() || Cargo==0) return;
            allowExtraAt = Time.unscaledTime + .9f;
            int count = Cargo;
            Depot.idleSeconds -= count * CargoInterval;
            if (!Depot.bonusUsed) Depot.bonusCargo = Math.Max(Depot.bonusCargo,count);
            Deliver(count,count/4,0,"巡逻队带回  " + BaseRewardText(count,count/4));
        }

        private void ClaimShift(bool weekly)
        {
            if (!CanCollect()) return;
            if (weekly)
            {
                if (Depot.weekClaimed || Depot.dutyDays < 4) return;
                Depot.weekClaimed = true;
                Deliver(0,3,10,"周勤奖励  +10 辉晶、3 战术芯片");
            }
            else
            {
                if (Depot.shiftClaimed || DutyScore<2) return;
                Depot.shiftClaimed = true;
                Depot.dutyDays++;
                Deliver(3,0,2,"今日执勤  +3 烬钢、2 辉晶");
            }
        }

        private static readonly int[] ExchangeCosts = { 5, 6, 35 };
        private void Exchange(int index)
        {
            if (!CanCollect() || (uint)index >= ExchangeCosts.Length) return;
            if (index == 2 && Depot.auroraOwned)
            {
                Depot.auroraOn = !Depot.auroraOn;
                SaveProgress();
                return;
            }
            if (index < 2 && (Depot.dailyGoods & (1<<index)) != 0) return;
            int cost = ExchangeCosts[index];
            if (progress.baseOperations.crystals < cost) return;
            if (exchangeSelection != index) { exchangeSelection=index; return; }
            exchangeSelection=-1;
            if (!SpendBaseCrystals(cost)) return;
            if (index == 2) Depot.auroraOwned=Depot.auroraOn=true;
            else Depot.dailyGoods |= 1<<index;
            Deliver(index==0?8:0,index==1?2:0,0,index==2?"极光涂装已启用":index==0?"已兑换 8 烬钢":"已兑换 2 战术芯片");
        }
    }
}
