#if UNITY_EDITOR
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float CampaignTimingWindow = 1.35f;
        private Enemy campaignTimingHeavy;
        private float campaignTimingImpactAt = -1f;
        private bool campaignTimingResolved;

        private void ResetCampaignCannonTiming()
        {
            campaignTimingHeavy = null;
            campaignTimingImpactAt = -1f;
            campaignTimingResolved = false;
        }

        private bool AdvanceCampaignCannonHeavyAttack(Enemy enemy)
        {
            if (enemy != campaignTimingHeavy || !campaignCannonActive || campaignTimingResolved)
                return false;
            if (campaignTimingImpactAt < 0f)
            {
                campaignTimingImpactAt = elapsed + CampaignTimingWindow;
                AddCampaignCannonLog("右路重怪抬甲 · 露出弱点");
            }
            if (elapsed < campaignTimingImpactAt)
                return true; // Replaces normal wall damage during the wind-up only.

            campaignTimingResolved = true;
            integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * CampaignTimingWindow);
            NotifyGateContact(enemy.Position.x);
            AddCampaignCannonLog("右路重怪砸墙 · 弱点关闭");
            return true;
        }

        private float ApplyCampaignCannonTiming(Enemy enemy, float damage, out string result)
        {
            result = null;
            if (!campaignCannonActive || enemy != campaignTimingHeavy || campaignTimingResolved)
                return damage;
            if (campaignTimingImpactAt >= 0f)
            {
                campaignTimingResolved = true;
                result = "命中弱点 · 打断砸墙";
                return damage * 1.85f;
            }

            enemy.SlowTime = Mathf.Max(enemy.SlowTime, .70f);
            result = "命中护甲 · 减缓推进";
            return damage * .62f;
        }

        private void DrawCampaignCannonTimingCue()
        {
            Enemy heavy = campaignTimingHeavy;
            if (!campaignCannonActive || campaignTimingResolved || state != RunState.Fighting ||
                Event.current.type != EventType.Repaint || heavy == null || heavy.Health <= 0f)
                return;

            bool exposed = campaignTimingImpactAt >= 0f;
            Vector3 anchor = arenaCamera.WorldToViewportPoint(transform.TransformPoint(EnemyAimPoint(heavy)));
            float x = Mathf.Clamp(anchor.x * LayoutWidth, 72f, LayoutWidth - 72f);
            float y = (1f - anchor.y) * LayoutHeight;
            float gap = exposed ? Mathf.Lerp(31f, 48f, Mathf.Clamp01((elapsed - campaignTimingImpactAt + CampaignTimingWindow) / .20f)) : 27f;
            Color accent = exposed ? Vibe20.Gold : Vibe20.Steel;
            for (int side = -1; side <= 1; side += 2)
            {
                float px = x + side * gap;
                Fill(new Rect(px - 2f, y - 16f, 4f, 32f), accent);
                Fill(new Rect(px - (side == 1 ? 9f : 2f), y - 16f, 11f, 4f), accent);
                Fill(new Rect(px - (side == 1 ? 9f : 2f), y + 12f, 11f, 4f), accent);
            }
            // Animate the two armor plates apart to show the exposed core on the enemy itself.
            float lift = exposed ? Mathf.Clamp01((elapsed - campaignTimingImpactAt + CampaignTimingWindow) / .18f) : 0f;
            if (exposed)
                Fill(new Rect(x - 7f, y - 7f, 14f, 14f), Vibe20.Gold);
            for (int side = -1; side <= 1; side += 2)
            {
                float plateX = x + side * Mathf.Lerp(10f, 23f, lift) - 10f;
                float plateY = y - 10f - 21f * lift;
                Fill(new Rect(plateX, plateY, 20f, 20f), WithOpacity(Vibe20.Ink, .92f));
                Fill(new Rect(plateX + 2f, plateY + 3f, 16f, 3f), accent);
            }
            var badge = new Rect(x - 57f, y - 99f, 114f, 30f);
            Fill(badge, WithOpacity(Vibe20.Ink, .93f));
            GUI.Label(new Rect(badge.x + 9f, badge.y, badge.width - 13f, badge.height), exposed ? "弱点暴露" : "护甲关闭", compactHudHintStyle);
            if (exposed)
                DrawBar(new Rect(badge.x, badge.yMax, badge.width, 4f), (campaignTimingImpactAt - elapsed) / CampaignTimingWindow, accent);
        }
    }
}
#endif
