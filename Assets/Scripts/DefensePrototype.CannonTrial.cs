using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private bool cannonTrialActive;
        private int cannonTrialShots;
        private int cannonTrialUrgentContacts;
        private int cannonTrialUrgentDefeats;
        private const float CannonTrialLane = 1.75f;
        private const int CannonTrialMagazine = 3;
        private const float CannonTrialShotInterval = .50f;
        private const float CannonTrialReload = 1.20f;
        private const float CannonTrialShellSeatInterval = .32f;
        private const float CannonTrialDamageScale = .75f;
        private int cannonTrialAmmo;
        private float cannonTrialReadyAt;
        private bool cannonTrialReloading;
        private Texture2D cannonTrialReloadIcon;
        private AudioClip cannonTrialShellSeatClip;
        private int cannonTrialShellsToSeat;
        private float nextCannonTrialReloadCue;
        private bool cannonTrialSawTouch;
        private float manualCannonTime;

        private bool ManualCannonActive => cannonTrialActive ||
            (CampaignCannonComparisonActive && CampaignCannonComparisonManual);
        private bool ManualCannonAllowsReload => ManualCannonActive &&
            (cannonTrialActive || CampaignCannonComparisonAllowsReload);
        // A touch-capable desktop can still be played with a mouse. Only show the large
        // touch controls after a real touch, or on a mobile / exported WebGL player.
        private bool CannonTrialShowFireButton => Application.isMobilePlatform ||
            Application.platform == RuntimePlatform.WebGLPlayer || cannonTrialSawTouch;
        private string CannonTrialFireStatus => cannonTrialReloading ? "装填中" :
            CannonTrialShotReady ? "可开火" : "射击冷却";
        private bool CannonTrialCanOperate => ManualCannonActive && selectedWeapon == PrecisionCannon &&
            state == RunState.Fighting && FormationReady && rewardAd == RewardAd.None && !DouyinAdFailed;
        private bool CannonTrialShotReady => !cannonTrialReloading && cannonTrialAmmo > 0 && manualCannonTime >= cannonTrialReadyAt;
        private bool CannonTrialReloadReady => ManualCannonAllowsReload && !cannonTrialReloading &&
            cannonTrialAmmo > 0 && cannonTrialAmmo < CannonTrialMagazine;

        partial void RecordCampaignCannonAction(string action);

        private bool TryReloadCannonTrial()
        {
            if (!CannonTrialCanOperate || !CannonTrialReloadReady)
                return false;

            BeginCannonTrialReload();
            RecordCampaignCannonAction("主动换弹");
            return true;
        }

        private void BeginCannonTrialReload()
        {
            cannonTrialReloading = true;
            cannonTrialReadyAt = manualCannonTime + CannonTrialReload;
            cannonTrialShellsToSeat = CannonTrialMagazine - cannonTrialAmmo;
        }

        private bool TryFireCannonTrial()
        {
            if (!CannonTrialCanOperate || !CannonTrialShotReady)
                return false;

            cannonTrialAmmo--;
            if (cannonTrialActive)
                cannonTrialShots++;
            PlayCannonShot(Vector2.up);
            LaunchStraightShell(CannonShellDamage(0f), 0f, true, Vector2.up, 0f, damageScale: CannonTrialDamageScale);
            RecordCampaignCannonAction("开火");
            if (cannonTrialAmmo == 0)
            {
                BeginCannonTrialReload();
                RecordCampaignCannonAction("打空装填");
            }
            else
                cannonTrialReadyAt = manualCannonTime + CannonTrialShotInterval;
            return true;
        }

        private void AdvanceCannonTrialMagazine(float delta)
        {
            manualCannonTime += delta;
            if (!cannonTrialReloading)
                return;

            // Schedule backward from the ready time so the last shell lands exactly on it.
            while (cannonTrialShellsToSeat > 0 && manualCannonTime >= cannonTrialReadyAt -
                (cannonTrialShellsToSeat - 1) * CannonTrialShellSeatInterval)
            {
                cannonTrialShellsToSeat--;
                cannonTrialAmmo++;
                PlayBattleSound(cannonTrialShellSeatClip ?? casingTick, ref nextCannonTrialReloadCue, 0f, 0.72f);
                if (cannonTrialShellsToSeat == 0)
                {
                    cannonTrialReloading = false;
                    RecordCampaignCannonAction("装填完成");
                }
            }
        }

        private static Rect CannonTrialFireRect(float safeBottom) =>
            new Rect(LayoutWidth - 126f,
                Mathf.Min(LayoutHeight - 420f, BattleHudRect(safeBottom).yMin - 112f), 108f, 98f);

        private static Rect CannonTrialDesktopStatusLocalRect => new Rect(266f, 40f, 126f, 30f);
        private static Rect CannonTrialDesktopReloadLocalRect => new Rect(398f, 40f, 94f, 29f);

        private static Rect CannonTrialReloadRect(float safeBottom, bool touchControls)
        {
            if (!touchControls)
            {
                Rect button = CannonTrialDesktopReloadLocalRect;
                button.position += BattleHudRect(safeBottom).position;
                return button;
            }

            Rect fire = CannonTrialFireRect(safeBottom);
            return new Rect(fire.x - 12f, fire.y - 82f, fire.width + 12f, 70f);
        }

        private enum CannonTrialPointerAction { None, Fire, Reload }

        private CannonTrialPointerAction CannonTrialControlAt(Vector2 screen, bool allowFireButton)
        {
            Rect viewport = PortraitViewport(Screen.width, Screen.height);
            float scale = viewport.width / LayoutWidth;
            Vector2 guiPoint = new Vector2(screen.x, Screen.height - screen.y);
            if (scale <= 0f || !viewport.Contains(guiPoint))
                return CannonTrialPointerAction.None;

            GetPortraitSafeInsets(viewport, scale, out _, out float safeBottom);
            Vector2 point = (guiPoint - viewport.position) / scale;
            if (ManualCannonAllowsReload && CannonTrialReloadRect(safeBottom, allowFireButton).Contains(point))
                return CannonTrialPointerAction.Reload;
            return allowFireButton && CannonTrialFireRect(safeBottom).Contains(point) ?
                CannonTrialPointerAction.Fire : CannonTrialPointerAction.None;
        }

        private void DrawCannonTrialControls(float safeBottom)
        {
            if (state != RunState.Fighting || Event.current.type != EventType.Repaint)
                return;

            Vector3 origin = arenaCamera.WorldToViewportPoint(transform.TransformPoint((Vector3)ShotOrigin));
            float x = Mathf.Clamp(origin.x * LayoutWidth, 42f, LayoutWidth - 42f);
            float y = (1f - origin.y) * LayoutHeight + 31f;
            var magazine = new Rect(x - 37f, y, 74f, 19f);
            Fill(magazine, WithOpacity(Vibe20.Ink, .94f));
            for (int i = 0; i < CannonTrialMagazine; i++)
                Fill(new Rect(magazine.x + 7f + i * 21f, y + 5f, 18f, 9f), i < cannonTrialAmmo ? Vibe20.Gold : Steel);

            bool reloading = cannonTrialReloading;
            float interval = reloading ? CannonTrialReload : CannonTrialShotInterval;
            float progress = Mathf.Clamp01(1f - (cannonTrialReadyAt - manualCannonTime) / interval);
            DrawBar(new Rect(magazine.x, magazine.yMax + 2f, magazine.width, 5f), progress,
                CannonTrialShotReady ? Vibe20.Mint : reloading ? Vibe20.Gold : Vibe20.Cyan);
            if (!CannonTrialShowFireButton)
                return;
            if (ManualCannonAllowsReload)
                DrawCannonTrialReloadButton(safeBottom, progress);

            Rect button = CannonTrialFireRect(safeBottom);
            Fill(button, WithOpacity(Vibe20.Ink, .96f));
            Fill(new Rect(button.x, button.y, button.width, 4f), CannonTrialShotReady ? Vibe20.Gold : Steel);
            GUI.Label(new Rect(button.x + 10f, button.y + 22f, 96f, 30f), CannonTrialShotReady ? "射击" : CannonTrialFireStatus, labelStyle);
            GUI.Label(new Rect(button.x + 20f, button.y + 55f, 85f, 26f), reloading ?
                $"{Mathf.Max(0f, cannonTrialReadyAt - manualCannonTime):0.0}s" : $"{cannonTrialAmmo}/{CannonTrialMagazine} 发", compactHudHintStyle);
        }

        private void DrawDesktopCannonStatus()
        {
            Rect status = CannonTrialDesktopStatusLocalRect;
            Color accent = CannonTrialShotReady ? Vibe20.Mint : cannonTrialReloading ? Vibe20.Gold : Vibe20.Cyan;
            GUI.Label(status, new GUIContent(CannonTrialFireStatus, "左键拖炮 · 侧键点射"), compactHudHintStyle);
            Fill(new Rect(status.x, status.yMax - 3f, status.width, 3f), accent);
            if (!ManualCannonAllowsReload)
                return;
            Rect reload = CannonTrialDesktopReloadLocalRect;
            Fill(reload, CannonTrialReloadReady ? Vibe20.Steel : WithOpacity(Vibe20.Steel, .45f));
            GUI.Label(new Rect(reload.x + 8f, reload.y, reload.width - 8f, reload.height),
                cannonTrialReloading ? "装填中" : "换弹 R", compactHudHintStyle);
        }

        private void DrawCannonTrialReloadButton(float safeBottom, float progress)
        {
            Rect button = CannonTrialReloadRect(safeBottom, true);
            Color accent = CannonTrialReloadReady || cannonTrialReloading ? Vibe20.Gold : Steel;
            Fill(button, WithOpacity(Vibe20.Ink, .96f));
            Fill(new Rect(button.x, button.y, button.width, 3f), accent);
            if (cannonTrialReloadIcon != null)
            {
                Color previous = GUI.color;
                GUI.color = accent;
                GUI.DrawTexture(new Rect(button.x + 10f, button.y + 13f, 26f, 26f), cannonTrialReloadIcon, ScaleMode.ScaleToFit);
                GUI.color = previous;
            }
            GUI.Label(new Rect(button.x + 42f, button.y + 7f, 75f, 30f),
                cannonTrialReloading ? "装填中" : CannonTrialShowFireButton ? "换弹" : "换弹 R", compactHudHintStyle);
            for (int i = 0; i < CannonTrialMagazine; i++)
                Fill(new Rect(button.x + 10f + i * 35f, button.y + 43f, 29f, 9f), i < cannonTrialAmmo ? accent : Steel);
            if (cannonTrialReloading)
                DrawBar(new Rect(button.x + 10f, button.y + 59f, button.width - 20f, 4f), progress, Vibe20.Gold);
        }

        // Start wounded so a regular direct hit can finish it without changing Runner damage rules.
        private static readonly TrialSpawn CannonRightRush = new TrialSpawn(3.65f, "右路残血快怪",
            EnemyType.Runner, CannonTrialLane, -.45f, 2.20f, 0f, 14f, maxHealth: 24f);
        private static readonly TrialSpawn CannonLeftRush = new TrialSpawn(12.90f, "左路快怪",
            EnemyType.Runner, -CannonTrialLane, 2.90f, 1.90f, 0f, 24f);

        private static readonly TrialSpawn[] CannonTrialSpawns =
        {
            new TrialSpawn(1.30f, "左路前排", EnemyType.Grunt, -CannonTrialLane, 1.25f, 1.05f, 0f, 44f),
            new TrialSpawn(1.30f, "左路后排", EnemyType.Grunt, -CannonTrialLane, 2.45f, 1.05f, 0f, 44f),
            // Spending shell three here starts a reload that overlaps the near rush's deadline.
            new TrialSpawn(3.45f, "左路远处慢怪", EnemyType.Grunt, -CannonTrialLane, 3.55f, .80f, 0f, 44f),
            CannonRightRush,
            new TrialSpawn(10.25f, "右路前排", EnemyType.Grunt, CannonTrialLane, 1.15f, 1.05f, 0f, 44f),
            // The near target cannot wait until after the left rush, but the left runner starts far away.
            new TrialSpawn(12.15f, "右路近墙残血", EnemyType.Grunt, CannonTrialLane, -1.25f, .95f, 0f, 18f, maxHealth: 44f),
            CannonLeftRush,
            new TrialSpawn(16.85f, "左路收尾", EnemyType.Grunt, -CannonTrialLane, .90f, 1.15f, 0f, 44f),
        };
        private static readonly TrialSpawn[] CannonTrialRushes = { CannonRightRush, CannonLeftRush };

        private void StartCannonTrial()
        {
            cannonTrialShots = cannonTrialUrgentContacts = cannonTrialUrgentDefeats = 0;
            ResetManualCannonMagazine();
            StartWeaponTrial(PrecisionCannon);
        }

        private void ResetManualCannonMagazine()
        {
            cannonTrialAmmo = CannonTrialMagazine;
            manualCannonTime = cannonTrialReadyAt = nextCannonTrialReloadCue = 0f;
            cannonTrialShellsToSeat = 0;
            cannonTrialReloading = false;
            if (cannonTrialReloadIcon == null)
                cannonTrialReloadIcon = Resources.Load<Texture2D>("DefenseArena/CannonReloadIcon");
            if (cannonTrialShellSeatClip == null)
                cannonTrialShellSeatClip = Resources.Load<AudioClip>("DefenseArena/CannonShellSeat");
        }

        private void StartCannonTrialFromMenu()
        {
            StartCannonTrial();
            PauseBattle();
        }

        private void DrawCannonTrialWarning(float safeTop, float safeBottom)
        {
            if (state != RunState.Fighting || Event.current.type != EventType.Repaint)
                return;
            foreach (TrialSpawn rush in CannonTrialRushes)
                if (elapsed >= rush.Time - .70f && elapsed < rush.Time)
                    DrawTrialEntryWarning(rush, rush.Time == CannonRightRush.Time ? "右侧残血" :
                        rush.X > 0f ? "右路急袭" : "左路急袭", safeTop, safeBottom);
        }

        private void DrawCannonTrialPause()
        {
            GUI.Label(new Rect(55, 215, 430, 65), sniperTrialFinished ? "赤隼试验 · 结果" : "赤隼试验 · 已暂停", titleStyle);
            if (elapsed == 0f)
            {
                GUI.Label(new Rect(55, 300, 430, 38), "20 秒内守住防线，试着提前换线。", labelStyle);
                GUI.Label(new Rect(55, 346, 430, 32), "电脑：左键拖炮，侧键点射。", captionStyle);
                GUI.Label(new Rect(55, 384, 430, 32), "手机：一指拖炮，另一指点「射击」。", captionStyle);
                GUI.Label(new Rect(55, 422, 430, 32), "三发一仓，打空自动装填，期间可移动。", captionStyle);
                GUI.Label(new Rect(55, 460, 430, 32), "有空档时，按 R 或点「换弹」提前装满。", captionStyle);
            }
            else
            {
                GUI.Label(new Rect(55, 285, 430, 34), $"防线 {integrity:0.0}/{SniperTrialGate:0}   ·   击退 {kills}/{CannonTrialSpawns.Length}", labelStyle);
                GUI.Label(new Rect(55, 328, 430, 32), $"开火 {cannonTrialShots}   ·   漏防 {sniperTrialLeaks}   ·   快怪抵墙 {cannonTrialUrgentContacts}", captionStyle);
                GUI.Label(new Rect(55, 361, 430, 32), $"墙前拦下快怪 {cannonTrialUrgentDefeats}/{CannonTrialRushes.Length}", captionStyle);
                int first = Mathf.Max(0, trialLog.Count - 10);
                for (int i = first; i < trialLog.Count; i++)
                    GUI.Label(new Rect(55, 400 + (i - first) * 26, 430, 25), trialLog[i], compactHudHintStyle);
            }
            if (!sniperTrialFinished)
                DrawButton(new Rect(55, 708, 430, 54), elapsed == 0f ? "开始试验" : "继续战斗", Mint, ResumeBattle);
            DrawButton(new Rect(55, 774, 430, 54), "重开同一波", Mint, StartCannonTrialFromMenu);
            DrawButton(new Rect(55, 840, 430, 54), "返回备战", Steel, ExitSniperTrial, sound: UiSound.Back);
        }
    }
}
