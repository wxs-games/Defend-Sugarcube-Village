using System;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [Serializable]
        private sealed class ServiceRecord
        {
            // Zero wear keeps pre-maintenance saves at full durability.
            public int wear, seconds;
            public long readyAt;
            public bool tuned;
        }

        private static readonly int[] BayCosts = { 0, 12, 24, 40, 60 };
        private static readonly int[] BaySpeed = { 0, 15, 25, 40, 50 };
        private int BayLevel => progress.baseOperations.bayLevel;
        private int BaySlots => (BayLevel+1)/2;
        private ServiceRecord[] Fleet => progress.baseOperations.fleet;
        private readonly bool[] spare = new bool[3], tunedRun = new bool[3];
        private readonly float[] usage = new float[3];
        private float usageThrough;
        private bool wearSettled;
        private int adService = -1;
        private long adServiceEnd, serviceClock;
        private int serviceTab, focusedUnit, confirmRush=-1;
        private int sortingTarget, sorted, sortSeed;
        private string serviceNotice;
        private float noticeUntil;

        private void InitService(BaseProgress data)
        {
            data.bayLevel=Mathf.Clamp(data.bayLevel,1,5);
            Array.Resize(ref data.fleet,3);
            for(int i=0;i<3;i++)
            {
                var r=data.fleet[i] ??= new ServiceRecord();
                r.wear=Mathf.Clamp(r.wear,0,100);
                if (r.readyAt<=0 || r.wear==0) r.readyAt=0;
            }
            ResolveService(BaseNow);
        }

        private void ServiceMessage(string text)
        {
            serviceNotice=text;
            noticeUntil=Time.unscaledTime+3;
        }

        private bool ResolveService(long now)
        {
            bool changed=false;
            for(int i=0;i<3;i++)
            {
                var r=Fleet[i];
                if (r.readyAt==0 || r.readyAt>now) continue;
                r.readyAt=0;
                r.wear=0;
                r.tuned=true;
                if (confirmRush==i) confirmRush=-1;
                ServiceMessage(GearLabel(i)+" 保养完成");
                changed=true;
            }
            return changed;
        }

        private void TickService()
        {
            long now=BaseNow;
            if (now==serviceClock || progress?.baseOperations?.fleet==null) return;
            serviceClock=now;
            if (ResolveService(now)) SaveProgress();
        }

        private int BusyCount()
        {
            int n=0;
            foreach(var r in Fleet) if(r.readyAt>0) n++;
            return n;
        }

        private int ServiceSeconds(int wear)
        {
            int seconds=wear<=20 ? 45 : wear<=50 ? 120 : 240;
            return Mathf.CeilToInt(seconds*100f/(100+BaySpeed[BayLevel-1]));
        }

        private void BeginService(int id)
        {
            if(!UnitOwned(id))return;
            if(state!=RunState.Ready) return;
            TickService();
            var r=Fleet[id];
            if(r.wear==0 || r.readyAt>0 || BusyCount()>=BaySlots) return;
            serviceVisitTime=Time.unscaledTime;
            focusedUnit=id;
            confirmRush=-1;
            r.seconds=ServiceSeconds(r.wear);
            r.readyAt=BaseNow+r.seconds;
            LogDuty(Duty.Service);
            SaveProgress();
            ServiceMessage(GearLabel(id)+"保养中 · 已换备用装备");
        }

        private bool ServiceAdValid => state==RunState.Ready && adService>=0 && adService<3 &&
            Fleet[adService].readyAt==adServiceEnd && adServiceEnd>BaseNow;

        private void FinishService(int id,bool ad)
        {
            if(state!=RunState.Ready || Fleet[id].readyAt<=BaseNow) return;
            if(ad)
            {
                if(!ServiceAdValid || adService!=id) return;
            }
            else
            {
                if(confirmRush!=id || progress.baseOperations.crystals<5) return;
                progress.baseOperations.crystals-=5;
            }
            Fleet[id].readyAt=BaseNow;
            ResolveService(BaseNow);
            SaveProgress();
        }

        private void UpgradeBay()
        {
            var data=progress.baseOperations;
            if(state!=RunState.Ready || BayLevel>=5 || progress.salvage<BayCosts[BayLevel]) return;
            progress.salvage-=BayCosts[BayLevel];
            data.bayLevel++;
            SaveProgress();
            ServiceMessage("工位 "+BaySlots+" · 新订单速度 +"+BaySpeed[BayLevel-1]+"%");
        }

        private void StartServiceRun()
        {
            Array.Clear(usage,0,3);
            usageThrough=0;
            wearSettled=false;
            if(progress?.baseOperations==null) return;
            if(Fleet==null || Fleet.Length!=3 || Array.Exists(Fleet,x=>x==null)) InitService(progress.baseOperations);
            if(ResolveService(BaseNow)) SaveProgress();
            for(int i=0;i<3;i++)
            {
                spare[i]=Fleet[i].readyAt>0 || Fleet[i].wear==100;
                tunedRun[i]=!spare[i] && Fleet[i].tuned;
            }
        }

        private float ServiceBonus(int id) => !WeaponTrialActive && tunedRun[id] ? 1.03f : 1f;

        private void TrackServiceUse()
        {
            // A restored wave can only advance the furthest point reached in this run.
            if(WeaponTrialActive || elapsed<=usageThrough) return;
            float dt=elapsed-usageThrough;
            usageThrough=elapsed;
            for(int i=0;i<3;i++)
                if(!spare[i] && WeaponAvailableAt(i,Wave) && pendingUnlockedWeapon!=i)
                    usage[i]+=dt*(selectedWeapon==i ? 1f : .4f);
        }

        private void SettleWear()
        {
            if(wearSettled || WeaponTrialActive || progress?.baseOperations?.fleet==null) return;
            wearSettled=true;
            TrackServiceUse();
            int cost=IsChapterFinale ? 18 : (stageIndex+1)%3==0 ? 14 : 10;
            for(int i=0;i<3;i++)
            {
                if(usage[i]<=0 || spare[i]) continue;
                var r=Fleet[i];
                r.wear=Mathf.Min(100,r.wear+Mathf.Max(1,Mathf.RoundToInt(cost*usage[i]/RunDuration)));
                r.tuned=false;
            }
        }

        private int ServiceDisplay
        {
            get
            {
                if(Fleet[focusedUnit].readyAt>0) return focusedUnit;
                for(int i=0;i<3;i++) if(Fleet[i].readyAt>0) return i;
                return serviceGuest;
            }
        }

        private static string ClockLabel(long seconds)
        {
            seconds=Math.Max(0,seconds);
            return $"{seconds/60}:{seconds%60:00}";
        }

        private void OpenService()
        {
            basePage=BasePage.Repairs;
            serviceTab=0;
            confirmRush=-1;
            focusedUnit=ServiceDisplay;
            if(BusyCount()==0)
            {
                for(int i=0;i<3;i++) if(Fleet[i].wear>Fleet[focusedUnit].wear) focusedUnit=i;
                if(Fleet[focusedUnit].wear==0) serviceTab=1;
            }
        }

        private int SortBin => (sortSeed+sorted*2+sorted/2)%3;

        private void SortPart(int bin)
        {
            if(state!=RunState.Ready || Fleet[sortingTarget].readyAt<=BaseNow) return;
            if(bin!=SortBin) {sorted=0;return;}
            if(++sorted<5) return;
            var r=Fleet[sortingTarget];
            r.readyAt=Math.Max(BaseNow,r.readyAt-15);
            sorted=0;
            sortSeed=(sortSeed+1)%3;
            serviceTab=0;
            ServiceMessage("分拣完成 · 保养缩短 15 秒");
            ResolveService(BaseNow);
            SaveProgress();
        }
    }
}
