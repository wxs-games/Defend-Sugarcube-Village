using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private bool returningToTaskGuide;
        private const int GuidedSupply = -1;
        private const int NoGuidedOperation = -2;
        private int guidedOperation = NoGuidedOperation;

        private BaseAchievement? CurrentBaseTask()
        {
            BaseProgress data = progress.baseOperations;
            foreach (BaseAchievement task in BaseTasks)
                if (task.Id == data.trackedTask && (data.claimed & task.Id) == 0)
                    return task;
            foreach (BaseAchievement task in BaseTasks)
                if ((progress.baseOperations.claimed & task.Id) == 0)
                    return task;
            return null;
        }

        private int DailyTaskJob => (int)(BaseNow / 86400L % BaseJobs.Length);

        private bool DailyTaskReady
        {
            get
            {
                BaseProgress data = progress.baseOperations;
                return data.dailyTaskClaimDay != SupplyDay && data.jobs[DailyTaskJob].claimedDay == SupplyDay;
            }
        }

        private void ClaimDailyTask()
        {
            if (state != RunState.Ready || !DailyTaskReady)
                return;

            progress.baseOperations.dailyTaskClaimDay = SupplyDay;
            CreditBaseReward(3, 0);
        }

        private void FollowBaseTask(BaseMilestone id)
        {
            switch (id)
            {
                case BaseMilestone.BuiltSalvage:
                    if (progress.clearedStages < 1) goto case BaseMilestone.ClearedFirst;
                    if (progress.salvage < BaseSiteBuildCosts[(int)BaseSite.Salvage] &&
                        progress.baseOperations.supplyClaimDay != SupplyDay)
                        OpenTaskOperations(GuidedSupply);
                    else
                        OpenTaskSite(BaseSite.Salvage);
                    break;
                case BaseMilestone.Repaired:
                    returningToTaskGuide = true;
                    serviceTab=1;
                    basePage = BasePage.Repairs;
                    break;
                case BaseMilestone.CompletedJob:
                    OpenTaskOperations(progress.baseOperations.jobs[1].readyAt > 0 ? 1 : 0);
                    break;
                case BaseMilestone.BuiltTraining:
                    OpenTaskSite(BaseSite.Training);
                    break;
                case BaseMilestone.ImprovedSite:
                    OpenTaskSite(BaseSite.Command);
                    break;
                case BaseMilestone.Upgraded:
                case BaseMilestone.Equipped:
                    int weapon = AutoGarden ? PrecisionCannon : stageIndex == 0 ? openingWeapon : requestedWeapon;
                    basePage = BasePage.None;
                    returningToTaskGuide = true;
                    OpenCharacterGrowth(weapon, id == BaseMilestone.Equipped);
                    break;
                case BaseMilestone.ClearedFirst:
                    stageIndex = 0;
                    basePage = BasePage.None;
                    GardenAdventure();
                    break;
            }
        }

        private void OpenTaskOperations(int operation)
        {
            returningToTaskGuide = true;
            basePage = BasePage.Operations;
            guidedOperation = operation;
        }

        private void OpenTaskSite(BaseSite site)
        {
            selectedBaseSite = site;
            returningToTaskGuide = true;
            basePage = BasePage.Construction;
        }

        private void LeaveBasePage()
        {
            receiptCount = 0;
            basePage = returningToTaskGuide ? BasePage.Tasks : BasePage.None;
            returningToTaskGuide = false;
            guidedOperation = NoGuidedOperation;
        }

        private int guidePage = -1;

        private void DrawObjectiveList()
        {
            int first = guidePage * 3;
            for (int i = first; i < Mathf.Min(first + 3, BaseTasks.Length); i++)
            {
                BaseAchievement task = BaseTasks[i];
                bool claimed = (progress.baseOperations.claimed & task.Id) != 0;
                bool ready = BaseAchievementReady(task.Id);
                float y = 456 + 117 * (i - first);
                RoomPanel(new Rect(32, y, 476, 109), listPanelSkin);
                RoomLabel(new Rect(46, y+6, 300, 35), ObjectiveNames[i], labelStyle);
                RoomLabel(new Rect(46, y+53, 440, 25), task.Goal, captionStyle);
                RoomLabel(new Rect(46, y+76, 440, 26), BaseRewardText(task.Parts, task.Training), captionStyle);
                RoomButton(new Rect(358, y+8, 138, 50), claimed ? "已领取" : ready ? "领取" : "追踪", Mint, () =>
                {
                    if (ready) ClaimBaseAchievement(task);
                    else
                    {
                        progress.baseOperations.trackedTask = task.Id;
                        SaveProgress();
                        guidePage = -1;
                        LeaveBasePage();
                    }
                }, !claimed);
            }
            RoomButton(new Rect(32, 826, 135, 55), "上一页", Steel, () => guidePage--, guidePage > 0);
            RoomButton(new Rect(178, 826, 184, 55), "当前与每日", Mint, () => guidePage = -1);
            RoomButton(new Rect(373, 826, 135, 55), "下一页", Steel, () => guidePage++, first + 3 < BaseTasks.Length);
        }

        private void DrawTaskGuide()
        {
            if (guidePage >= 0)
            {
                DrawObjectiveList();
                return;
            }
            RoomButton(new Rect(300, 852, 208, 48), "全部主线", Mint, () => guidePage = 0);
            RoomButton(new Rect(32, 852, 254, 52), "恢复任务卡位置", Steel, ResetTaskPosition);
            BaseAchievement? current = CurrentBaseTask();
            RoomPanel(new Rect(32, 457, 476, 202), listPanelSkin);
            RoomLabel(new Rect(48, 468, 421, 31), "当前任务", captionStyle);
            if (current is BaseAchievement task)
            {
                RoomLabel(new Rect(48, 506, 440, 40), task.Name, labelStyle);
                RoomLabel(new Rect(48, 550, 440, 30), task.Goal, captionStyle);
                bool ready = BaseAchievementReady(task.Id);
                RoomLabel(new Rect(48, 598, 264, 40), BaseRewardText(task.Parts, task.Training), captionStyle);
                RoomButton(new Rect(337, 590, 153, 51), ready ? "领取并继续" : "查看任务", Mint,
                    () =>
                    {
                        if (BaseAchievementReady(task.Id))
                            ClaimBaseAchievement(task);
                        else
                            FollowBaseTask(task.Id);
                    });
            }
            else
            {
                RoomLabel(new Rect(48, 520, 440, 42), "村庄任务已完成", labelStyle);
                RoomLabel(new Rect(48, 571, 440, 35), "每日仍可接到新的委托任务", captionStyle);
            }

            BaseProgress data = progress.baseOperations;
            RoomPanel(new Rect(32, 674, 476, 165), listPanelSkin);
            RoomLabel(new Rect(48, 683, 440, 31), "每日任务", captionStyle);
            RoomLabel(new Rect(48, 717, 440, 40), $"领取「{BaseJobs[DailyTaskJob].Name}」", labelStyle);
            RoomLabel(new Rect(48, 773, 260, 42), "奖励 3 烬钢", captionStyle);
            bool claimed = data.dailyTaskClaimDay == SupplyDay;
            bool dailyReady = DailyTaskReady;
            RoomButton(new Rect(337, 770, 153, 51), claimed ? "已领取" : dailyReady ? "领取" : "前往", Mint, () =>
            {
                if (DailyTaskReady)
                    ClaimDailyTask();
                else
                    OpenTaskOperations(DailyTaskJob);
            }, !claimed);
        }
    }
}
