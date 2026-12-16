using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float SniperTrialDuration = 20f;
        private const float SniperTrialGate = 100f;
        private const float SniperTrialQuickShotDamage = 20f;
        private const float TrialFlankTime = 7.83f;
        private const float TrialAmbushWarningLead = 1f;
        private bool sniperTrialActive;
        private bool sniperTrialFinished;
        private int sniperTrialNextSpawn;
        private int sniperTrialPreviousWeapon;
        private int sniperTrialLeaks;
        private int sniperTrialQuickShots;
        private int sniperTrialChargedShots;
        private int sniperTrialBestLine;
        private bool sniperTrialReloadAtFlank;
        private readonly Dictionary<Enemy, float> trialLateralSpeeds = new Dictionary<Enemy, float>();
        private readonly List<string> trialLog = new List<string>();

        private readonly struct TrialSpawn
        {
            public readonly float Time, X, Y, Speed, SideSpeed, Health, MaxHealth;
            public readonly EnemyType Type;
            public readonly string Label;

            public TrialSpawn(float time, string label, EnemyType type, float x, float y,
                float speed, float sideSpeed, float health, float maxHealth = 0f)
            {
                Time = time;
                Label = label;
                Type = type;
                X = x;
                Y = y;
                Speed = speed;
                SideSpeed = sideSpeed;
                Health = health;
                MaxHealth = maxHealth > 0f ? maxHealth : health;
            }
        }

        // Trial-only archetype: reuse the ember creature's distinct silhouette, but resolve
        // contact through trial leaks, not the campaign's ember attack behavior.
        private static TrialSpawn TrialAmbusher(float time, string lane, float x, float y, float speed,
            float sideSpeed = 0f) => new TrialSpawn(time, lane + "突袭兽", EnemyType.EmberRunner,
                x, y, speed, sideSpeed, 12f);

        private static readonly TrialSpawn TrialClosingAmbush =
            TrialAmbusher(16.65f, "收尾右路", 2.20f, -0.16f, 2.80f);

        private static readonly TrialSpawn[] TrialSpawns =
        {
            new TrialSpawn(0.70f, "前排", EnemyType.Grunt, 0f, 2.8f, 0.92f, 0f, 28f),
            new TrialSpawn(0.70f, "后排", EnemyType.Grunt, 0.70f, 4.3f, 0.92f, -0.32f, 28f),
            new TrialSpawn(4.70f, "前沿快怪", EnemyType.Runner, 0.30f, -0.58f, 1.08f, -0.20f, 14f),
            new TrialSpawn(4.70f, "左路", EnemyType.Grunt, -1.14f, 2.50f, 1.10f, 0.76f, 36f),
            new TrialSpawn(4.70f, "右路", EnemyType.Grunt, 1.14f, 4.05f, 1.10f, -0.76f, 36f),
            TrialAmbusher(TrialFlankTime, "右侧", 2.10f, 0.0f, 3.0f),
            new TrialSpawn(9.50f, "左拐前排", EnemyType.Grunt, 1.50f, 2.85f, 1.02f, -0.75f, 28f),
            new TrialSpawn(9.50f, "右拐后排", EnemyType.Grunt, -1.50f, 4.42f, 1.02f, 0.75f, 28f),
            new TrialSpawn(15.40f, "收尾左路", EnemyType.Runner, -2.20f, -0.26f, 1.40f, 0f, 14f),
            TrialClosingAmbush,
        };
        private readonly Dictionary<Enemy, string> trialEnemyLabels = new Dictionary<Enemy, string>();

        private void StartSniperTrial() => StartWeaponTrial(SniperWeapon);

        private void StartWeaponTrial(int weapon)
        {
            if (!WeaponTrialActive)
                sniperTrialPreviousWeapon = requestedWeapon;
            sniperTrialActive = weapon == SniperWeapon;
            mortarTrialActive = weapon == MortarWeapon;
            cannonTrialActive = weapon == PrecisionCannon;
            sniperTrialFinished = sniperTrialReloadAtFlank = false;
            sniperTrialNextSpawn = sniperTrialLeaks = sniperTrialQuickShots = sniperTrialChargedShots = sniperTrialBestLine = 0;
            mortarTrialWallContacts.Clear();
            trialLateralSpeeds.Clear();
            trialEnemyLabels.Clear();
            trialLog.Clear();
            requestedWeapon = weapon;
            ResetRun();
            dragSniperAim = false;
            mortarAimHeld = 0f;
            integrity = SniperTrialGate;
            hudWave = Wave;
        }

        private void ExitSniperTrial()
        {
            sniperTrialActive = mortarTrialActive = cannonTrialActive = sniperTrialFinished = false;
            requestedWeapon = sniperTrialPreviousWeapon;
            mortarTrialWallContacts.Clear();
            trialLateralSpeeds.Clear();
            trialEnemyLabels.Clear();
            trialLog.Clear();
            ReturnToBase();
        }

        private void AdvanceWeaponTrial(float delta)
        {
            float step = Mathf.Min(delta, SniperTrialDuration - elapsed);
            UpdateBattleEffects(step);
            UpdateTurretAnimation(step);
            AdvanceGateHit(step);
            UpdateSniper(step);
            float end = elapsed + step;
            TrialSpawn[] spawns = ActiveTrialSpawns;
            while (sniperTrialNextSpawn < spawns.Length && spawns[sniperTrialNextSpawn].Time <= end)
            {
                TrialSpawn spawn = spawns[sniperTrialNextSpawn++];
                if (spawn.Time > elapsed)
                    MoveEnemies(spawn.Time - elapsed);
                elapsed = spawn.Time;
                SpawnTrialEnemy(spawn);
            }
            if (end > elapsed)
                MoveEnemies(end - elapsed);
            elapsed = end;
            if (mortarTrialActive || cannonTrialActive)
                UpdateProjectiles(step);
            if (mortarTrialActive)
                AdvanceMortar(step);
            else if (cannonTrialActive)
                AdvanceCannonTrialMagazine(step);
            if (elapsed >= SniperTrialDuration)
            {
                sniperTrialFinished = true;
                PauseBattle();
            }
        }

        private void SpawnTrialEnemy(TrialSpawn spawn)
        {
            Vector2 position = new Vector2(spawn.X, spawn.Y);
            SpawnEnemy(spawn.Type, position - (Vector2)transform.InverseTransformPoint(spawnBand.position));
            Enemy enemy = enemies[enemies.Count - 1];
            enemy.Position = position;
            enemy.Health = spawn.Health;
            enemy.MaxHealth = spawn.MaxHealth;
            enemy.Speed = spawn.Speed;
            if (mortarTrialActive || cannonTrialActive)
                mortarTrialWallContacts.Remove(enemy); // SpawnEnemy can reuse a pooled enemy.
            if (mortarTrialActive)
                ClampMortarTrialLane(enemy);
            trialEnemyLabels[enemy] = spawn.Label;
            trialLateralSpeeds[enemy] = spawn.SideSpeed;
            if (spawn.Time == TrialFlankTime)
                sniperTrialReloadAtFlank = sniperCooldown > 0f;
            UpdateEnemyRenderPosition(enemy);
        }

        private void TrialEnemyLeaked(int index)
        {
            Enemy enemy = enemies[index];
            const float damage = 10f;
            integrity = Mathf.Max(0f, integrity - damage);
            sniperTrialLeaks++;
            trialLog.Add($"{elapsed:00.0}s  {trialEnemyLabels[enemy]}漏防 −{damage:0}");
            NotifyGateContact(enemy.Position.x);
            ReleaseEnemy(index);
        }

        private void RecordSniperTrialShot(bool charged, int cleared, List<string> hits)
        {
            if (charged)
            {
                sniperTrialChargedShots++;
                sniperTrialBestLine = Mathf.Max(sniperTrialBestLine, cleared);
            }
            else
                sniperTrialQuickShots++;
            string hitSummary = hits.Count == 0 ? "未命中" : string.Join("、", hits);
            trialLog.Add($"{elapsed:00.0}s  {(charged ? "满蓄" : "点射")} · 击退{cleared} · {hitSummary}");
        }

        private bool SniperTrialAmbushWarningVisible => sniperTrialActive && state == RunState.Fighting &&
            elapsed >= TrialClosingAmbush.Time - TrialAmbushWarningLead && elapsed < TrialClosingAmbush.Time;

        private void DrawSniperTrialAmbushWarning(float safeTop, float safeBottom)
        {
            if (Event.current.type != EventType.Repaint || !SniperTrialAmbushWarningVisible)
                return;

            DrawTrialEntryWarning(TrialClosingAmbush, "右侧急袭", safeTop, safeBottom);
        }

        private void DrawTrialEntryWarning(TrialSpawn spawn, string message, float safeTop, float safeBottom) =>
            DrawEntryWarning(new Vector2(spawn.X, spawn.Y), message, safeTop, safeBottom);

        private void DrawEntryWarning(Vector2 position, string message, float safeTop, float safeBottom)
        {
            Vector3 entry = arenaCamera.WorldToViewportPoint(transform.TransformPoint(position));
            float x = entry.x * LayoutWidth;
            float y = Mathf.Clamp((1f - entry.y) * LayoutHeight, safeTop + 58f,
                BattleHudRect(safeBottom).yMin - 32f);
            float edge = Mathf.Clamp(x + 15f, 30f, LayoutWidth - 12f);
            var badge = new Rect(Mathf.Clamp(edge - 146f, 12f, LayoutWidth - 158f), y - 53f, 146f, 37f);
            Color gold = Vibe20.Gold;
            Fill(badge, WithOpacity(Vibe20.Ink, 0.96f));
            Fill(new Rect(badge.x, badge.y, badge.width, 3f), gold);
            Color previousColor = GUI.contentColor;
            GUI.contentColor = gold;
            GUI.Label(new Rect(badge.x + 12f, badge.y + 4f, badge.width - 20f, badge.height - 4f),
                message, labelStyle);
            GUI.contentColor = previousColor;

            // Brackets mark the entry point without covering it or intercepting aim input.
            x = Mathf.Clamp(x, 24f, LayoutWidth - 24f);
            for (int side = -1; side <= 1; side += 2)
            {
                float outerX = x + side * 20f;
                Fill(new Rect(outerX - 1.5f, y - 8f, 3f, 16f), gold);
                Fill(new Rect(outerX - (side > 0 ? 7f : 1f), y - 8f, 8f, 3f), gold);
                Fill(new Rect(outerX - (side > 0 ? 7f : 1f), y + 5f, 8f, 3f), gold);
            }
        }

        private void DrawSniperTrialPause()
        {
            GUI.Label(new Rect(55, 255, 430, 65), sniperTrialFinished ? "夜哨试验 · 结果" : "夜哨试验 · 已暂停", titleStyle);
            GUI.Label(new Rect(55, 328, 430, 34), $"防线 {integrity:0}/{SniperTrialGate:0}   ·   漏怪 {sniperTrialLeaks}   ·   击退 {kills}/{TrialSpawns.Length}", labelStyle);
            GUI.Label(new Rect(55, 366, 430, 32), $"点射 {sniperTrialQuickShots}   ·   满蓄 {sniperTrialChargedShots}   ·   单发满蓄最多 {sniperTrialBestLine}", captionStyle);
            if (elapsed >= TrialFlankTime)
                GUI.Label(new Rect(55, 394, 430, 25), $"右侧突袭兽出现时：{(sniperTrialReloadAtFlank ? "装填中" : "装填已完成")}", compactHudHintStyle);
            int first = Mathf.Max(0, trialLog.Count - 11);
            for (int i = first; i < trialLog.Count; i++)
                GUI.Label(new Rect(55, 412 + (i - first) * 25, 430, 25), trialLog[i], compactHudHintStyle);
            if (!sniperTrialFinished)
                DrawButton(new Rect(55, 708, 430, 54), "继续战斗", Mint, ResumeBattle);
            DrawButton(new Rect(55, 774, 430, 54), "重开同一波", Mint, StartSniperTrial);
            DrawButton(new Rect(55, 840, 430, 54), "返回备战", Steel, ExitSniperTrial, sound: UiSound.Back);
        }
    }
}
