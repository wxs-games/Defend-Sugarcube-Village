#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private int campaignCannonSeed = 1729;

        // Editor-only probe. Does not peek at the spawn table or future support shots.
        private object AuditCannonNoHit(int seed, float reaction = .18f, float dragSpeed = 7f)
        {
            if (state != RunState.Ready && (!campaignCannonActive || state != RunState.Paused))
                return "Return to the comparison pause menu first.";
            int oldSeed = campaignCannonSeed;
            campaignCannonSeed = seed;
            try
            {
                StartCampaignCannonComparison(CannonComparisonMode.ManualOptional);
                if (!campaignCannonActive)
                    return "Could not start comparison.";
                ResumeBattle();
                const float dt = 1f / 60f;
                float clock = 0f, nextDecision = 0f, goalX = 0f;
                bool wantsShot = false;
                var seenAt = new Dictionary<Enemy, float>();
                var pending = new HashSet<Enemy>();
                var gone = new List<Enemy>();
                float opening = -1f, mid = -1f;
                float initial = integrity;
                for (int frame = 0; frame < 6000 && state == RunState.Fighting; frame++)
                {
                    clock += dt;
                    foreach (Enemy enemy in enemies)
                    {
                        Vector3 v = arenaCamera.WorldToViewportPoint(transform.TransformPoint(EnemyAimPoint(enemy)));
                        if (v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f && !seenAt.ContainsKey(enemy))
                            seenAt.Add(enemy, clock);
                    }
                    gone.Clear();
                    foreach (Enemy e in seenAt.Keys)
                        if (!enemies.Contains(e)) gone.Add(e);
                    foreach (Enemy e in gone) seenAt.Remove(e);
                    float x = WeaponPosition(PrecisionCannon);
                    if (FormationReady && clock >= nextDecision)
                    {
                        nextDecision = clock + reaction;
                        pending.Clear();
                        foreach (Projectile p in projectiles)
                        {
                            if (p.Lobbed) continue;
                            Vector2 from = p.View.transform.localPosition;
                            Enemy hit = FindStraightCollision(from, from + p.Direction * 12f);
                            if (hit != null) pending.Add(hit);
                        }
                        Enemy best = null;
                        float score = float.PositiveInfinity, soonest = float.PositiveInfinity;
                        foreach (Enemy enemy in enemies)
                        {
                            if (enemy.Health <= 0f || !seenAt.TryGetValue(enemy, out float first) || clock - first < reaction || pending.Contains(enemy)) continue;
                            Vector2 at = GroundWeaponAimPoint(enemy);
                            float eta = Mathf.Max(0f, enemy.Position.y - EnemyStopY(enemy)) / Mathf.Max(.1f, enemy.Speed);
                            soonest = Mathf.Min(soonest, eta);
                            float candidate = eta + .23f * Mathf.Abs(at.x - x);
                            if (candidate < score) { score = candidate; best = enemy; }
                        }
                        wantsShot = best != null;
                        if (best != null) goalX = Mathf.Clamp(GroundWeaponAimPoint(best).x, -WeaponLimit, WeaponLimit);
                        if (CannonTrialReloadReady && soonest > (cannonTrialAmmo == 1 ? 2.3f : 3.6f))
                            TryReloadCannonTrial();
                    }
                    if (FormationReady)
                    {
                        SetWeaponPosition(PrecisionCannon, Mathf.MoveTowards(x, goalX, dragSpeed * dt));
                        AdvanceWeaponGesture(x, dt);
                        if (wantsShot && CannonTrialShotReady && Mathf.Abs(WeaponPosition(PrecisionCannon) - goalX) < .08f)
                        {
                            Vector2 origin = ShotOrigin + Vector2.up * (ShellMuzzleOffset * HeavyCannonArtScale);
                            Enemy target = FindStraightCollision(origin, origin + Vector2.up * 12f);
                            if (target != null && !pending.Contains(target) && seenAt.TryGetValue(target, out float first) && clock - first >= reaction && TryFireCannonTrial())
                                pending.Add(target);
                        }
                    }
                    AdvanceRun(dt);
                    if (opening < 0f && elapsed - WaveDuration >= 10f) opening = integrity;
                    if (mid < 0f && elapsed - WaveDuration >= 36f) mid = integrity;
                }
                if (state == RunState.Fighting) PauseBattle();
                var wallEvents = campaignCannonLog.FindAll(line => line.Contains("抵墙") || line.Contains("砸墙"));
                return new { seed, reaction, dragSpeed, initial, opening, mid, ending = integrity,
                    noDamage = integrity == initial, won = campaignCannonWon, kills, supportKills = campaignCannonSupportKills,
                    activeReloads = campaignCannonLog.FindAll(line => line.Contains("  主动换弹 ·")).Count,
                    wallEvents = wallEvents.ToArray() };
            }
            finally { campaignCannonSeed = oldSeed; }
        }
    }
}
#endif
