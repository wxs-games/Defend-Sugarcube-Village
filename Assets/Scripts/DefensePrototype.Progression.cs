using System;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const string ProgressKey = "Douyin.GateDefense.Progress.v1";
        private const int MaxWorkshopRank = 5;

        private sealed class Stage
        {
            public readonly string Name;
            public readonly string Brief;
            public readonly WaveFormation[] Formations;
            public int Waves => Formations.Length;
            public readonly float Difficulty;
            public readonly int VictoryReward;
            public readonly int RunnerRate;
            public readonly int HeavyRate;
            public readonly EnemyPattern Pattern;
            public readonly float SpawnIntervalMultiplier;

            public Stage(string name, string brief, WaveFormation[] formations, float difficulty, int victoryReward, int runnerRate,
                int heavyRate, EnemyPattern pattern, float spawnIntervalMultiplier = 1f)
            {
                Name = name;
                Brief = brief;
                Formations = formations;
                Difficulty = difficulty;
                VictoryReward = victoryReward;
                RunnerRate = runnerRate;
                HeavyRate = heavyRate;
                Pattern = pattern;
                SpawnIntervalMultiplier = spawnIntervalMultiplier;
            }
        }

        [Serializable]
        private sealed class Progress
        {
            public SupplyLedger supply;
            public int salvage;
            public int clearedStages;
            public int companionMask;
            public bool heardGardenEcho;
            public int gunRank;
            public int gateRank;
            public int[] characterRanks;
            public int training;
            public BaseProgress baseOperations;
            public int[] equipmentRanks;
            public int[] equipmentModes;
            public int legacyCharacterRanks;
            public int[] extraLeavesPaid;
            public string lastSupplyDay;
            public int[] stageBuilds;
            public int[] stageBuildWeapons;
        }

        private enum EnemyPattern { Normal, Runners, Armor, Surges }

        private const int ChapterSize = 5;

        // Pattern: normal, runners, armor, or alternating surges.
        private static readonly Stage[] Stages =
        {
            new Stage("村口小径", ScoutName+"独自守村",
                new[] { WaveFormation.Center, WaveFormation.Feint, WaveFormation.HeavyScreen, WaveFormation.BossPursuit },
                1.00f, 16, 26, 22, EnemyPattern.Normal),
            new Stage("草叶哨口", "重甲敌群",
                new[] { WaveFormation.Center, WaveFormation.Flank, WaveFormation.Armor, WaveFormation.BossEscort },
                1.02f, 24, 26, 22, EnemyPattern.Normal, spawnIntervalMultiplier: 1.5f),
            new Stage("莓果岔路", "快速敌群",
                new[] { WaveFormation.Flank, WaveFormation.Broad, WaveFormation.Center, WaveFormation.BossEscort },
                1.05f, 17, 55, 13, EnemyPattern.Runners),
            new Stage("藤蔓坡道", "重甲敌群",
                new[] { WaveFormation.Armor, WaveFormation.Center, WaveFormation.Flank, WaveFormation.BossEscort },
                1.09f, 18, 16, 45, EnemyPattern.Armor),
            new Stage("花园尽头", "交替来袭",
                new[] { WaveFormation.Broad, WaveFormation.Center, WaveFormation.Flank, WaveFormation.Armor, WaveFormation.BossEscort },
                1.23f, 20, 34, 32, EnemyPattern.Surges),

            new Stage("雨后窗台", "快速敌群",
                new[] { WaveFormation.Flank, WaveFormation.Center, WaveFormation.Pincer, WaveFormation.BossEscort },
                1.12f, 18, 62, 12, EnemyPattern.Runners),
            new Stage("露珠小径", "普通敌群",
                new[] { WaveFormation.Center, WaveFormation.Broad, WaveFormation.Flank, WaveFormation.Pincer, WaveFormation.BossEscort },
                1.15f, 19, 30, 25, EnemyPattern.Normal),
            new Stage("薄荷叶下", "重甲敌群",
                new[] { WaveFormation.Armor, WaveFormation.Flank, WaveFormation.Center, WaveFormation.BossEscort },
                1.19f, 20, 12, 52, EnemyPattern.Armor),
            new Stage("花盆拐角", "交替来袭",
                new[] { WaveFormation.Pincer, WaveFormation.Center, WaveFormation.Flank, WaveFormation.Armor, WaveFormation.BossEscort },
                1.24f, 21, 35, 30, EnemyPattern.Surges),
            new Stage("金莲花丛", "快速敌群",
                new[] { WaveFormation.Flank, WaveFormation.Pincer, WaveFormation.Center, WaveFormation.Broad, WaveFormation.Armor, WaveFormation.BossEscort },
                1.37f, 24, 58, 18, EnemyPattern.Runners),

            new Stage("蓝莓冰盘", "交替来袭",
                new[] { WaveFormation.Center, WaveFormation.Flank, WaveFormation.Feint, WaveFormation.BossEscort },
                1.27f, 20, 41, 22, EnemyPattern.Surges),
            new Stage("碎冰小道", "重甲敌群",
                new[] { WaveFormation.Armor, WaveFormation.Center, WaveFormation.Feint, WaveFormation.Flank, WaveFormation.BossEscort },
                1.29f, 21, 18, 49, EnemyPattern.Armor),
            new Stage("柠檬弯道", "快速敌群",
                new[] { WaveFormation.Flank, WaveFormation.Pincer, WaveFormation.Feint, WaveFormation.Center, WaveFormation.BossEscort },
                1.32f, 22, 65, 14, EnemyPattern.Runners),
            new Stage("薄荷雪坡", "普通敌群",
                new[] { WaveFormation.Broad, WaveFormation.Center, WaveFormation.Pincer, WaveFormation.Feint, WaveFormation.BossEscort },
                1.37f, 23, 32, 30, EnemyPattern.Normal),
            new Stage("冰碗边缘", "交替来袭",
                new[] { WaveFormation.Center, WaveFormation.Flank, WaveFormation.Armor, WaveFormation.Feint, WaveFormation.Pincer, WaveFormation.BossPursuit },
                1.49f, 26, 40, 35, EnemyPattern.Surges),

            new Stage("饼干烤盘", "重甲敌群",
                new[] { WaveFormation.Armor, WaveFormation.HeavyScreen, WaveFormation.Center, WaveFormation.BossEscort },
                1.39f, 22, 12, 57, EnemyPattern.Armor),
            new Stage("面粉小径", "快速敌群",
                new[] { WaveFormation.Flank, WaveFormation.HeavyScreen, WaveFormation.Pincer, WaveFormation.Armor, WaveFormation.BossPursuit },
                1.41f, 23, 67, 13, EnemyPattern.Runners),
            new Stage("肉桂小巷", "交替来袭",
                new[] { WaveFormation.Pincer, WaveFormation.Feint, WaveFormation.HeavyScreen, WaveFormation.Flank, WaveFormation.BossEscort },
                1.44f, 24, 45, 27, EnemyPattern.Surges),
            new Stage("姜饼一角", "重甲敌群",
                new[] { WaveFormation.Armor, WaveFormation.HeavyScreen, WaveFormation.Feint, WaveFormation.Center, WaveFormation.BossSiege },
                1.48f, 25, 17, 55, EnemyPattern.Armor),
            new Stage("糖霜尽头", "普通敌群",
                new[] { WaveFormation.Center, WaveFormation.HeavyScreen, WaveFormation.Pincer, WaveFormation.Feint, WaveFormation.Armor, WaveFormation.BossSiege },
                1.59f, 28, 35, 38, EnemyPattern.Normal),

            new Stage("荷塘竹桥", "快速敌群",
                new[] { WaveFormation.Flank, WaveFormation.Surround, WaveFormation.Feint, WaveFormation.Pincer, WaveFormation.BossPursuit },
                1.50f, 24, 70, 13, EnemyPattern.Runners),
            new Stage("纸船渡口", "交替来袭",
                new[] { WaveFormation.Center, WaveFormation.Surround, WaveFormation.Flank, WaveFormation.HeavyScreen, WaveFormation.BossSiege },
                1.52f, 25, 44, 32, EnemyPattern.Surges),
            new Stage("荷叶浅滩", "重甲敌群",
                new[] { WaveFormation.Armor, WaveFormation.HeavyScreen, WaveFormation.Surround, WaveFormation.Center, WaveFormation.BossSiege },
                1.55f, 26, 18, 59, EnemyPattern.Armor),
            new Stage("竹篮小径", "普通敌群",
                new[] { WaveFormation.Broad, WaveFormation.Center, WaveFormation.Feint, WaveFormation.Surround, WaveFormation.HeavyScreen, WaveFormation.BossPursuit },
                1.59f, 28, 34, 43, EnemyPattern.Normal),
            new Stage("莲花彼岸", "交替来袭",
                new[] { WaveFormation.Pincer, WaveFormation.HeavyScreen, WaveFormation.Center, WaveFormation.Surround, WaveFormation.Feint, WaveFormation.BossSiege },
                1.69f, 30, 45, 37, EnemyPattern.Surges),

            new Stage("糖果盒", "快速敌群",
                new[] { WaveFormation.Flank, WaveFormation.Feint, WaveFormation.Surround, WaveFormation.HeavyScreen, WaveFormation.BossPursuit },
                1.60f, 26, 72, 15, EnemyPattern.Runners),
            new Stage("彩糖小径", "重甲敌群",
                new[] { WaveFormation.Armor, WaveFormation.Surround, WaveFormation.HeavyScreen, WaveFormation.Pincer, WaveFormation.BossSiege },
                1.62f, 28, 15, 63, EnemyPattern.Armor),
            new Stage("拐杖糖弯", "普通敌群",
                new[] { WaveFormation.Center, WaveFormation.Armor, WaveFormation.Surround, WaveFormation.HeavyScreen, WaveFormation.Feint, WaveFormation.BossPursuit },
                1.66f, 30, 40, 39, EnemyPattern.Normal),
            new Stage("树莓山坡", "交替来袭",
                new[] { WaveFormation.Feint, WaveFormation.Pincer, WaveFormation.HeavyScreen, WaveFormation.Surround, WaveFormation.Flank, WaveFormation.BossPursuit },
                1.70f, 32, 47, 39, EnemyPattern.Surges),
            new Stage("方糖归途", "重甲敌群",
                new[] { WaveFormation.HeavyScreen, WaveFormation.Surround, WaveFormation.Feint, WaveFormation.Armor, WaveFormation.Pincer, WaveFormation.BossSiege },
                1.80f, 36, 18, 67, EnemyPattern.Armor)
        };

        private Progress progress;
        private int stageIndex;
        private int chapterIndex;
        private int runReward;
        private bool firstClear;
        private bool bonusClaimed;
        private RewardAd rewardAd;
        private float adElapsed;
        private bool confirmAdExit;
        private const float AdLoadDuration = 0.65f;
        private const float AdVideoDuration = 6f;
        private bool AdFinished => adElapsed >= AdLoadDuration + AdVideoDuration;
        private enum RewardAd { None, Supplies, DoubleVictory, RetryWave, BaseCrystals, ServiceRush, Drone, Offline }
        private const float RetryWaveIntegrityScale = 0.65f;
        private bool usedWaveRetry;
        private bool choosingRetryWeapon;
        private bool failureRewardSettled;
        private int killsAtWaveStart;
        private BuildDrop buildDropAtWaveStart;
        private bool CanRetryWave => AdsAvailable && state == RunState.Lost && !usedWaveRetry && !failureRewardSettled &&
            (stageIndex > 0 || Wave > 1);
        private const int SupplyReward = 8;
        private bool? workshopSupplyRequest;
        private static string SupplyDay => DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        private bool SuppliesAvailable => progress.lastSupplyDay != SupplyDay;
        private Stage CurrentStage => Stages[stageIndex];
        private int UnlockedStage => Mathf.Min(progress.clearedStages, Stages.Length - 1);
        private float RunDuration => CurrentStage.Waves * WaveDuration;
        private float MaxIntegrity => 100f + 12f * progress.gateRank + (Deployed(BaseSite.Storage) ? 15f : 0f);

