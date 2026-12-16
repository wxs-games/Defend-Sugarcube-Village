using System;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int DailyBaseEnergy = 3;
        private const int WelcomeCrystalReward = 20;
        private const int AdCrystalReward = 10;
        private const int JobRushCrystalCost = 5;
        private const int ConstructionRushCrystalCost = 10;
        [SerializeField] private bool enableDutyCrew = true;
        private enum BasePage { None, Operations, Tasks, Achievements, Trials, Construction, Activity, Repairs, Notice }

        [Flags]
        private enum BaseMilestone
        {
            None = 0,
            Regrouped = 1,
            Upgraded = 2,
            Equipped = 4,
            ClearedFirst = 8,
            ClearedThird = 16,
            ClearedFifth = 32,
            BuiltSalvage = 64,
            // Bit 128 is retired. Keep existing save flags stable.
            CompletedJob = 256,
            BuiltTraining = 512,
            ImprovedSite = 1024,
            Repaired = 2048
        }

        [Serializable]
        private sealed class BaseJobProgress
        {
            public string dispatchedDay;
            public long readyAt;
            public string claimedDay;
            // Persist the awarded amounts even if the balance changes while offline.
            public int crewParts;
            public int crewTraining;
            public bool crewToStation;
            public bool WithCrew => crewParts > 0 || crewTraining > 0;
        }

        [Serializable]
        private sealed class BaseProgress
        {
            public VillageNotice notice;
            public ServiceRecord[] fleet;
            public int bayLevel;
            public string repairDay;
            public int repairCount;
            public long wires;
            public string energyDay;
            public string crewDay;
            public int energy;
            // Retained to migrate saves from the acceleration ticket version.
            public int boosts;
            public int crystals;
            public bool welcomeBoostClaimed;
            public string boostAdDay;
            public string supplyClaimDay;
            public string dailyTaskClaimDay;
            public BaseMilestone trackedTask;
            public BaseMilestone reached;
            public BaseMilestone claimed;
            public BaseJobProgress[] jobs;
            public BaseSiteProgress[] sites;
        }

        private readonly struct BaseJob
        {
            public readonly string Name;
            public readonly int Energy, Seconds, Parts, Training;
            public readonly int CrewParts, CrewTraining;

            public BaseJob(string name, int energy, int seconds, int parts, int training, int crewParts, int crewTraining)
            {
                Name = name;
                Energy = energy;
                Seconds = seconds;
                Parts = parts;
                Training = training;
                CrewParts = crewParts;
                CrewTraining = crewTraining;
            }
        }

        private readonly struct BaseAchievement
        {
            public readonly BaseMilestone Id;
            public readonly string Name, Goal;
            public readonly int Parts, Training;

            public BaseAchievement(BaseMilestone id, string name, string goal, int parts, int training)
            {
                Id = id;
                Name = name;
                Goal = goal;
                Parts = parts;
                Training = training;
            }
        }

        private static readonly BaseJob[] BaseJobs =
        {
            new BaseJob("运回方糖", 1, 35, 8, 0, 2, 0),
            new BaseJob("整理训练笔记", 2, 75, 4, 2, 0, 1)
        };

        private static readonly BaseAchievement[] BaseAchievements =
        {
            new BaseAchievement(BaseMilestone.Regrouped, "重整防线", "一次防守失利后结算", 4, 1),
            new BaseAchievement(BaseMilestone.ClearedThird, "稳住阵地", "首次通关第 3 关", 8, 1),
            new BaseAchievement(BaseMilestone.ClearedFifth, "突破封锁", "首次通关第 5 关", 12, 2)
        };

        private static readonly BaseAchievement[] BaseTasks =
        {
            new BaseAchievement(BaseMilestone.ClearedFirst, "初守村口", "和"+ScoutName+"一起守住第 1 关", 6, 1),
            new BaseAchievement(BaseMilestone.BuiltSalvage, "铁匠报到", "建造工匠工坊，邀请铁匠"+SmithName+"入队", 6, 0),
            new BaseAchievement(BaseMilestone.Repaired, "点亮村庄", "接通线路并领取任意一份订单报酬", 2, 0),
            new BaseAchievement(BaseMilestone.Upgraded, "第一次升级", "米洛升到 Lv.2", 4, 0),
            new BaseAchievement(BaseMilestone.CompletedJob, "完成委托", "领取一项邮局委托的奖励", 4, 0),
            new BaseAchievement(BaseMilestone.Equipped, "完成装配", "强化米洛的橡果投具", 4, 0),
            new BaseAchievement(BaseMilestone.BuiltTraining, "训练就绪", "建造瓶盖训练场，邀请"+TrainerName+"入队", 4, 1),
            new BaseAchievement(BaseMilestone.ImprovedSite, "村庄扩建", "将任意设施升到 Lv.2", 6, 1)
        };

        private BasePage basePage;
        private float nextJobBoostAt;

        private bool CanWatchBaseCrystalAd => state == RunState.Ready && progress.baseOperations.welcomeBoostClaimed &&
            progress.baseOperations.boostAdDay != SupplyDay && AdsAvailable;

        private bool SpendBaseCrystals(int cost)
        {
            if (state != RunState.Ready || progress.baseOperations.crystals < cost)
                return false;
            progress.baseOperations.crystals -= cost;
            return true;
        }

        private void AccelerateBaseJob(int index, long now)
        {
            BaseJobProgress job = progress.baseOperations.jobs[index];
            if (job.readyAt <= now || !SpendBaseCrystals(JobRushCrystalCost))
                return;
            job.readyAt = now;
            SaveProgress();
        }

        private static long BaseNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private void InitializeBaseProgress()
        {
            if (progress.baseOperations == null)
                progress.baseOperations = new BaseProgress();
            BaseProgress data = progress.baseOperations;
            data.crystals = (int)Math.Min(int.MaxValue - WelcomeCrystalReward,
                Math.Max(0L, data.crystals) + Math.Max(0L, data.boosts) * ConstructionRushCrystalCost);
            data.boosts = 0;
            InitService(data);
            Array.Resize(ref data.jobs, BaseJobs.Length);
            for (int i = 0; i < data.jobs.Length; i++)
                if (data.jobs[i] == null)
                    data.jobs[i] = new BaseJobProgress();

            InitializeBaseSites(data);
            data.energy = Mathf.Clamp(data.energy, 0, DailyBaseEnergy);
            if (progress.clearedStages >= 1) data.reached |= BaseMilestone.ClearedFirst;
            if (progress.clearedStages >= 3) data.reached |= BaseMilestone.ClearedThird;
            if (progress.clearedStages >= 5) data.reached |= BaseMilestone.ClearedFifth;
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                if (CharacterRank(weapon) > 0) data.reached |= BaseMilestone.Upgraded;
                if (EquipmentRank(weapon) > 0) data.reached |= BaseMilestone.Equipped;
            }
        }

        private int AvailableBaseEnergy(string day) => progress.baseOperations.energyDay == day ?
            progress.baseOperations.energy : DailyBaseEnergy;

        private int ActiveCrewJob()
        {
            var jobs = progress.baseOperations.jobs;
            for (int i = 0; i < jobs.Length; i++)
                if (jobs[i].readyAt > 0 && jobs[i].WithCrew) return i;
            return -1;
        }

        private bool CanSendCrew(string day) => enableDutyCrew && GetBaseSite(BaseSite.Salvage).level > 0 &&
            progress.baseOperations.crewDay != day && ActiveCrewJob() < 0;

        private void DispatchBaseJob(int index, long now, string day, bool withCrew = false)
        {
            BaseProgress data = progress.baseOperations;
            BaseJobProgress jobState = data.jobs[index];
            BaseJob job = BaseJobs[index];
            int energy = AvailableBaseEnergy(day);
            if (state != RunState.Ready || jobState.readyAt > 0 || jobState.dispatchedDay == day ||
                energy < job.Energy || (withCrew && !CanSendCrew(day)))
                return;

            data.energy = energy - job.Energy;
            data.energyDay = day;
            jobState.dispatchedDay = day;
            jobState.readyAt = now + job.Seconds;
            LogDuty(Duty.Job);
            jobState.crewParts = withCrew ? job.CrewParts : 0;
            jobState.crewTraining = withCrew ? job.CrewTraining : 0;
            jobState.crewToStation = withCrew && index == 1 && GetBaseSite(BaseSite.Training).level == 0;
            if (withCrew) data.crewDay = day;
            // A second tap on the dispatch control must not immediately spend crystals.
            nextJobBoostAt = Time.unscaledTime + .65f;
            SaveProgress();
            mail.Add(stamp: true);
        }

        private void ClaimBaseJob(int index, long now)
        {
            BaseJobProgress jobState = progress.baseOperations.jobs[index];
            if (state != RunState.Ready || jobState.readyAt <= 0 || now < jobState.readyAt)
                return;

            int parts = BaseJobs[index].Parts + jobState.crewParts;
            int training = BaseJobs[index].Training + jobState.crewTraining;
            jobState.crewParts = jobState.crewTraining = 0;
            jobState.crewToStation = false;
            jobState.readyAt = 0;
            jobState.claimedDay = SupplyDay;
            RecordBaseMilestone(BaseMilestone.CompletedJob);
            CreditBaseReward(parts, training);
            mail.Add(stamp: false);
        }

        private void ClaimBaseSupply(string day)
        {
            if (state != RunState.Ready || progress.baseOperations.supplyClaimDay == day)
                return;

            progress.baseOperations.supplyClaimDay = day;
            CreditBaseReward(4, 0);
        }

        private bool BaseAchievementReady(BaseMilestone id) =>
            (progress.baseOperations.reached & id) != 0 && (progress.baseOperations.claimed & id) == 0;

        private void ClaimBaseAchievement(BaseAchievement achievement)
        {
            if (state != RunState.Ready || !BaseAchievementReady(achievement.Id))
                return;

            progress.baseOperations.claimed |= achievement.Id;
            CreditBaseReward(achievement.Parts, achievement.Training);
        }

        private void CreditBaseReward(int parts, int training)
        {
            progress.salvage += parts;
            progress.training += training;
            SaveProgress();
            PlayUiSound(UiSound.UpgradeConfirm);
        }

        private void RecordBaseMilestone(BaseMilestone milestone)
        {
            if (progress.baseOperations == null)
                InitializeBaseProgress();
            if (milestone == BaseMilestone.Repaired) LogDuty(Duty.Order);
            if (milestone == BaseMilestone.Upgraded || milestone == BaseMilestone.Equipped) LogDuty(Duty.Growth);
            progress.baseOperations.reached |= milestone;
        }

        private int BaseRewardCount(long now, string day)
        {
            BaseProgress data = progress.baseOperations;
            int count = data.supplyClaimDay == day ? 0 : 1;
            if (FreeSupplyReady) count++;
            foreach (BaseSiteProgress site in data.sites)
                if (site.upgradeAt > 0 && now >= site.upgradeAt) count++;
            foreach (BaseJobProgress job in data.jobs)
                if (job.readyAt > 0 && now >= job.readyAt)
                    count++;
            foreach (BaseAchievement achievement in BaseAchievements)
                if (BaseAchievementReady(achievement.Id))
                    count++;
            if (CurrentBaseTask() is BaseAchievement task && BaseAchievementReady(task.Id)) count++;
            if (DailyTaskReady) count++;
            if (SiteStock(BaseSite.Salvage, now) > 0) count++;
            if (SiteStock(BaseSite.Training, now) > 0) count++;
            return count;
        }

        private static string BaseRewardText(int parts, int training) =>
            training > 0 ? $"{parts} 烬钢  ·  {training} 战术芯片" : $"{parts} 烬钢";

        private void DrawBasePage(float footerY)
        {
            string day = SupplyDay;
            long now = BaseNow;
            if (basePage == BasePage.Notice)
            {
                DrawNotice(footerY);
                if(basePage!=BasePage.Notice) return;
            }
            else if (basePage == BasePage.Repairs)
                DrawServicePage(day);
            else if (basePage == BasePage.Activity)
                DrawBaseActivity();
            else if (basePage == BasePage.Construction)
            {
                DrawBaseSiteDetails(now);
            }
            else if (basePage == BasePage.Trials)
            {
                GUI.Label(new Rect(32, 318, 476, 56), "武器试验", homeStageTitleStyle);
                DrawButton(new Rect(32, 404, 476, 66), "赤隼试验", Mint, () => StartBaseTrial(StartCannonTrialFromMenu));
                DrawButton(new Rect(32, 487, 476, 66), "坠星试验", Mint, () => StartBaseTrial(StartMortarTrialFromMenu));
                DrawButton(new Rect(32, 570, 476, 66), "夜哨试验", Mint, () => StartBaseTrial(StartSniperTrial));
#if UNITY_EDITOR
                DrawButton(new Rect(32, 653, 476, 66), "赤隼战役对照", Steel,
                    () => StartBaseTrial(() => StartCampaignCannonComparison(CannonComparisonMode.ManualOptional)));
#endif
            }
            else
            {
                RoomButton(new Rect(32, 380, 112, 58), "经营委托", basePage == BasePage.Operations ? Mint : Steel,
                    () => basePage = BasePage.Operations);
                RoomButton(new Rect(153, 380, 112, 58), "任务指引", basePage == BasePage.Tasks ? Mint : Steel,
                    () => basePage = BasePage.Tasks);
                RoomButton(new Rect(274, 380, 112, 58), "战斗成就", basePage == BasePage.Achievements ? Mint : Steel,
                    () => basePage = BasePage.Achievements);
                RoomButton(new Rect(395, 380, 113, 58), "活动", Steel, () => EnterSupply(0));
                if (basePage == BasePage.Operations)
                    DrawBaseOperations(day, now);
                else if (basePage == BasePage.Tasks)
                    DrawTaskGuide();
                else
                    DrawBaseAchievements(BaseAchievements, footerY);
                if(!AutoGarden) RoomButton(new Rect(334, 913, 174, 48), "武器试验", Steel, () =>
                {
                    returningToTaskGuide = false;
                    guidedOperation = NoGuidedOperation;
                    basePage = BasePage.Trials;
                });
            }

            if(IsGardenRoom)
                RoomButton(new Rect(32,footerY,476,76),returningToTaskGuide?"返回任务指引":"返回村庄",Mint,LeaveBasePage,sound:UiSound.Back);
            else
                DrawButton(new Rect(32, footerY, 476, 80), returningToTaskGuide ? "返回任务指引" : "返回基地", Mint, LeaveBasePage, sound: UiSound.Back);
        }

        private void StartBaseTrial(Action start)
        {
            basePage = BasePage.None;
            start();
        }

        private void DrawBaseOperations(string day, long now)
        {
            RoomLabel(new Rect(32, 453, 260, 37), $"基地精力 {AvailableBaseEnergy(day)}/{DailyBaseEnergy}", labelStyle);
            RoomLabel(new Rect(283, 453, 225, 37), $"辉晶 {progress.baseOperations.crystals}", statusStyle);
            BaseProgress data = progress.baseOperations;
            RoomPanel(new Rect(32, 497, 476, 84), listPanelSkin);
            if (guidedOperation == GuidedSupply)
                Fill(new Rect(32, 497, 4, 84), Vibe20.Gold);
            RoomLabel(new Rect(48, 507, 295, 32), "每日物资", labelStyle);
            RoomLabel(new Rect(48, 540, 295, 31), "4 烬钢", captionStyle);
            bool supplyReady = data.supplyClaimDay != day;
            RoomButton(new Rect(347, 510, 145, 58), supplyReady ? "领取" : "已领取", Mint,
                () => ClaimBaseSupply(SupplyDay), supplyReady);

            int active = ActiveCrewJob();
            bool crewAvailable = CanSendCrew(day);
            string duty = active >= 0 ? (data.jobs[active].readyAt <= now ?
                "工程队已返回 · 请先领取同行奖励" : "工程队值班中 · " + BaseJobs[active].Name) :
                !enableDutyCrew ? "每日委托 · 每项可派遣一次" :
                GetBaseSite(BaseSite.Salvage).level == 0 ? "建成回收工坊后可派工程队同行" :
                data.crewDay == day ? "工程队今日已值班 · 明日恢复" :
                AvailableBaseEnergy(day) == 0 ? "今日委托已派完 · 明日恢复" :
                "工程队 1/1 · 每日可任选一项同行";
            RoomLabel(new Rect(40, 582, 460, 37), duty, captionStyle);
            for (int i = 0; i < BaseJobs.Length; i++)
            {
                int jobIndex = i;
                BaseJob job = BaseJobs[i];
                BaseJobProgress jobState = data.jobs[i];
                float y = 621 + i * 138;
                RoomPanel(new Rect(32, y, 476, 131), listPanelSkin);
                if (guidedOperation == i || jobState.WithCrew)
                    Fill(new Rect(32, y, 4, 131), Vibe20.Gold);
                bool pending = jobState.readyAt > 0;
                bool doneToday = !pending && jobState.dispatchedDay == day;
                bool canDispatch = !doneToday && AvailableBaseEnergy(day) >= job.Energy;
                bool offer = crewAvailable && canDispatch && !pending;
                RoomLabel(new Rect(48, y + 4, 288, 32), job.Name, labelStyle);
                RoomLabel(new Rect(48, y + 37, 288, 27), BaseRewardText(job.Parts, job.Training), captionStyle);
                if (jobState.WithCrew || offer)
                {
                    int extraParts = pending ? jobState.crewParts : job.CrewParts;
                    int extraTraining = pending ? jobState.crewTraining : job.CrewTraining;
                    string bonus = extraParts > 0 ? $"+{extraParts} 烬钢" : $"+{extraTraining} 战术芯片";
                    RoomLabel(new Rect(48, y + 65, 288, 26), $"工程队同行  {bonus}", captionStyle);
                }
                string timing = pending ? (jobState.readyAt > now ? $"剩余 {jobState.readyAt - now} 秒" : "委托完成 · 可领取") :
                    doneToday ? "今日奖励已领" : $"消耗 {job.Energy} 精力  ·  {job.Seconds} 秒";
                RoomLabel(new Rect(48, y + 94, 288, 28), timing, captionStyle);
                if (pending)
                {
                    bool ready = jobState.readyAt <= now;
                    bool canBoost = data.crystals >= JobRushCrystalCost && Time.unscaledTime >= nextJobBoostAt;
                    RoomButton(new Rect(347, y + 36, 145, 58), ready ? "领取" :
                        data.crystals >= JobRushCrystalCost ? $"加速 · {JobRushCrystalCost} 辉晶" : "进行中", Mint, () =>
                        {
                            long clickedAt = BaseNow;
                            if (clickedAt >= jobState.readyAt) ClaimBaseJob(jobIndex, clickedAt);
                            else AccelerateBaseJob(jobIndex, clickedAt);
                        }, ready || canBoost);
                }
                else
                {
                    string label = doneToday ? "今日完成" : !canDispatch ? "精力不足" : offer ? "普通派遣" : "派遣";
                    RoomButton(new Rect(347, y + (offer ? 8 : 36), 145, offer ? 53 : 58), label, Mint,
                        () => DispatchBaseJob(jobIndex, BaseNow, SupplyDay), canDispatch);
                    if (offer)
                        RoomButton(new Rect(347, y + 69, 145, 53), "带工程队", Steel,
                            () => DispatchBaseJob(jobIndex, BaseNow, SupplyDay, true));
                }
            }
        }

        private void DrawBaseAchievements(BaseAchievement[] entries, float footerY)
        {
            float stride = Mathf.Min(112f, (footerY - 459f) / entries.Length);
            for (int i = 0; i < entries.Length; i++)
            {
                BaseAchievement achievement = entries[i];
                float y = 450 + i * stride;
                bool claimed = (progress.baseOperations.claimed & achievement.Id) != 0;
                bool ready = BaseAchievementReady(achievement.Id);
                RoomPanel(new Rect(32, y, 476, stride - 4), listPanelSkin);
                RoomLabel(new Rect(48, y + 10, 290, 30), achievement.Name, labelStyle);
                RoomLabel(new Rect(48, y + 42, 292, 24), achievement.Goal, compactHudHintStyle);
                RoomLabel(new Rect(48, y + 72, 290, 24), BaseRewardText(achievement.Parts, achievement.Training), compactHudHintStyle);
                RoomButton(new Rect(347, y + 27, 145, 49), claimed ? "已领取" : ready ? "领取" : "未达成", Mint,
                    () => ClaimBaseAchievement(achievement), ready);
            }
        }
    }
}
