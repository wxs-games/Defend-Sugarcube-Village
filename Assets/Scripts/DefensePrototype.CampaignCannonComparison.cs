using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
#if UNITY_EDITOR
        private enum CannonComparisonMode { Auto, ManualEmptyOnly, ManualOptional }
        private CannonComparisonMode campaignCannonMode;
        private bool campaignCannonActive;
        private bool campaignCannonFinished;
        private bool campaignCannonWon;
        private Progress campaignCannonOriginalProgress;
        private int campaignCannonOriginalStage;
        private int campaignCannonOriginalWeapon;
        private Random.State campaignCannonSpawnRandom;
        private readonly System.Collections.Generic.List<string> campaignCannonLog = new System.Collections.Generic.List<string>();
        private readonly System.Collections.Generic.HashSet<Enemy> campaignCannonWall = new System.Collections.Generic.HashSet<Enemy>();
        private Vector2 campaignCannonLogScroll;
        private string campaignCannonLastReload;
        private int campaignCannonSupportKills;

        private bool CampaignCannonComparisonActive => campaignCannonActive;
        private bool CampaignCannonComparisonManual => campaignCannonMode != CannonComparisonMode.Auto;
        private bool CampaignCannonComparisonAllowsReload => campaignCannonMode == CannonComparisonMode.ManualOptional;

        private void StartCampaignCannonComparison(CannonComparisonMode mode)
        {
            if (campaignAudit != null || battleReplay != null || WeaponTrialActive ||
                (!campaignCannonActive && state != RunState.Ready))
                return;

            StopCannonHumanRecording("restarted");
            if (!campaignCannonActive)
            {
                campaignCannonOriginalProgress = progress;
                campaignCannonOriginalStage = stageIndex;
                campaignCannonOriginalWeapon = requestedWeapon;
            }
            campaignCannonActive = true;
            campaignCannonFinished = campaignCannonWon = false;
            campaignCannonMode = mode;
            campaignCannonLog.Clear();
            campaignCannonWall.Clear();
            ResetCampaignCannonTiming();
            campaignCannonLogScroll = Vector2.zero;
            campaignCannonLastReload = "无";
            campaignCannonSupportKills = 0;
            progress = JsonUtility.FromJson<Progress>(JsonUtility.ToJson(campaignCannonOriginalProgress));
            stageIndex = 1;
            requestedWeapon = PrecisionCannon;

            Random.State global = Random.state;
            try
            {
                Random.InitState(campaignCannonSeed);
                ResetRun();
                elapsed = WaveDuration;
                StartNextWave();
                ResetManualCannonMagazine();
                ResetHudMotion();
                campaignCannonSpawnRandom = Random.state;
            }
            finally
            {
                Random.state = global;
            }
            PauseBattle();
        }

        private void ExitCampaignCannonComparison()
        {
            if (!campaignCannonActive)
                return;
            StopCannonHumanRecording("exited");
            progress = campaignCannonOriginalProgress;
            campaignCannonOriginalProgress = null;
            stageIndex = campaignCannonOriginalStage;
            requestedWeapon = campaignCannonOriginalWeapon;
            campaignCannonActive = false;
            campaignCannonWall.Clear();
            ResetCampaignCannonTiming();
            ReturnToBase();
        }

        private void FinishCampaignCannonComparison(bool won)
        {
            campaignCannonFinished = true;
            campaignCannonWon = won;
            if (state == RunState.Fighting)
                PauseBattle();
            else
            {
                StopCannonHumanRecording(won ? "won" : "lost");
                state = RunState.Paused;
            }
        }

        private void AddCampaignCannonLog(string text) => campaignCannonLog.Add($"{elapsed - WaveDuration:00.0}s  {text}");

        partial void RecordCampaignCannonAction(string action)
        {
            if (!campaignCannonActive)
                return;
            if (action == "主动换弹" || action == "打空装填")
                campaignCannonLastReload = action;
            string ammo = CampaignCannonComparisonManual ? $" · 余 {cannonTrialAmmo} 发" : "";
            AddCampaignCannonLog($"{action} · {(ShotOrigin.x < -.55f ? "左" : ShotOrigin.x > .55f ? "右" : "中")}路{ammo}");
        }

        private void RecordCampaignCannonWall(Enemy enemy)
        {
            if (!campaignCannonActive || !campaignCannonWall.Add(enemy))
                return;
            string reload = cannonTrialReloading ? "装填中" : "未装填";
            string ammo = CampaignCannonComparisonManual ? $" · {cannonTrialAmmo} 发 / {reload} / 上次：{campaignCannonLastReload}" : "";
            AddCampaignCannonLog($"{CampaignCannonEnemyLabel(enemy)}抵墙{ammo}");
        }

        private static string CampaignCannonEnemyLabel(Enemy enemy) =>
            $"{(enemy.Position.x < -.55f ? "左" : enemy.Position.x > .55f ? "右" : "中")}路{(IsFastEnemy(enemy.Type) ? "快怪" : IsLargeEnemy(enemy.Type) || enemy.Type == EnemyType.Heavy ? "重怪" : "敌人")}";

        private void RecordCampaignCannonSupportKill(Enemy enemy, string weapon)
        {
            if (!campaignCannonActive || enemy.Health > 0f)
                return;
            campaignCannonSupportKills++;
            string phase = campaignCannonWall.Contains(enemy) ? "贴墙后" : "到墙前";
            AddCampaignCannonLog($"{weapon}支援 · {phase}击退{CampaignCannonEnemyLabel(enemy)}");
        }

        private void DrawCampaignCannonComparisonPause()
        {
            string mode = campaignCannonMode switch
            {
                CannonComparisonMode.Auto => "A · 正式自动炮",
                CannonComparisonMode.ManualEmptyOnly => "B · 手动／打空换弹",
                _ => "C · 手动／可主动换弹"
            };
            GUI.Label(new Rect(42, 112, 456, 63), "赤隼战役对照", titleStyle);
            GUI.Label(new Rect(43, 182, 454, 33), $"{mode}  ·  外环哨站 第 2 波", captionStyle);
            GUI.Label(new Rect(43, 221, 454, 31), "双支援 · 单波试玩 · 不结算存档", compactHudHintStyle);
            string status = campaignCannonFinished ? campaignCannonWon ? "波次完成" : "防线失守" : "已暂停";
            GUI.Label(new Rect(43, 260, 454, 36), $"{status}   防线 {integrity:0.0}   击退 {kills}   支援 {campaignCannonSupportKills}", captionStyle);
            GUI.Label(new Rect(43, 306, 454, 32), "战报 · 波内时间", compactHudHintStyle);
            Rect log = new Rect(43, 344, 454, 224);
            Fill(log, WithOpacity(Vibe20.Ink, .95f));
            if (campaignCannonLog.Count == 0)
                GUI.Label(new Rect(53, 355, 425, 30), "开火、换弹、贴墙与支援击退会记录在这里。", compactHudHintStyle);
            else
            {
                campaignCannonLogScroll = GUI.BeginScrollView(log, campaignCannonLogScroll,
                    new Rect(0, 0, 432, Mathf.Max(log.height, campaignCannonLog.Count * 25f + 10f)));
                for (int i = 0; i < campaignCannonLog.Count; i++)
                    GUI.Label(new Rect(8, 4 + i * 25, 422, 25), campaignCannonLog[i], compactHudHintStyle);
                GUI.EndScrollView();
            }
            if (!campaignCannonFinished)
                DrawButton(new Rect(43, 623, 454, 48), elapsed <= WaveDuration ? "开始本波" : "继续本波", Mint, ResumeBattle);
            if (!campaignCannonFinished && campaignCannonMode == CannonComparisonMode.ManualOptional && elapsed == WaveDuration)
                DrawButton(new Rect(43, 568, 454, 46), "开始并录制真人操作", Mint, StartCannonHumanRecording);
            else if (!string.IsNullOrEmpty(cannonHumanStatus))
                GUI.Label(new Rect(43, 568, 454, 29), cannonHumanStatus, compactHudHintStyle);
            DrawButton(new Rect(43, 692, 454, 42), "A · 正式自动炮", Steel, () => StartCampaignCannonComparison(CannonComparisonMode.Auto));
            DrawButton(new Rect(43, 705, 454, 46), "B · 手动／打空换弹", Steel, () => StartCampaignCannonComparison(CannonComparisonMode.ManualEmptyOnly));
            DrawButton(new Rect(43, 760, 454, 46), "C · 手动／可主动换弹", Steel, () => StartCampaignCannonComparison(CannonComparisonMode.ManualOptional));
            DrawButton(new Rect(43, 820, 454, 46), "返回备战", Steel, ExitCampaignCannonComparison, sound: UiSound.Back);
        }
#else
        private bool CampaignCannonComparisonActive => false;
        private bool CampaignCannonComparisonManual => false;
        private bool CampaignCannonComparisonAllowsReload => false;
#endif
    }
}
