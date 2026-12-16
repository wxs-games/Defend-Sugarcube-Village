using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private bool mortarTrialActive;
        private bool WeaponTrialActive => sniperTrialActive || mortarTrialActive || cannonTrialActive;
        private int mortarTrialShots;
        private int mortarTrialResolved;
        private int mortarTrialBestBlast;
        private int mortarTrialMisses;
        private readonly System.Collections.Generic.HashSet<Enemy> mortarTrialWallContacts =
            new System.Collections.Generic.HashSet<Enemy>();
        private TrialSpawn[] ActiveTrialSpawns => cannonTrialActive ? CannonTrialSpawns : mortarTrialActive ? MortarTrialSpawns : TrialSpawns;

        private const float MortarTrialLaneEdge = 2.25f;
        private const float MortarTrialWarningLead = 0.80f;
        private static readonly TrialSpawn MortarTrialWoundedScout =
            new TrialSpawn(5.70f, "残血先遣", EnemyType.Grunt, -1.95f, -.12f, 1.60f, 0f, 7f, maxHealth: 30f);

        private static readonly TrialSpawn[] MortarTrialSpawns =
        {
            new TrialSpawn(1.0f, "左队前锋", EnemyType.Grunt, -2.68f, .60f, 1.45f, 1.55f, 30f),
            new TrialSpawn(1.0f, "左队后排", EnemyType.Grunt, -2.78f, 1.38f, 1.45f, 1.55f, 30f),
            new TrialSpawn(1.0f, "右队前锋", EnemyType.Grunt, 2.68f, .72f, 1.45f, -1.55f, 30f),
            new TrialSpawn(1.0f, "右队后排", EnemyType.Grunt, 2.78f, 1.50f, 1.45f, -1.55f, 30f),
            MortarTrialWoundedScout,
            new TrialSpawn(6.4f, "右路先遣", EnemyType.Grunt, 2.68f, .42f, 1.55f, -1.15f, 30f),
            new TrialSpawn(6.4f, "右路后排", EnemyType.Grunt, 2.80f, 1.27f, 1.55f, -1.15f, 30f),
            new TrialSpawn(6.85f, "左路侧援", EnemyType.Grunt, -1.70f, .30f, 1.65f, 2.45f, 30f),
            new TrialSpawn(6.85f, "左路后援", EnemyType.Grunt, -1.83f, 1.15f, 1.65f, 2.45f, 30f),
            new TrialSpawn(12.7f, "左路先遣", EnemyType.Grunt, -2.68f, .45f, 1.55f, 1.15f, 30f),
            new TrialSpawn(12.7f, "左路后排", EnemyType.Grunt, -2.80f, 1.30f, 1.55f, 1.15f, 30f),
            new TrialSpawn(13.15f, "右路侧援", EnemyType.Grunt, 1.70f, .33f, 1.65f, -2.45f, 30f),
            new TrialSpawn(13.15f, "右路后援", EnemyType.Grunt, 1.83f, 1.18f, 1.65f, -2.45f, 30f),
            new TrialSpawn(16.45f, "收尾前排", EnemyType.Grunt, -2.32f, .40f, 1.55f, 1.55f, 30f),
            new TrialSpawn(16.45f, "收尾后排", EnemyType.Grunt, 2.32f, 1.33f, 1.55f, -1.55f, 30f),
        };

        private static void ClampMortarTrialLane(Enemy enemy)
        {
            // The crowd solver skips single enemies. Keep solo survivors inside the aimable arena too.
            enemy.Position.x = Mathf.Clamp(enemy.Position.x, -MortarTrialLaneEdge, MortarTrialLaneEdge);
        }

        private bool MortarTrialWarningVisible => mortarTrialActive && state == RunState.Fighting &&
            elapsed >= MortarTrialWoundedScout.Time - MortarTrialWarningLead && elapsed < MortarTrialWoundedScout.Time;

        private void StartMortarTrial()
        {
            mortarTrialShots = mortarTrialResolved = mortarTrialBestBlast = mortarTrialMisses = 0;
            StartWeaponTrial(MortarWeapon);
        }

        private void RecordTrialWallContact(Enemy enemy)
        {
            if (!mortarTrialWallContacts.Add(enemy))
                return;

            sniperTrialLeaks++;
            if (cannonTrialActive && enemy.Type == EnemyType.Runner)
                cannonTrialUrgentContacts++;
            trialLog.Add($"{elapsed:00.0}s  {trialEnemyLabels[enemy]}开始攻击防线");
        }

        private void RecordMortarTrialImpact(bool quick, int hits, int defeated)
        {
            mortarTrialResolved++;
            if (hits == 0)
                mortarTrialMisses++;
            mortarTrialBestBlast = Mathf.Max(mortarTrialBestBlast, hits);
            trialLog.Add($"{elapsed:00.0}s  {(quick ? "快射" : "满蓄")}落地 · 命中 {hits} · 击退 {defeated}");
        }

        private void DrawMortarTrialPause()
        {
            GUI.Label(new Rect(55, 215, 430, 65), sniperTrialFinished ? "坠星试验 · 结果" : "坠星试验 · 已暂停", titleStyle);
            if (elapsed == 0f && !sniperTrialFinished)
            {
                GUI.Label(new Rect(55, 300, 430, 38), "20 秒内守住防线，试着一炮打两队。", labelStyle);
                GUI.Label(new Rect(55, 350, 430, 32), "炮弹不会立刻落地。瞄敌人接下来要到的位置。", captionStyle);
                GUI.Label(new Rect(55, 390, 430, 32), "残血怪贴近防线时，点击快射应急。", captionStyle);
                GUI.Label(new Rect(55, 430, 430, 32), "打汇合的敌群：按住蓄力，拖动选点，松手发射。", captionStyle);
            }
            else
            {
                GUI.Label(new Rect(55, 285, 430, 34), $"防线 {integrity:0}/{SniperTrialGate:0}   ·   漏怪 {sniperTrialLeaks}   ·   击退 {kills}/{MortarTrialSpawns.Length}", labelStyle);
                GUI.Label(new Rect(55, 328, 430, 32), $"发射 {mortarTrialShots}   ·   空炮 {mortarTrialMisses}   ·   单发最多命中 {mortarTrialBestBlast}", captionStyle);
                int pending = mortarTrialShots - mortarTrialResolved;
                if (pending > 0)
                    GUI.Label(new Rect(55, 361, 430, 25), $"尚未落地：{pending}", compactHudHintStyle);
                int first = Mathf.Max(0, trialLog.Count - 11);
                for (int i = first; i < trialLog.Count; i++)
                    GUI.Label(new Rect(55, 387 + (i - first) * 26, 430, 25), trialLog[i], compactHudHintStyle);
            }
            if (!sniperTrialFinished)
                DrawButton(new Rect(55, 708, 430, 54), elapsed == 0f ? "开始试验" : "继续战斗", Mint, ResumeBattle);
            DrawButton(new Rect(55, 774, 430, 54), "重开同一波", Mint, StartMortarTrialFromMenu);
            DrawButton(new Rect(55, 840, 430, 54), "返回备战", Steel, ExitSniperTrial, sound: UiSound.Back);
        }

        private void StartMortarTrialFromMenu()
        {
            StartMortarTrial();
            PauseBattle();
        }
    }
}
