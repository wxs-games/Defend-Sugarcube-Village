using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Each path runs from the west socket to the east socket. Unused tiles are decoys.
        private static readonly int[][] RepairPaths = {
            new[] { 0, 1, 4, 7, 8 }, new[] { 0, 3, 6, 7, 4, 5, 8 },
            new[] { 0, 1, 2, 5, 4, 3, 6, 7, 8 }
        };
        private static readonly string[] RepairNames = { "工坊供电", "训练场通信", "仓库照明" };
        private const int North = 1, East = 2, South = 4, West = 8;
        private int RepairsDone(string day) => progress.baseOperations.repairDay == day
            ? Mathf.Clamp(progress.baseOperations.repairCount, 0, RepairPaths.Length) : 0;
        private int RepairParts => 4 + Mathf.Max(0, GetBaseSite(BaseSite.Salvage).level - 1);

        private static int RepairDirection(int delta) =>
            delta == 1 ? East : delta == -1 ? West : delta == 3 ? South : North;

        private static int RepairSolution(int[] path, int tile)
        {
            int i = System.Array.IndexOf(path, tile);
            if (i < 0) return North | East;
            return (i == 0 ? West : RepairDirection(path[i - 1] - tile)) |
                   (i == path.Length - 1 ? East : RepairDirection(path[i + 1] - tile));
        }

        private static int RotateWire(int mask) => (mask << 1 & 15) | (mask >> 3);

        private static long InitialWires(string day, int order)
        {
            int seed = order;
            foreach (char c in day) seed = unchecked(seed * 31 + c);
            var random = new System.Random(seed);
            long wires = 0;
            for (int tile = 0; tile < 9; tile++)
            {
                int wire = RepairSolution(RepairPaths[order], tile);
                int turns = tile == 0 ? 1 : random.Next(4);
                while (turns-- > 0) wire = RotateWire(wire);
                wires |= (long)wire << (tile * 4);
            }
            return wires;
        }

        private long OrderWires(string day, int order)
        {
            BaseProgress data = progress.baseOperations;
            return data.repairDay == day && data.wires != 0 ? data.wires : InitialWires(day, order);
        }

        private static int WireAt(long wires, int tile) => (int)(wires >> (tile * 4)) & 15;

        private static bool TracePower(long wires, out int lit)
        {
            lit = 0;
            int tile = 0, incoming = West;
            while ((lit & (1 << tile)) == 0)
            {
                int wire = WireAt(wires, tile);
                if ((wire & incoming) == 0) return false;
                lit |= 1 << tile;
                switch (wire ^ incoming)
                {
                    case East:
                        if (tile % 3 == 2) return tile == 8;
                        tile++; incoming = West; break;
                    case West:
                        if (tile % 3 == 0) return false;
                        tile--; incoming = East; break;
                    case North:
                        if (tile < 3) return false;
                        tile -= 3; incoming = South; break;
                    case South:
                        if (tile >= 6) return false;
                        tile += 3; incoming = North; break;
                    default: return false;
                }
            }
            return false;
        }

        private void RepairAction(string day, int order, int tile, bool takeTraining = false)
        {
            if (state != RunState.Ready || day != SupplyDay || order != RepairsDone(day) ||
                order >= RepairPaths.Length) return;
            BaseProgress data = progress.baseOperations;
            long wires = OrderWires(day, order);
            bool solved = TracePower(wires, out _);
            if (solved != (tile == -1)) return;
            data.repairDay = day;
            data.repairCount = order;
            if (solved)
            {
                data.wires = 0;
                data.repairCount++;
                if (data.repairCount == RepairPaths.Length) data.crystals += 2;
                RecordBaseMilestone(BaseMilestone.Repaired);
                CreditBaseReward(takeTraining ? 0 : RepairParts, takeTraining ? 1 : 0);
                return;
            }
            int replacement = 0;
            if (tile == -2)
            {
                foreach (int step in RepairPaths[order])
                {
                    replacement = RepairSolution(RepairPaths[order], step);
                    if (WireAt(wires, step) == replacement) continue;
                    tile = step;
                    break;
                }
            }
            else replacement = RotateWire(WireAt(wires, tile));
            if (tile < 0 || tile >= 9) return;
            int shift = tile * 4;
            data.wires = (wires & ~(15L << shift)) | ((long)replacement << shift);
            SaveProgress();
        }

        private void DrawRepairOrders(string day)
        {
            int order = RepairsDone(day);
            int weapon = PrecisionCannon;
            int rank = CharacterRank(weapon);
            int leaves = Mathf.Max(0,LeafCost(rank)-progress.training);
            int missing = Mathf.Max(0, WorkshopCost(rank) - progress.salvage);
            string need = rank >= MaxCharacterRank ? "已满级" : CanUpgradeCharacter(weapon) ? "可升级" :
                (missing > 0 ? $"缺 {missing} 方糖  " : "") + (leaves > 0 ? $"缺 {leaves} 绿叶" : "");

            RoomPanel(new Rect(32, 336, 476, 84), hudPanelSkin);
            RoomLabel(new Rect(48, 339, 444, 35), $"出战 {ScoutName} Lv.{rank + 1}  ·  {need}", labelStyle);
            RoomLabel(new Rect(48, 374, 444, 32), $"方糖 {progress.salvage}  绿叶 {progress.training}  蜜滴 {progress.baseOperations.crystals}", captionStyle);
            if (order == RepairPaths.Length)
            {
                RoomPanel(new Rect(32, 454, 476, 242), listPanelSkin);
                RoomLabel(new Rect(50, 485, 430, 48), "全部交付  ·  额外获得 2 蜜滴", labelStyle);
                RoomLabel(new Rect(50, 551, 430, 37), "明日刷新订单，蜜滴可用于加速建造和委托。", captionStyle);
                RoomButton(new Rect(50, 607, 440, 62), "培养米洛", Mint, () => {
                    basePage = BasePage.None;
                    OpenCharacterGrowth(weapon, false);
                });
                return;
            }
            long wires = OrderWires(day, order);
            bool solved = TracePower(wires, out int lit);
            RoomLabel(new Rect(32, 431, 302, 40), $"0{order + 1}   {RepairNames[order]}", labelStyle);
            if (!solved)
                RoomButton(new Rect(333, 429, 175, 49), "帮我接一格", Steel, () => RepairAction(day, order, -2));
            RoomLabel(new Rect(32, 481, 476, 34), solved ? "供电恢复！选择一份报酬即可交付。" : "点击旋转线路，把左上电源接到右下终端。", captionStyle);
            RoomPanel(new Rect(32, 527, 476, 319), listPanelSkin);
            Fill(new Rect(63, 580, 57, 12), Vibe20.Mint);
            Fill(new Rect(420, 780, 57, 12), solved ? Vibe20.Mint : Vibe20.Gold);
            RoomLabel(new Rect(52, 534, 66, 38), "电源", homeWeaponCaptionStyle);
            RoomLabel(new Rect(422, 729, 66, 38), "终端", homeWeaponCaptionStyle);
            for (int i = 0; i < 9; i++)
            {
                int tile = i, mask = WireAt(wires, i);
                Color color = (lit & (1 << i)) != 0 ? (Color)Vibe20.Mint : (Color)Vibe20.Ivory;
                Rect area = new Rect(122 + 100 * (i % 3), 538 + 100 * (i / 3), 96, 96);
                DrawButton(area, "", Steel, () => RepairAction(day, order, tile), !solved, null, face => {
                    if (Event.current.type != EventType.Repaint) return;
                    float x = face.center.x, y = face.center.y;
                    if ((mask & North) != 0) Fill(new Rect(x-6,y-48,12,48),color);
                    if ((mask & South) != 0) Fill(new Rect(x-6,y,12,48),color);
                    if ((mask & West) != 0) Fill(new Rect(x-48,y-6,48,12),color);
                    if ((mask & East) != 0) Fill(new Rect(x,y-6,48,12),color);
                    Fill(new Rect(x-12,y-12,24,24),color);
                    Fill(new Rect(x-5,y-5,10,10),Vibe20.Navy);
                });
            }
            RoomLabel(new Rect(32, 851, 476, 40), "报酬二选一   ·   今日完成 3 单额外送 2 蜜滴", captionStyle);
            RoomButton(new Rect(32, 899, 230, 64), $"领取 {RepairParts} 方糖", Mint, () => RepairAction(day, order, -1), solved);
            RoomButton(new Rect(278, 899, 230, 64), "领取 1 绿叶", Mint, () => RepairAction(day, order, -1, true), solved);
        }
    }
}