#if UNITY_EDITOR
        private bool manualOutpostPreview;
#endif

        private void LoadProgress()
        {
#if UNITY_EDITOR
            const string request = "Temp/ManualOutpostPreview.once";
            if (System.IO.File.Exists(request))
            {
                System.IO.File.Delete(request);
                manualOutpostPreview = true;
                progress = new Progress();
            }
            string saved = manualOutpostPreview ? "" : PlayerPrefs.GetString(ProgressKey, "");
#else
            string saved = PlayerPrefs.GetString(ProgressKey, "");
#endif
            if (!string.IsNullOrEmpty(saved))
            {
                try
                {
                    progress = JsonUtility.FromJson<Progress>(saved);
                }
                catch (ArgumentException)
                {
                    progress = null;
                }
            }

            if (progress == null)
                progress = new Progress();

            progress.salvage = Mathf.Max(0, progress.salvage);
            progress.clearedStages = Mathf.Clamp(progress.clearedStages, 0, Stages.Length);
            progress.gunRank = Mathf.Clamp(progress.gunRank, 0, MaxWorkshopRank);
            progress.gateRank = Mathf.Clamp(progress.gateRank, 0, MaxWorkshopRank);
            EnsureCharacterRanks();
            InitializeBaseProgress();
#if UNITY_EDITOR
            if (manualOutpostPreview)
            {
                foreach (var site in progress.baseOperations.sites)
                {
                    site.level = 2;
                    site.stockAt = BaseNow;
                    site.stock = 0;
                }
                progress.salvage = 38;
                progress.baseOperations.fleet[0].wear=36;
                progress.baseOperations.fleet[1].wear=16;
                progress.baseOperations.fleet[2].wear=68;
                progress.baseOperations.crystals=10;
                GetBaseSite(BaseSite.Command).level = 3;
                var work = GetBaseSite(BaseSite.Salvage);
                var training = GetBaseSite(BaseSite.Training);
                work.stock = 9;
                training.stock = 4;
                work.stockAt -= 3600;
                training.stockAt -= 8800;
                InitializeBaseSites(progress.baseOperations);
                progress.baseOperations.claimed |= BaseMilestone.BuiltSalvage;
                StartDockBatch(BaseNow, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 12000);
                Debug.Log($"Manual outpost preview ready: depot={GetBaseSite(BaseSite.Storage).level}, workshop={work.level}, parts={work.stock}, training={training.stock}, shipment={work.shipment}, task={CurrentBaseTask()?.Id}");
            }
#endif
            progress.training = Mathf.Max(0, progress.training);
            progress.stageBuilds = new int[Stages.Length];
            progress.stageBuildWeapons = new int[Stages.Length];
            progress.supply ??= new SupplyLedger();
            ResumeSupply(BaseNow);
            SaveProgress();
            stageIndex = UnlockedStage;
            chapterIndex = stageIndex / ChapterSize;
        }

        private void LoadStageBuild()
        {
            ClearElements();
            Array.Clear(upgradeRanks, 0, upgradeRanks.Length);
            Array.Clear(assignedUpgradeRanks, 0, assignedUpgradeRanks.Length);
            System.Array.Clear(gardenRanks,0,gardenRanks.Length);
            gardenFocus=Bloom.Seed;
            battleCardLevel = 0;
            battleRefreshUsed = false;
            selectedUpgradeCard = -1;
        }

        private int UpgradeRank(Upgrade upgrade, int weapon) => assignedUpgradeRanks[weapon, (int)upgrade];

        private static float TwinShotMultiplier(int rank) => 0.52f + 0.15f * (rank - 1);

        private bool CanAssignUpgrade(Upgrade upgrade, int weapon)
        {
            if (upgrade >= Upgrade.ArcRelay || upgrade == Upgrade.RepairGate || weapon < PrecisionCannon || weapon > SniperWeapon ||
                !WeaponAvailableAt(weapon, Wave) ||
                (upgrade == Upgrade.Mortar && weapon != MortarWeapon) ||
                (upgrade == Upgrade.Twin && weapon != PrecisionCannon) ||
                (upgrade == Upgrade.Rate && weapon == SniperWeapon))
                return false;
            int owner = UpgradeWeapon(upgrade);
            return (owner < 0 || owner == weapon) && UpgradeRank(upgrade, weapon) < UpgradeRankLimit(upgrade);
        }

        private bool HasUpgradeRecipient(Upgrade upgrade)
        {
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
                if (CanAssignUpgrade(upgrade, weapon))
                    return true;
            return false;
        }

        private int BuildRankCount
        {
            get
            {
                if (AutoGarden) return battleCardLevel;
                int count = 0;
                foreach (int rank in upgradeRanks)
                    count += rank;
                foreach (int rank in assignedUpgradeRanks)
                    count += rank;
                return count;
            }
        }

        private void SaveProgress()
        {
#if UNITY_EDITOR
            if (manualOutpostPreview || campaignAudit != null || battleReplay != null || campaignCannonActive)
                return;
#endif
            if (progress.supply != null && !away) Depot.lastSeen = Math.Max(Depot.lastSeen,BaseNow);
            PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        private static int WorkshopCost(int rank) => 8 + rank * 6;

        private void BuyWorkshopUpgrade(bool gun)
        {
            if (state != RunState.Ready)
                return;

            int rank = gun ? progress.gunRank : progress.gateRank;
            int cost = WorkshopCost(rank);
            if (rank >= MaxWorkshopRank)
                return;
            if (progress.salvage < cost)
            {
                workshopSupplyRequest = gun;
                return;
            }

            workshopSupplyRequest = null;
            progress.salvage -= cost;
            if (gun)
            {
                EnsureCharacterRanks();
                progress.characterRanks[PrecisionCannon]++;
                progress.gunRank = progress.characterRanks[PrecisionCannon];
            }
            else
                progress.gateRank++;

            integrity = MaxIntegrity;
            LogDuty(Duty.Growth);
            SaveProgress();
        }

        private void EndRun(bool won)
        {
            if (state is RunState.Won or RunState.Lost)
                return;

            ClearProjectiles();
#if UNITY_EDITOR
            if (campaignCannonActive)
            {
                FinishCampaignCannonComparison(won);
                return;
            }
#endif
            state = won ? RunState.Won : RunState.Lost;
            resultTitleAt = Time.unscaledTime;
            PlayUiSound(won ? UiSound.Victory : UiSound.Defeat);
            if (won)
            {
                SettleWear();
                RecordStageVictory();
                if (AutoGarden && stageIndex == 0 && firstClear) PlayGardenAnswer();
                SaveProgress();
            }
            else
            {
                runReward = Mathf.Min(6, kills / 12);
                if (!CanRetryWave)
                    SettleFailedRun();
            }
        }

        private void RecordStageVictory()
        {
            LogDuty(Duty.Defence);
            firstClear = stageIndex >= progress.clearedStages;
            runReward = firstClear ? CurrentStage.VictoryReward : Mathf.CeilToInt(CurrentStage.VictoryReward * 0.4f);
            progress.salvage += runReward;
            progress.clearedStages = Mathf.Max(progress.clearedStages, stageIndex + 1);
            progress.training += firstClear ? 2 : 1;
            if (firstClear) InitializeBaseProgress();
        }

        private void SettleFailedRun()
        {
            if (state != RunState.Lost || failureRewardSettled)
                return;

            failureRewardSettled = true;
            LogDuty(Duty.Defence);
            SettleWear();
            RecordBaseMilestone(BaseMilestone.Regrouped);
            progress.salvage += runReward;
            SaveProgress();
        }

        private void CaptureWaveStart()
        {
            killsAtWaveStart = kills;
            buildDropAtWaveStart = buildDrop;
            cardLevelAtWaveStart = battleCardLevel;
            refreshUsedAtWaveStart = battleRefreshUsed;
            gardenRanks.CopyTo(gardenWaveRanks,0);
            waveFocus=gardenFocus;
            upgradeRanks.CopyTo(elementSnapshot,0);
            Array.Copy(assignedUpgradeRanks, cardsAtWaveStart, assignedUpgradeRanks.Length);
        }

        private void RetryCurrentWave()
        {
            mortarShotPending = false;
            usedWaveRetry = true;
            choosingRetryWeapon = true;
            for (int i = enemies.Count - 1; i >= 0; i--)
                ReleaseEnemy(i);
            ClearEnemyDeaths();
            ClearProjectiles();
            ClearBattleEffects();
            ResetImpactCamera();
            ResetGateAnimation();
            integrity = MaxIntegrity * RetryWaveIntegrityScale;
            ResetHudMotion();
            kills = killsAtWaveStart;
            buildDrop = buildDropAtWaveStart;
            battleCardLevel = cardLevelAtWaveStart;
            battleRefreshUsed = refreshUsedAtWaveStart;
            ClearElements();
            gardenWaveRanks.CopyTo(gardenRanks,0);
            gardenFocus=waveFocus;
            elementSnapshot.CopyTo(upgradeRanks,0);
            Array.Copy(cardsAtWaveStart, assignedUpgradeRanks, assignedUpgradeRanks.Length);
            runReward = 0;
            elapsed = (Wave - 1) * WaveDuration;
            waveSwarmIndex = 0;
            bossSpawned = false;
            spawnDelay = 2f;
            shotDelay = mortarDelay = sniperCooldown = sniperSupportDelay = 0f;
            cannonSteadyTime = cannonTechniqueTravel = 0f;
            ResetOrganicEnemyCues();
            CancelSniperAim();
            battleTechniqueUntil = 0f;
            if (AutoGarden)
            {
                choosingRetryWeapon = false;
                DeployResidents();
                state = RunState.Fighting;
            }
            else state = RunState.ChoosingWaveControl;
        }

        private void OpenAd(RewardAd placement)
        {
            if (!AdsAvailable || rewardAd != RewardAd.None || DouyinAdFailed)
                return;
            if ((placement == RewardAd.Drone || placement == RewardAd.Offline) && Time.unscaledTime < allowExtraAt)
                return;
            RefreshSupply(BaseNow);
            bool allowed = placement == RewardAd.Supplies && state == RunState.Ready && SuppliesAvailable
                || placement == RewardAd.DoubleVictory && state == RunState.Won && !bonusClaimed
                || placement == RewardAd.RetryWave && CanRetryWave
                || placement == RewardAd.BaseCrystals && CanWatchBaseCrystalAd
                || placement == RewardAd.ServiceRush && ServiceAdValid
                || placement == RewardAd.Drone && DroneBonusReady
                || placement == RewardAd.Offline && OfflineBonusReady;
            if (!allowed)
                return;

            rewardAd = placement;
            adDay = SupplyDay;
            promisedCargo = Depot.bonusCargo;
            TrackAd(placement, AdStep.Request);
            adElapsed = 0f;
            if (UseLiveAds)
                StartDouyinAd();
            confirmAdExit = false;
        }

        private void AdvanceAd(float delta)
        {
            if (UseLiveAds)
            {
                AdvanceDouyinAd(delta);
                return;
            }

            if (Application.isEditor && rewardAd != RewardAd.None && !confirmAdExit)
            {
                float previous = adElapsed;
                adElapsed = Mathf.Min(adElapsed + delta, AdLoadDuration + AdVideoDuration);
                if (previous < AdLoadDuration && adElapsed >= AdLoadDuration) TrackAd(rewardAd,AdStep.Loaded);
            }
        }

        private void RequestAdClose()
        {
            if (rewardAd == RewardAd.None)
                return;

            if (AdFinished)
                CompleteAd();
            else
                confirmAdExit = true;
        }

        private void CancelAd()
        {
            if (rewardAd != RewardAd.None && !DouyinAdFailed) TrackAd(rewardAd,AdStep.Cancel);
            rewardAd = RewardAd.None;
            confirmAdExit = false;
        }

        private void CompleteAd()
        {
            if (Application.isEditor && AdFinished)
                GrantAdReward();
        }

        private void GrantAdReward()
        {
            RewardAd placement = rewardAd;
            if (placement == RewardAd.None) return;
            rewardAd = RewardAd.None;
            TrackAd(placement, AdStep.Complete);
            bool sameDay = adDay == SupplyDay;
            RefreshSupply(BaseNow);
            if (placement == RewardAd.Supplies && state == RunState.Ready && SuppliesAvailable)
            {
                progress.lastSupplyDay = adDay;
                progress.salvage += SupplyReward;
                workshopSupplyRequest = null;
                SaveProgress();
            }
            else if (placement == RewardAd.DoubleVictory && state == RunState.Won && !bonusClaimed)
            {
                bonusClaimed = true;
                progress.salvage += runReward;
                SaveProgress();
            }
            else if (placement == RewardAd.RetryWave && CanRetryWave)
                RetryCurrentWave();
            else if (placement == RewardAd.ServiceRush && ServiceAdValid)
                FinishService(adService,true);
            else if (placement == RewardAd.BaseCrystals && CanWatchBaseCrystalAd)
            {
                progress.baseOperations.boostAdDay = adDay;
                Deliver(0,0,AdCrystalReward,$"补给已到  +{AdCrystalReward} 辉晶");
            }
            else if (placement == RewardAd.Drone && state==RunState.Ready && (!sameDay || DroneBonusReady))
            {
                if (sameDay) Depot.droneBonus = true;
                Deliver(PatrolSteel,0,0,$"额外空投  +{PatrolSteel} 烬钢");
            }
            else if (placement == RewardAd.Offline && promisedCargo>0 && state==RunState.Ready && (!sameDay || OfflineBonusReady))
            {
                if (sameDay) { Depot.bonusUsed=true; Depot.bonusCargo=0; }
                Deliver(promisedCargo,promisedCargo/4,0,"额外补给  " + BaseRewardText(promisedCargo,promisedCargo/4));
            }
            else
            {
                TrackAd(placement,AdStep.Expired);
                return;
            }
            TrackAd(placement,AdStep.Reward);
        }

        private void StartBattleFromBase()
        {
            retryStageFromBase = -1;
#if UNITY_EDITOR
            BeginBattleCaptureIfArmed();
#endif
            ResetRun();
            if (AutoGarden && stageIndex == 0 && progress.clearedStages == 0 && !progress.heardGardenEcho)
                StartStory(VillageStory.Echo);
        }

        private bool confirmingBattleRetreat;
        private int retryStageFromBase = -1;

        private void ReturnForPreparation()
        {
            retryStageFromBase = stageIndex;
            ReturnToBase();
        }

        private void ReturnToBase()
        {
            if (state == RunState.Won && firstClear) stageIndex = UnlockedStage;
            confirmingBattleRetreat = false;
            ResetRun();
            chapterIndex = stageIndex / ChapterSize;
            state = RunState.Ready;
        }
    }
}
