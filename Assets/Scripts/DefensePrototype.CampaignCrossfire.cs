using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float CampaignCrossfireLeadAt = .8f;
        private const float CampaignCrossfireWarningAt = 1.9f;
        private const float CampaignCrossfireRushAt = 2.9f;
        private const float CampaignCrossfireEndAt = 6.8f;
        private const float CampaignCrossfireRushX = -1.75f;
        private const float CampaignCrossfireRushY = .95f;
        private bool IsCampaignCannonCrossfire => !WeaponTrialActive && stageIndex == 1 &&
            Wave == 2 && selectedWeapon == PrecisionCannon;
        private float CampaignCrossfireTime => elapsed - WaveDuration;

        private bool AdvanceCampaignCannonCrossfire(float previousElapsed, ref float spawnDelta)
        {
            if (!IsCampaignCannonCrossfire)
                return false;

            float before = previousElapsed - WaveDuration;
            float now = CampaignCrossfireTime;
            Vector2 band = transform.InverseTransformPoint(spawnBand.position);
            if (before < CampaignCrossfireLeadAt && now >= CampaignCrossfireLeadAt)
            {
                SpawnEnemy(EnemyType.Heavy, new Vector2(1.75f, CampaignCannonComparisonActive ? .45f : 3.40f) - band);
#if UNITY_EDITOR
                if (campaignCannonActive)
                    campaignTimingHeavy = enemies[enemies.Count - 1];
#endif
                SpawnEnemy(EnemyType.Heavy, new Vector2(1.75f, 4.55f) - band);
            }
            if (before < CampaignCrossfireWarningAt && now >= CampaignCrossfireWarningAt)
                PlayUiSound(UiSound.IncomingWarning);
            if (before < CampaignCrossfireRushAt && now >= CampaignCrossfireRushAt)
            {
                SpawnEnemy(EnemyType.Runner, new Vector2(CampaignCrossfireRushX, CampaignCrossfireRushY) - band);
                if (!CampaignCannonComparisonActive)
                {
                    SpawnEnemy(EnemyType.Runner, new Vector2(CampaignCrossfireRushX, CampaignCrossfireRushY + 1.08f) - band);
                    SpawnEnemy(EnemyType.Runner, new Vector2(CampaignCrossfireRushX, CampaignCrossfireRushY + 2.16f) - band);
                }
            }
            if (CampaignCannonComparisonActive)
            {
                if (before < 4.10f && now >= 4.10f)
                    SpawnEnemy(EnemyType.Runner, new Vector2(CampaignCrossfireRushX, CampaignCrossfireRushY + 1.08f) - band);
                if (before < 5.00f && now >= 5.00f)
                    SpawnEnemy(EnemyType.Runner, new Vector2(CampaignCrossfireRushX, CampaignCrossfireRushY + 2.16f) - band);
            }

            // Preserve normal swarm order and carrier bookkeeping; only the opening wait changes.
            if (now <= CampaignCrossfireEndAt)
                return true;
            if (before < CampaignCrossfireEndAt)
                spawnDelta = Mathf.Min(spawnDelta, now - CampaignCrossfireEndAt);
            return false;
        }

        private void DrawCampaignCannonCrossfireWarning(float safeTop, float safeBottom)
        {
            if (Event.current.type != EventType.Repaint || !IsCampaignCannonCrossfire || !FormationReady ||
                CampaignCrossfireTime < CampaignCrossfireWarningAt || CampaignCrossfireTime >= CampaignCrossfireRushAt)
                return;

            DrawEntryWarning(new Vector2(CampaignCrossfireRushX, CampaignCrossfireRushY), "左路急袭", safeTop, safeBottom);
        }
    }
}
