using System;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private enum BaseSite { Command, Salvage, Training, Storage, Lookout, Crops, Post }

        [Serializable]
        private sealed class BaseSiteProgress
        {
            public int level;
            public int stock;
            public long stockAt;
            public long upgradeAt;
            public long dockStartedMs;
            public int shipment;
            // Zero preserves continuous production on existing saves. -1 means finished.
            public int batchesLeft;
        }

        private const int BaseMaxSiteLevel = 3;
        private static readonly string[] BaseSiteNames = { "指挥中心", "回收工坊", "训练场", "物资仓库", "任务指引", "补给站", "基地事务" };
        private static readonly int[] BaseSiteBuildCosts = { 0, 4, 8, 8, 0, 0, 0 };
        private BaseSite selectedBaseSite;

        private void InitializeBaseSites(BaseProgress data)
        {
            bool legacy = data.sites != null && data.sites.Length == 4;
            Array.Resize(ref data.sites, BaseSiteNames.Length);
            for (int i = 0; i < data.sites.Length; i++)
            {
                if (data.sites[i] == null)
                    data.sites[i] = new BaseSiteProgress { level = legacy && i >= (int)BaseSite.Lookout ? 1 : 0 };

                BaseSiteProgress site = data.sites[i];
                site.level = Mathf.Clamp(site.level, 0, BaseMaxSiteLevel);
                site.stock = Mathf.Max(0, site.stock);
                if (site.level > 0 && BaseSiteProduces((BaseSite)i) && site.stockAt <= 0)
                    site.stockAt = BaseNow;
            }
            var hall = data.sites[(int)BaseSite.Command];
            hall.level = Mathf.Max(1, hall.level);
            if (data.sites[(int)BaseSite.Salvage].level > 0) data.reached |= BaseMilestone.BuiltSalvage;
            if (data.sites[(int)BaseSite.Training].level > 0) data.reached |= BaseMilestone.BuiltTraining;
            foreach (BaseSiteProgress site in data.sites)
                if (site.level >= 2) data.reached |= BaseMilestone.ImprovedSite;
        }

        private BaseSiteProgress GetBaseSite(BaseSite site) => progress.baseOperations.sites[(int)site];

        private static bool BaseSiteProduces(BaseSite site) => site is BaseSite.Salvage or BaseSite.Training;
        private static int SiteBatchSeconds(BaseSite site) => site == BaseSite.Salvage ? 7200 : 14400;
        private static int SiteBatchStock(BaseSite site, int level) => site == BaseSite.Salvage ? level + 1 : level;
        private static string SiteResource(BaseSite site) => site == BaseSite.Salvage ? "烬钢" : "战术芯片";

        private int SiteCapacity(BaseSite site)
        {
            int level = GetBaseSite(site).level;
            int storage = GetBaseSite(BaseSite.Storage).level;
            return site == BaseSite.Salvage ? 8 + (level - 1) * 4 + storage * 4 : 3 + level - 1 + storage;
        }

        private readonly struct ProductionState
        {
            public readonly int Stock, Remaining, Capacity;
            public readonly long BatchStart;
            public bool Running => Remaining >= 0 && Stock < Capacity;
            public ProductionState(int stock, int remaining, int capacity, long start)
            {
                Stock = stock;
                Remaining = remaining;
                Capacity = capacity;
                BatchStart = start;
            }
        }

        private ProductionState ProductionAt(BaseSite site, long now)
        {
            BaseSiteProgress data = GetBaseSite(site);
            if (data.level == 0 || !BaseSiteProduces(site)) return default;
            int seconds = SiteBatchSeconds(site);
            int yield = SiteBatchStock(site, data.level);
            int capacity = SiteCapacity(site);
            int stock = Mathf.Min(data.stock, capacity);
            int remaining = data.batchesLeft;
            long start = data.stockAt > 0 ? data.stockAt : now;
            int space = (capacity - stock + yield - 1) / yield;
            int batches = (int)Math.Min(space, Math.Max(0, now - start) / seconds);
            if (remaining != 0) batches = Mathf.Clamp(batches, 0, Mathf.Max(0, remaining));
            stock = Mathf.Min(capacity, stock + batches * yield);
            if (remaining > 0) remaining = remaining == batches ? -1 : remaining - batches;
            // A full store or a completed run cannot bank elapsed time.
            start = stock == capacity || remaining < 0 ? now : start + batches * seconds;
            return new ProductionState(stock, remaining, capacity, start);
        }

        private int SiteStock(BaseSite site, long now) => ProductionAt(site, now).Stock;

        private void UpdateSiteStock(BaseSite site, long now)
        {
            BaseSiteProgress data = GetBaseSite(site);
            if (data.level == 0) return;
            var result = ProductionAt(site, now);
            data.stock = result.Stock;
            data.batchesLeft = result.Remaining;
            data.stockAt = result.BatchStart;
        }

        private void SetProductionRun(BaseSite site, int batches, long now)
        {
            if (state != RunState.Ready || !BaseSiteProduces(site) || GetBaseSite(site).level == 0) return;
            UpdateSiteStock(site, now);
            GetBaseSite(site).batchesLeft = batches;
            SaveProgress();
        }

        private void DrawProductionRun(BaseSite site, long now)
        {
            var run = ProductionAt(site, now);
            RoomPanel(new Rect(32, 704, 476, 210), listPanelSkin);
            string mode = run.Remaining < 0 ? "已完成" : run.Remaining == 0 ? "连续生产" : $"剩余 {run.Remaining} 批";
            RoomLabel(new Rect(48, 713, 445, 35), $"生产队列  ·  {mode}", labelStyle);
            int seconds = SiteBatchSeconds(site);
            long left = Math.Max(0, run.BatchStart + seconds - now);
            string timing = run.Stock >= run.Capacity ? "满仓停机 · 领取后释放容量" :
                run.Remaining < 0 ? "本轮结束 · 选择批次重新开工" :
                $"下批 +{Math.Min(run.Capacity-run.Stock,SiteBatchStock(site,GetBaseSite(site).level))} {SiteResource(site)}    {left/3600:00}:{left/60%60:00}:{left%60:00}";
            RoomLabel(new Rect(48, 750, 443, 35), timing, captionStyle);

            float filled = run.Running ? Mathf.Clamp01(1 - (float)left / seconds) : 1;
            RoomMeter(new Rect(48,791,444,9),filled);
            for (int i = 0; i < 3; i++)
            {
                int count = i == 2 ? 0 : 1 + i * 2;
                bool selected = run.Remaining == count;
                RoomButton(new Rect(48 + 151*i, 815, 141, 57), count == 0 ? "连续生产" : $"做 {count} 批",
                    selected ? Mint : Steel, () => SetProductionRun(site, count, BaseNow));
            }
            RoomLabel(new Rect(48, 876, 444, 30), "切换保留本批进度，满仓暂停计时", captionStyle);
        }

        private BaseSite receiptSource;
        private int receiptCount, receiptBefore, receiptAfter;
        private double receiptStarted;
        private bool InWarehouse => basePage == BasePage.Construction && selectedBaseSite == BaseSite.Storage;
        private bool WarehouseReceiptVisible => InWarehouse && receiptCount > 0;
        private int WarehouseLedgerFrame => WarehouseReceiptVisible ?
            Mathf.Clamp((int)((GardenClock - receiptStarted) * 30 + .0001), 0, 29) : 0;

        private void DrawWarehouse(long now)
        {
            RoomPanel(new Rect(32, 431, 476, 256), listPanelSkin);
            if (WarehouseReceiptVisible)
            {
                RoomLabel(new Rect(48, 442, 214, 41), $"实收 {SiteResource(receiptSource)} +{receiptCount}", labelStyle);
                RoomLabel(new Rect(233, 442, 257, 41), $"持有  {receiptBefore} → {receiptAfter}", statusStyle);
            }
            else
            {
                RoomLabel(new Rect(48, 442, 175, 41), "收货单", labelStyle);
                string summary = dockActive ? (DockSecondsLeft() > 0 ? "运输中" : "待签收") +
                    $"  ·  {SiteResource(dockSource)} {GetBaseSite(dockSource).shipment}" :
                    SiteStock(BaseSite.Salvage, now) + SiteStock(BaseSite.Training, now) > 0 ? "可直接自取" : "暂无来货";
                RoomLabel(new Rect(201, 442, 289, 41), summary, statusStyle);
            }
            for (int i = 0; i < 2; i++)
            {
                BaseSite site = i == 0 ? BaseSite.Salvage : BaseSite.Training;
                var run = ProductionAt(site, now);
                float y = 496 + i * 92;
                bool inbound = dockActive && dockSource == site;
                int shipment = inbound ? GetBaseSite(site).shipment : 0;
                string stock = run.Capacity == 0 ? "待建造" : $"库存 {run.Stock}/{run.Capacity}";
                RoomIcon(new Rect(48,y+5,36,38),i);
                RoomLabel(new Rect(93, y-3, 224, 28), RoomNames[(int)site], captionStyle);
                string detail = inbound ? $"本批 {shipment}   ·   {stock}" : stock;
                RoomLabel(new Rect(93, y+22, 222, 28), detail, compactHudHintStyle);
                RoomMeter(new Rect(50,y+56,244,7),run.Capacity>0?(float)run.Stock/run.Capacity:0);
                DrawStockAction(site, new Rect(322,y,168,56), run.Stock);
            }
        }

        private int BuildSiteCost(BaseSite site, int level) =>
            level == 0 ? BaseSiteBuildCosts[(int)site] : site == BaseSite.Command ? 8 + 8 * level : 6 + 6 * level;

        private bool CanBuildSite(BaseSite site)
        {
            int level = GetBaseSite(site).level;
            if (level == 0 && progress.clearedStages < BuildAfter[(int)site]) return false;
            return GetBaseSite(site).upgradeAt <= 0 && level < BaseMaxSiteLevel && (site == BaseSite.Command || level < GetBaseSite(BaseSite.Command).level);
        }

        private void ImproveBaseSite(BaseSite site, long now)
        {
            int level = GetBaseSite(site).level;
            int cost = BuildSiteCost(site, level);
            if (state != RunState.Ready || !CanBuildSite(site) || progress.salvage < cost)
                return;

            progress.salvage -= cost;
            BaseSiteProgress data = GetBaseSite(site);
            if (level > 0)
            {
                data.upgradeAt = now + 180 * level;
                SaveProgress();
                return;
            }
            ApplyBaseSiteUpgrade(site, now);
        }

        private void CompleteBaseSiteUpgrade(BaseSite site, long now, bool accelerate)
        {
            BaseSiteProgress data = GetBaseSite(site);
            if (state != RunState.Ready || data.upgradeAt <= 0 ||
                (now < data.upgradeAt && (!accelerate || !SpendBaseCrystals(ConstructionRushCrystalCost))))
                return;

            ApplyBaseSiteUpgrade(site, now);
        }

        private void ApplyBaseSiteUpgrade(BaseSite site, long now)
        {
            if (site == BaseSite.Storage || BaseSiteProduces(site))
            {
                UpdateSiteStock(BaseSite.Salvage, now);
                UpdateSiteStock(BaseSite.Training, now);
            }

            BaseSiteProgress data = GetBaseSite(site);
            int level = data.level;
            data.upgradeAt = 0;
            data.level++;
            LogDuty(Duty.Growth);
            if (basePage == BasePage.Construction && !returningToTaskGuide)
            {
                basePage = BasePage.None;
                builtSite = site;
                builtAt = Time.unscaledTime;
            }
            if (level == 0 && BaseSiteProduces(site))
            {
                data.stock = SiteBatchStock(site, data.level);
                data.stockAt = now;
            }

            if (site == BaseSite.Salvage) RecordBaseMilestone(BaseMilestone.BuiltSalvage);
            if (site == BaseSite.Training) RecordBaseMilestone(BaseMilestone.BuiltTraining);
            if (data.level >= 2) RecordBaseMilestone(BaseMilestone.ImprovedSite);
            SaveProgress();
            PlayUiSound(UiSound.UpgradeConfirm);
            if (site == BaseSite.Salvage && level == 0) StartStory(VillageStory.Rivet);
        }

        private int ClaimSiteStock(BaseSite site, long now)
        {
            if (state != RunState.Ready || !BaseSiteProduces(site) || SiteStock(site, now) <= 0)
                return 0;

            bool delivery = dockActive && dockSource == site;
            if (delivery && DockSecondsLeft() > 0) return 0;
            UpdateSiteStock(site, now);
            var data = GetBaseSite(site);
            int earned = delivery ? Mathf.Min(data.stock, data.shipment) : data.stock;
            if (earned <= 0) return 0;
            int before = site == BaseSite.Salvage ? progress.salvage : progress.training;
            if (delivery) FinishPorterDelivery();
            data.stock -= earned;
            data.shipment = 0;
            data.dockStartedMs = 0;
            if (delivery)
            {
                pickupStarted = Time.unscaledTime;
                dockActive = false;
            }
            CreditBaseReward(site == BaseSite.Salvage ? earned : 0, site == BaseSite.Training ? earned : 0);
            // A receipt is presentation only. It cannot grant resources, even
            // if the player leaves while the clerk is still checking the slip.
            if (InWarehouse)
            {
                receiptSource = site;
                receiptCount = earned;
                receiptBefore = before;
                receiptAfter = site == BaseSite.Salvage ? progress.salvage : progress.training;
                receiptStarted = GardenClock;
            }
            return earned;
        }

        private void DrawCommandFacilities()
        {
            RoomPanel(new Rect(32, 697, 476, 275), listPanelSkin);
            RoomLabel(new Rect(50,706,436,38), "基地设施",labelStyle);
            LoadGardenPlots();
            for(int i=1;i<BaseSiteNames.Length;i++)
            {
                BaseSite target=(BaseSite)i;
                int level=GetBaseSite(target).level;
                float x=40+((i-1)%2)*234, y=750+((i-1)/2)*70;
                GardenBox(new Rect(x,y,226,59),new Color32(247,215,153,255),11);
                GardenBuilding(target,Mathf.Max(1,level),new Rect(x+6,y+4,57,49));
                string status=level==0 ? "+" : $"Lv.{level}";
                RoomLabel(new Rect(x+62,y,164,55),$"{RoomNames[i]} {status}",homeWeaponStatusStyle);
                if(GardenTap(new Rect(x,y,225,60))) selectedBaseSite=target;
            }
        }

        private void DrawMiloTraining()
        {
            const int id=PrecisionCannon;
            int rank=CharacterRank(id),gear=EquipmentRank(id);
            RoomLabel(new Rect(43,916,221,32),$"{ScoutName}  Lv.{rank+1}  ·  伤害 +{100f*rank*2/23:0}%",labelStyle);
            string effect=EquipmentMode(id)==ReloadMode ? $"间隔 -{gear*5}%" : $"伤害 +{gear*6}%";
            RoomLabel(new Rect(279,916,223,32),$"装备  +{gear}  ·  {effect}",labelStyle);
            RoomButton(new Rect(34,950,230,58),rank>=MaxCharacterRank?"已满级":$"升级 · {WorkshopCost(rank)} 方糖  {LeafCost(rank)} 绿叶",
                Mint,()=>UpgradeCharacter(id),CanUpgradeCharacter(id),UiSound.UpgradeConfirm);
            RoomButton(new Rect(276,950,230,58),gear>=MaxEquipmentRank?"已满级":$"强化 · {EquipmentCost(gear)} 方糖",
                Mint,()=>ImproveEquipment(id,EquipmentMode(id)),gear<MaxEquipmentRank && progress.salvage>=EquipmentCost(gear),UiSound.UpgradeConfirm);
        }

        private void DrawBaseSiteDetails(long now)
        {
            BaseSite site = selectedBaseSite;
            int level = GetBaseSite(site).level;
            int cost = BuildSiteCost(site, level);
            for(int i=0;i<3;i++)
            {
                float x=50+150*i;
                RoomIcon(new Rect(x,378,32,34),i);
                int amount=i==0?progress.salvage:i==1?progress.training:progress.baseOperations.crystals;
                RoomLabel(new Rect(x+39,373,101,43),amount.ToString(),labelStyle);
            }

            bool warehouse = site == BaseSite.Storage && level > 0;
            if (warehouse) DrawWarehouse(now);
            float top = warehouse ? 704 : 431;
            RoomPanel(new Rect(32,top,476,249), listPanelSkin);
            int preview = Mathf.Max(level,1);
            bool service=(int)site >= (int)BaseSite.Lookout;
            if(service && level>0)
                RoomButton(new Rect(48,top+170,202,60),BaseSiteNames[(int)site],Mint,()=>OpenGardenService(site));
            string heading = service ? RoomNames[(int)site] : site == BaseSite.Storage ? "仓库容量" : site == BaseSite.Command ?
                "设施等级上限" : site == BaseSite.Salvage ? "烬钢精炼" : "战术芯片";
            RoomLabel(new Rect(50,top+12,440,38),heading,labelStyle);
            string detail = service ? (level==0 ? "建造后开放" : $"Lv.{level} / 3") : site == BaseSite.Command ? $"基地设施可升至 Lv.{preview}" :
                site == BaseSite.Storage ? $"烬钢容量 +{4*preview}    战术芯片容量 +{preview}" :
                $"每 {SiteBatchSeconds(site)/3600} 小时产出 {SiteBatchStock(site,preview)} {SiteResource(site)}";
            RoomLabel(new Rect(50,top+55,440,35),detail,captionStyle);
            if (level == 0 && site != BaseSite.Command)
                RoomLabel(new Rect(50,top+99,440,38),$"建成后{Resident(site).Name}加入 · {Resident(site).Trait}",captionStyle);
            if(level>0)
            {
                var person=Resident(site);
                string effect=Joined(site) ? person.Trait : "通关第 7 关后助阵";
                RoomLabel(new Rect(185,top+12,303,38),person.Role+" · "+effect,statusStyle);
            }
            if (level > 0 && BaseSiteProduces(site))
            {
                var run = ProductionAt(site, now);
                RoomLabel(new Rect(50,top+93,435,34), $"库存 {run.Stock} / {run.Capacity}",captionStyle);
                DrawStockAction(site,new Rect(50,top+170,205,60),run.Stock);
                DrawProductionRun(site,now);
            }
            else if(site==BaseSite.Command)
            {
                int built=0,building=0;
                foreach(var lot in progress.baseOperations.sites)
                {
                    if(lot.level>0) built++;
                    if(lot.upgradeAt>0) building++;
                }
                RoomLabel(new Rect(50,top+91,440,34),$"已建造 {built} / {Lots.Length}    升级中 {building}",captionStyle);
                for(int n=0;n<Lots.Length;n++)
                    RoomMeter(new Rect(50+62*n,top+49,56,5),n<built?1:0);
                if(level<BaseMaxSiteLevel && level>0)
                    RoomLabel(new Rect(50,top+176,204,47),$"下一级 Lv.{level+1}",captionStyle);
                DrawCommandFacilities();
            }
            if(warehouse)
            {
                RoomLabel(new Rect(50,top+91,438,33), "签收后存入背包，生产设施可继续生产", captionStyle);
            }
            if(level>0 && site==BaseSite.Salvage)
                DrawMiloTraining();
            else if (!service && level == 0 && site != BaseSite.Command)
            {
                string note = site == BaseSite.Salvage ? "工坊升到 2、3 级，订单各多送 1 烬钢。" :
                    site == BaseSite.Storage ? "建成后可查看库存和收货。" : "建成后自动开始训练。";
                RoomLabel(new Rect(45,level==0 ? 704 : 922,460,40),note,captionStyle);
            }
            if((service || level==0) && site!=BaseSite.Command)
            {
                LoadGardenPlots();
                int target=Mathf.Min(3,level+1);
                RoomPanel(new Rect(32,762,476,185));
                GardenBuilding(site,target,new Rect(56,783,163,138));
                RoomLabel(new Rect(247,798,224,38),RoomNames[(int)site],labelStyle);
                RoomLabel(new Rect(247,850,224,36),$"外观预览   Lv.{target}",captionStyle);
            }
            long upgradeAt = GetBaseSite(site).upgradeAt;
            if (upgradeAt > 0)
            {
                long rest = Math.Max(0, upgradeAt - now);
                bool canBoost = progress.baseOperations.crystals >= ConstructionRushCrystalCost;
                if (rest > 0)
                    RoomLabel(new Rect(50, top+128, 440, 32), $"升级剩余 {rest} 秒", captionStyle);
                RoomButton(new Rect(266, top+170, 224, 60), rest == 0 ? "验收升级" :
                    canBoost ? $"加速 · {ConstructionRushCrystalCost} 辉晶" : "升级中", Mint,
                    () => CompleteBaseSiteUpgrade(site, BaseNow, canBoost), rest == 0 || canBoost);
                return;
            }
            string action = level == 0 && progress.clearedStages < BuildAfter[(int)site] ? $"通关第 {BuildAfter[(int)site]} 关开放" :
                level == BaseMaxSiteLevel ? "已满级" : !CanBuildSite(site) ? "请先升级村庄大厅" : cost==0 ? "免费建造" :
                $"{(level == 0 ? "建造" : "升级")} · {cost} 烬钢";
            if (level > 0 && CanBuildSite(site))
                RoomLabel(new Rect(50, top+128, 440, 32), $"升级耗时 {3 * level} 分钟", captionStyle);
            RoomButton(new Rect(266, top+170, 224, 60), action, Mint, () => ImproveBaseSite(site, BaseNow),
                CanBuildSite(site) && progress.salvage >= cost);
        }
    }
}
