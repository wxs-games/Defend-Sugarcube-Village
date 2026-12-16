using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int MaxEquipmentRank = 3;
        private const int FirepowerMode = 0;
        private const int ReloadMode = 1;

        private int EquipmentRank(int weapon) => progress.equipmentRanks != null &&
            weapon >= 0 && weapon < progress.equipmentRanks.Length ? progress.equipmentRanks[weapon] : 0;

        private int EquipmentMode(int weapon) => progress.equipmentModes != null &&
            weapon >= 0 && weapon < progress.equipmentModes.Length ? progress.equipmentModes[weapon] : FirepowerMode;

        private float EquipmentDamageMultiplier(int weapon) => !WeaponTrialActive && EquipmentMode(weapon) == FirepowerMode
            ? 1f + EquipmentRank(weapon) * 0.06f : 1f;

        private float EquipmentIntervalMultiplier(int weapon) => !WeaponTrialActive && EquipmentMode(weapon) == ReloadMode
            ? 1f - EquipmentRank(weapon) * 0.05f : 1f;

        private static int EquipmentCost(int rank) => 10 + rank * 6;

        private static string EquipmentModeName(int mode) => mode == ReloadMode ? "快速供弹" : "火力校准";

        private static string EquipmentEffect(int rank, int mode) => mode == ReloadMode
            ? $"射击间隔 -{rank * 5}%" : $"伤害 +{rank * 6}%";

        private void ImproveEquipment(int weapon, int mode)
        {
            if (!UnitOwned(weapon) || state != RunState.Ready || mode < FirepowerMode || mode > ReloadMode ||
                weapon < PrecisionCannon || weapon > SniperWeapon)
                return;

            int rank = EquipmentRank(weapon);
            int cost = EquipmentCost(rank);
            if (rank == MaxEquipmentRank || progress.salvage < cost)
                return;

            progress.salvage -= cost;
            progress.equipmentRanks[weapon]++;
            RecordBaseMilestone(BaseMilestone.Equipped);
            progress.equipmentModes[weapon] = mode;
            SaveProgress();
        }

        private void EquipMode(int weapon, int mode)
        {
            if (state != RunState.Ready || EquipmentRank(weapon) == 0 || mode < FirepowerMode || mode > ReloadMode)
                return;

            progress.equipmentModes[weapon] = mode;
            SaveProgress();
        }

        private void DrawEquipmentPanel()
        {
            int weapon = growthWeapon;
            int rank = EquipmentRank(weapon);
            int equipped = EquipmentMode(weapon);
            int cost = EquipmentCost(rank);
            DrawPanelSkin(new Rect(32, 518, 476, 338), listPanelSkin);
            GUI.Label(new Rect(50, 531, 440, 42), rank == 0 ? "武器组件 · 未安装" : $"武器组件 · {rank}/{MaxEquipmentRank} 级", labelStyle);
            for (int mode = FirepowerMode; mode <= ReloadMode; mode++)
            {
                int choice = mode;
                string status = rank > 0 && mode == equipped ? " · 已装备" : "";
                DrawButton(new Rect(50, 584 + mode * 57, 440, 48), EquipmentModeName(mode) + status,
                    mode == selectedEquipmentMode ? Mint : Steel, () => selectedEquipmentMode = choice);
            }

            string effect = rank == MaxEquipmentRank ? EquipmentEffect(rank, selectedEquipmentMode) :
                rank == 0 ? $"安装后 {EquipmentEffect(1, selectedEquipmentMode)}" :
                $"{EquipmentEffect(rank, selectedEquipmentMode)} → {EquipmentEffect(rank + 1, selectedEquipmentMode)}";
            GUI.Label(new Rect(50, 704, 440, 32), effect + " · 主控与支援", captionStyle);
            DrawButton(new Rect(50, 753, 211, 60), rank == 0 ? $"安装 · {cost} 烬钢" :
                rank == MaxEquipmentRank ? "已满级" : $"改造 · {cost} 烬钢", Mint,
                () => ImproveEquipment(weapon, selectedEquipmentMode), rank < MaxEquipmentRank && progress.salvage >= cost);
            if (rank > 0)
                DrawButton(new Rect(276, 753, 214, 60), selectedEquipmentMode == equipped ? "当前装备" : "切换 · 免费",
                    Steel, () => EquipMode(weapon, selectedEquipmentMode), selectedEquipmentMode != equipped);
        }
    }
}
