using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float SupportArrivalTime = 0.76f;
        private const float SupportArrivalDistance = 1.40f;
        private const float SwapLateralTime = 0.40f;
        private const float SwapDepthTime = 0.67f;

        private readonly float[] supportArrival = { -1f, -1f };
        private int swapDock = -1;
        private int pendingUnlockedWeapon = -1;
        private float swapDriveTime = -1f;
        private float swapStartX;

        private bool FormationReady
        {
            get
            {
                if (swapDock >= 0 || deployingWeapon >= 0)
                    return false;

                for (int slot = 0; slot < supportWeapons.Length; slot++)
                    if (WeaponAvailableAt(supportWeapons[slot], Wave) && supportArrival[slot] >= 0f)
                        return false;

                return true;
            }
        }

        private static float SupportDockX(int slot) => slot == 0 ? -SupportX : SupportX;

        private void ResetSupportDocks()
        {
            swapDock = pendingUnlockedWeapon = -1;
            swapDriveTime = -1f;
            for (int slot = 0; slot < supportArrival.Length; slot++)
                supportArrival[slot] = -1f;
        }

        private void BeginSupportArrival(int slot)
        {
            supportArrival[slot] = 0f;
            PlaceWeaponAt(supportWeapons[slot], SupportDockX(slot), SupportY - SupportArrivalDistance);
        }

        private float CannonSupportFireRate => selectedWeapon == SniperWeapon ? 0.60f : 0.80f;

        private float SupportDamageScale(int weapon) => weapon switch
        {
            PrecisionCannon => selectedWeapon == SniperWeapon ? 0.25f : 0.45f,
            MortarWeapon => selectedWeapon == SniperWeapon ? 0.16f : 0.20f,
            _ => selectedWeapon == PrecisionCannon ? 0.25f : 0.40f
        };

        private float WeaponDamageScale(int weapon) => (weapon == selectedWeapon ? 1f : SupportDamageScale(weapon)) *
            (WeaponTrialActive ? 1f : 1f + CharacterRank(weapon) * (2f / 23f)) * EquipmentDamageMultiplier(weapon) * ServiceBonus(weapon);

        private bool SupportCanFire(int weapon)
        {
            if (weapon == selectedWeapon)
                return true;
            int slot = System.Array.IndexOf(supportWeapons, weapon);
            return slot >= 0 && supportArrival[slot] < 0f;
        }

        private void UpdateSupportPlatforms(float delta)
        {
            for (int slot = 0; slot < supportWeapons.Length; slot++)
            {
                if (slot == swapDock)
                    continue;
                int weapon = supportWeapons[slot];
                if (!WeaponAvailableAt(weapon, Wave) || weapon == pendingUnlockedWeapon || IsDeploying(weapon))
                    continue;

                if (supportArrival[slot] >= 0f)
                {
                    if (supportArrival[slot] == 0f)
                        PlayBattleSound(hoverTravelClip, ref nextTravelSound, 0.12f, 0.28f);
                    float elapsed = supportArrival[slot] + delta;
                    supportArrival[slot] = elapsed < SupportArrivalTime ? elapsed : -1f;
                    float drive = ApproachFraction(weapon);
                    float travel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / (SupportArrivalTime * drive)));
                    PlaceWeaponAt(weapon, SupportDockX(slot), SupportY - SupportArrivalDistance * (1f - travel));
                    if (weapon == MortarWeapon && starFrames != null)
                        StarLanding(elapsed,delta,SupportArrivalTime);
                }
            }
        }

        private void PrepareWaveFormation(int unlocked)
        {
            int slot = System.Array.IndexOf(supportWeapons, requestedWeapon);
            if (slot >= 0 && WeaponAvailableAt(requestedWeapon, Wave))
            {
                if (requestedWeapon != unlocked)
                {
                    swapDock = slot;
                    swapStartX = WeaponPosition(selectedWeapon);
                    swapDriveTime = -1f;
                    pendingUnlockedWeapon = unlocked;
                    return;
                }

                ApplyRequestedWeapon();
                BeginSupportArrival(slot);
            }

            if (unlocked >= 0)
                BeginWeaponDeployment(unlocked);
        }

        private bool AdvanceFormationSwap(float delta)
        {
            if (swapDock < 0)
                return false;

            int slot = swapDock;
            float dockX = SupportDockX(slot);
            if (swapDriveTime < 0f)
            {
                ApplyRequestedWeapon();
                PlaceWeaponAt(selectedWeapon, dockX, SupportY);
                PlaceWeaponAt(supportWeapons[slot], swapStartX, DefaultShotOrigin.y);
                ResetHoverFields();
                swapDriveTime = 0f;
                PlayBattleSound(hoverTravelClip, ref nextTravelSound, 0.10f, 0.32f);
                return true;
            }

            swapDriveTime += delta;
            float lateral = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swapDriveTime / SwapLateralTime));
            float depthAge = swapDriveTime - SwapLateralTime;
            float depth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(depthAge / SwapDepthTime));
            PlaceWeaponAt(selectedWeapon, Mathf.Lerp(dockX, 0f, lateral), Mathf.Lerp(SupportY, DefaultShotOrigin.y, depth));
            PlaceWeaponAt(supportWeapons[slot], Mathf.Lerp(swapStartX, dockX, lateral), Mathf.Lerp(DefaultShotOrigin.y, SupportY, depth));
            UpdateWeaponMarker();
            if (depthAge < SwapDepthTime)
                return true;

            swapDock = -1;
            swapDriveTime = -1f;
            int unlocked = pendingUnlockedWeapon;
            pendingUnlockedWeapon = -1;
            if (unlocked >= 0)
                BeginWeaponDeployment(unlocked);
            RefreshWeaponUnlocks();
            return true;
        }

    }
}
