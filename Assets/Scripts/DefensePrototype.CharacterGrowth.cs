using System;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int MaxCharacterRank = 29;
        private bool choosingCharacterGrowth;
        private int growthWeapon;
        private bool showingEquipment;
        private int selectedEquipmentMode;
        private bool confirmingGrowthReset;

        private void EnsureCharacterRanks()
        {
            if (progress.characterRanks == null || progress.characterRanks.Length == 0)
            {
                progress.legacyCharacterRanks = Mathf.Clamp(progress.gunRank, 0, MaxWorkshopRank);
                progress.characterRanks = new[] { progress.legacyCharacterRanks, 0, 0 };
            }
            Array.Resize(ref progress.characterRanks, 3);
            Array.Resize(ref progress.extraLeavesPaid, 3);
            for (int i = 0; i < progress.characterRanks.Length; i++)
                progress.characterRanks[i] = Mathf.Clamp(progress.characterRanks[i], 0, MaxCharacterRank);
            Array.Resize(ref progress.equipmentRanks, 3);
            Array.Resize(ref progress.equipmentModes, 3);
            for (int i = 0; i < progress.equipmentRanks.Length; i++)
            {
                progress.equipmentRanks[i] = Mathf.Clamp(progress.equipmentRanks[i], 0, MaxEquipmentRank);
                progress.equipmentModes[i] = progress.equipmentModes[i] == 1 ? 1 : 0;
            }
            progress.legacyCharacterRanks = Mathf.Clamp(progress.legacyCharacterRanks, 0, progress.characterRanks[0]);
        }

        private int CharacterRank(int weapon) => progress.characterRanks != null && weapon >= 0 &&
            weapon < progress.characterRanks.Length ? progress.characterRanks[weapon] :
            weapon == PrecisionCannon ? progress.gunRank : 0;

        private static int LeafCost(int rank) => Mathf.Min(5,1+rank/2);

        private bool CanUpgradeCharacter(int weapon) => UnitOwned(weapon) && CharacterRank(weapon) < MaxCharacterRank &&
            progress.training >= LeafCost(CharacterRank(weapon)) && progress.salvage >= WorkshopCost(CharacterRank(weapon));

        private void OpenCharacterGrowth(int weapon, bool equipment)
        {
            if(AutoGarden)weapon=PrecisionCannon;
            growthWeapon = weapon;
            showingEquipment = equipment;
            selectedEquipmentMode = EquipmentMode(weapon);
            confirmingGrowthReset = false;
            choosingCharacterGrowth = true;
        }

        private void UpgradeCharacter(int weapon)
        {
            if(!UnitOwned(weapon))return;
            EnsureCharacterRanks();
            int rank = CharacterRank(weapon);
            int cost = WorkshopCost(rank);
            if (state != RunState.Ready || rank >= MaxCharacterRank || progress.training < LeafCost(rank) || progress.salvage < cost)
                return;

            progress.training -= LeafCost(rank);
            progress.extraLeavesPaid[weapon] += LeafCost(rank)-1;
            progress.salvage -= cost;
            progress.characterRanks[weapon]++;
            RecordBaseMilestone(BaseMilestone.Upgraded);
            SaveProgress();
        }

        private int CharacterRefund(int rank)
        {
            int amount = 0;
            for (int i = 0; i < rank; i++)
                amount += WorkshopCost(i);
            return amount;
        }

        private void ResetCharacter(int weapon)
        {
            EnsureCharacterRanks();
            if (state != RunState.Ready)
                return;
            int rank = CharacterRank(weapon);
            int legacy = weapon == PrecisionCannon ? progress.legacyCharacterRanks : 0;
            progress.salvage += CharacterRefund(rank);
            // Existing saves paid one leaf per non-legacy rank. Only refund surcharges actually paid.
            progress.training += rank - legacy + progress.extraLeavesPaid[weapon];
            progress.extraLeavesPaid[weapon] = 0;
            progress.characterRanks[weapon] = 0;
            if (weapon == PrecisionCannon)
                progress.legacyCharacterRanks = progress.gunRank = 0;
            confirmingGrowthReset = false;
            SaveProgress();
        }

        private void DrawFieldJournal(int weapon)
        {
            var (stamp, first, second) = weapon switch
            {
                PrecisionCannon => ("18:40", "末班车塞满了人，赤隼一路倒着开。", "车上的孩子说，它在给大家送行。"),
                MortarWeapon => ("21:15", "桥塌了。坠星把自己横在缺口里。", "到今天，背甲上还留着一排小鞋印。"),
                _ => ("03:06", "夜哨把灯闪了三下。山里也闪了三下。", "那辆失联的末班车，终于有了回音。")
            };
            Color previous = GUI.contentColor;
            GUI.contentColor = Amber;
            GUI.Label(new Rect(309, 527, 178, 35), "撤离夜  " + stamp, statusStyle);
            GUI.contentColor = previous;
            Fill(new Rect(51, 568, 3, 46), Amber);
            GUI.Label(new Rect(65, 562, 426, 30), first, journalStyle);
            GUI.Label(new Rect(65, 589, 426, 30), second, journalStyle);
        }

        private void DrawCharacterGrowth(float footerY)
        {
            GUI.Label(new Rect(33, 316, 476, 52), showingEquipment ? "装备改造" : "角色培养", homeStageTitleStyle);
            DrawButton(new Rect(366, 318, 142, 48), showingEquipment ? "角色培养" : "装备改造", Steel,
                () => OpenCharacterGrowth(growthWeapon, !showingEquipment));
            GUI.Label(new Rect(33, 371, 476, 42), $"烬钢 {progress.salvage}  战术芯片 {progress.training}", labelStyle);
            for (int i = PrecisionCannon; i <= SniperWeapon; i++)
            {
                int weapon = i;
                DrawButton(new Rect(32 + i * 162, 435, 152, 62),
                    $"{ControlWeaponName(i)} Lv.{CharacterRank(i) + 1}", i == growthWeapon ? Mint : Steel, () =>
                    {
                        OpenCharacterGrowth(weapon, showingEquipment);
                    });
            }

            if (!UnitOwned(growthWeapon))
            {
                DrawPanelSkin(new Rect(32,518,476,291),listPanelSkin);
                GUI.Label(new Rect(50,525,430,40),ControlWeaponName(growthWeapon)+" · 待招募",characterNameStyle);
                DrawFieldJournal(growthWeapon);
                GUI.Label(new Rect(50,650,430,42),UnitLock(growthWeapon)+" 后加入阵容",labelStyle);
                DrawGrowthBackButton(footerY);
                return;
            }
            if (showingEquipment)
            {
                DrawEquipmentPanel();
                DrawGrowthBackButton(footerY);
                return;
            }

            int rank = CharacterRank(growthWeapon);
            int cost = WorkshopCost(rank);
            DrawPanelSkin(new Rect(32, 518, 476, 291), listPanelSkin);
            string role = growthWeapon == PrecisionCannon ? "持续输出" : growthWeapon == MortarWeapon ? "范围输出" : "精英克制";
            GUI.Label(new Rect(50, 525, 258, 38), $"{ControlWeaponName(growthWeapon)} · {role}", characterNameStyle);
            DrawFieldJournal(growthWeapon);
            GUI.Label(new Rect(50, 624, 430, 31), $"伤害加成 +{rank * (2f / 23f):0.#%} · 主控与支援", captionStyle);
            GUI.Label(new Rect(50, 655, 430, 31), rank == MaxCharacterRank ? "等级已满" :
                $"升级消耗 {cost} 烬钢和 {LeafCost(rank)} 战术芯片", captionStyle);
            DrawButton(new Rect(50, 696, 199, 65), "升级", Mint, () => UpgradeCharacter(growthWeapon),
                rank < MaxCharacterRank && progress.training >= LeafCost(rank) && progress.salvage >= cost && !confirmingGrowthReset);
            DrawButton(new Rect(267, 696, 224, 65), confirmingGrowthReset ? "确认重置" : "免费重置", Amber, () =>
            {
                if (confirmingGrowthReset)
                    ResetCharacter(growthWeapon);
                else
                    confirmingGrowthReset = true;
            }, rank > 0);
            if (confirmingGrowthReset)
                GUI.Label(new Rect(50, 766, 430, 32), "退回该角色已投入的烬钢和战术芯片", captionStyle);

            DrawGrowthBackButton(footerY);
        }

        private void DrawGrowthBackButton(float footerY)
        {
            DrawButton(new Rect(32, footerY, 476, 80), returningToTaskGuide ? "返回任务指引" : "返回备战", Mint, CloseCharacterGrowth, sound: UiSound.Back);
        }

        private void CloseCharacterGrowth()
        {
            choosingCharacterGrowth = false;
            confirmingGrowthReset = false;
            if (returningToTaskGuide) LeaveBasePage();
        }
    }
}
