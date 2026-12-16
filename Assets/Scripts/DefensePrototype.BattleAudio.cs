using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private AudioSource battleAudio;
        private AudioSource lowIntegrityAudio;
        private AudioClip lowIntegrityClip;
        private bool lowIntegrityWarning;
        private float lowIntegrityMix;
        private readonly AudioClip[] hulls = new AudioClip[3];
        private AudioClip scatter, rustle, stomp, bough, snapWood, bindWood, chitter, scramble;
        private int hullIndex;
        private float nextHull, nextRustle, nextStomp;

        void PrepareGardenFoley()
        {
            AudioClip Cue(string name) => Resources.Load<AudioClip>("MiniGarden/"+name);
            for(int i=0;i<hulls.Length;i++) hulls[i]=Cue("Hull"+i);
            scatter=Cue("Scatter");
            rustle=Cue("Rustle");
            stomp=Cue("Stomp");
            bough=Cue("Bough");
            snapWood=Cue("Snap");
            bindWood=Cue("Bind");
            chitter=Cue("Chitter");
            scramble=Cue("Scramble");
        }

        void PlayHull()
        {
            if(Time.unscaledTime<nextHull) return;
            PlayBattleSound(hulls[hullIndex],ref nextHull,.072f,.30f);
            hullIndex=(hullIndex+1)%hulls.Length;
        }


        private void UpdateLowIntegrityWarning()
        {
            float maximum = WeaponTrialActive ? SniperTrialGate : MaxIntegrity;
            float ratio = maximum > 0f ? integrity / maximum : 0f;
            if (state == RunState.Ready || state == RunState.Won || state == RunState.Lost ||
                state == RunState.Breaching || ratio <= 0f || ratio >= 0.40f)
            {
                lowIntegrityWarning = false;
            }
            else if (ratio <= 0.30f && !lowIntegrityWarning)
            {
                lowIntegrityWarning = true;
            }

            if (!lowIntegrityAudio || !musicSource || state == RunState.Paused || rewardAd != RewardAd.None) return;
            bool active=lowIntegrityWarning && (state==RunState.Fighting || state==RunState.BetweenWaves);
            bool linked=musicSource.clip==battleLoop && battleLoop && lowIntegrityAudio.clip && lowIntegrityAudio.isPlaying;
            lowIntegrityMix=linked ? Mathf.MoveTowards(lowIntegrityMix,active?1f:0f,Time.unscaledDeltaTime/3f) : 0f;
            lowIntegrityAudio.volume=.245f*lowIntegrityMix;
            if (musicSource.clip == battleLoop)
                musicSource.volume = Mathf.Lerp(.235f,.137f,lowIntegrityMix);
        }
        private AudioClip turretTurnClip;
        private float nextTurretTurnSound;
        private float previousTurnAngle;
        private int previousTurnWeapon = -1;

        private void UpdateTurretTurnSound()
        {
            if (state != RunState.Fighting)
            {
                previousTurnWeapon = -1;
                return;
            }
            float angle = selectedWeapon == MortarWeapon ? mortarAimFrameIndex * 5f :
                selectedWeapon == SniperWeapon ? Mathf.Atan2(sniperFacing.x, sniperFacing.y) * Mathf.Rad2Deg : cannonBarrelYaw;
            if (previousTurnWeapon == selectedWeapon && Mathf.Abs(Mathf.DeltaAngle(previousTurnAngle, angle)) >= 1.5f)
                PlayBattleSound(turretTurnClip, ref nextTurretTurnSound, 0.85f, 0.20f);
            previousTurnAngle = angle;
            previousTurnWeapon = selectedWeapon;
        }
        private AudioSource mortarChargeAudio;
        private AudioClip mortarChargeClip;
        private AudioClip mortarChargeReadyClip;
        private AudioSource mortarReloadAudio;
        private AudioClip mortarReloadClip;

        private void StartMortarReloadSound()
        {
            if (mortarReloadAudio == null || !AudioReady(mortarReloadClip))
                return;
            mortarReloadAudio.Stop();
            mortarReloadAudio.clip = mortarReloadClip;
            mortarReloadAudio.pitch = Mathf.Clamp(mortarReloadClip.length / Mathf.Max(0.05f, mortarDelay), 0.1f, 3f);
            mortarReloadAudio.volume = WeaponSoundVolume(MortarWeapon, 0.72f);
            mortarReloadAudio.Play();
        }

        private void UpdateMortarReloadSound()
        {
            if (mortarReloadAudio == null || !AudioReady(mortarReloadAudio.clip))
                return;
            if (state != RunState.Fighting)
            {
                mortarReloadAudio.Pause();
                return;
            }
            if (mortarDelay <= 0f)
            {
                mortarReloadAudio.Stop();
                return;
            }
            mortarReloadAudio.UnPause();
            mortarReloadAudio.volume = WeaponSoundVolume(MortarWeapon, 0.72f);
            float remaining = mortarReloadAudio.clip.length - mortarReloadAudio.time;
            mortarReloadAudio.pitch = Mathf.Clamp(remaining / Mathf.Max(0.05f, mortarDelay), 0.1f, 3f);
        }
        private AudioClip turretShotClip;
        private AudioClip metalImpactClip;
        private AudioClip burstImpactClip;
        private AudioClip heavyImpactClip;
        private AudioClip frostImpactClip;
        private AudioClip enemyDestroyedClip;
        private AudioClip gateBrokenClip;
        private float nextShotSound;
        private float nextHitSound;
        private float nextBurstSound;
        private float nextDestructionSound;
        private float nextGateBrokenSound;

        private float WeaponSoundVolume(int weapon, float volume) =>
            selectedWeapon == weapon ? Mathf.Min(1f, volume * 1.3f) : volume * 0.22f;

        private void StartMortarChargeSound()
        {
            if (mortarChargeAudio == null || !AudioReady(mortarChargeClip))
                return;
            mortarChargeAudio.Stop();
            mortarChargeAudio.clip = mortarChargeClip;
            mortarChargeAudio.loop = true;
            mortarChargeAudio.Play();
        }

        private void PrepareBattleAudio()
        {
            PrepareGardenFoley();
            lowIntegrityClip = Resources.Load<AudioClip>("DefenseAudio/LowIntegrityTension");
            lowIntegrityAudio = gameObject.AddComponent<AudioSource>();
            lowIntegrityAudio.playOnAwake = false;
            lowIntegrityAudio.spatialBlend = 0f;
            lowIntegrityAudio.loop = true;
            lowIntegrityAudio.volume = 0f;
            turretTurnClip = Resources.Load<AudioClip>("DefenseAudio/TurretTurn");
            mortarReloadClip = Resources.Load<AudioClip>("DefenseArena/MortarReload");
            mortarReloadAudio = gameObject.AddComponent<AudioSource>();
            mortarReloadAudio.playOnAwake = false;
            mortarReloadAudio.spatialBlend = 0f;
            mortarReloadAudio.priority = 48;
            mortarChargeClip = Resources.Load<AudioClip>("DefenseArena/MortarCharge");
            mortarChargeReadyClip = Resources.Load<AudioClip>("DefenseArena/MortarChargeReady");
            mortarChargeAudio = gameObject.AddComponent<AudioSource>();
            mortarChargeAudio.playOnAwake = false;
            mortarChargeAudio.spatialBlend = 0f;
            mortarChargeAudio.volume = 1f;
            mortarChargeAudio.priority = 32;
            turretShotClip = Resources.Load<AudioClip>("DefenseArena/PrecisionLaunch") ??
                Resources.Load<AudioClip>("DefenseArena/EmplacementShot") ??
                Resources.Load<AudioClip>("DefenseAudio/CelTurretShot") ?? Resources.Load<AudioClip>("DefenseAudio/TurretShot");
            metalImpactClip = Resources.Load<AudioClip>("DefenseAudio/MetalImpact");
            burstImpactClip = Resources.Load<AudioClip>("DefenseAudio/BurstImpact");
            heavyImpactClip = Resources.Load<AudioClip>("DefenseAudio/HeavyImpact");
            frostImpactClip = Resources.Load<AudioClip>("DefenseAudio/FrostImpact");
            enemyDestroyedClip = Resources.Load<AudioClip>("DefenseAudio/EnemyDestroyed");
            gateBrokenClip = Resources.Load<AudioClip>("DefenseArena/BlastWallBreak") ??
                Resources.Load<AudioClip>("DefenseAudio/GateBroken");

            if (turretShotClip == null && metalImpactClip == null && burstImpactClip == null &&
                heavyImpactClip == null && frostImpactClip == null && enemyDestroyedClip == null && gateBrokenClip == null)
                return;

            if (arenaCamera.GetComponent<AudioListener>() == null)
                arenaCamera.gameObject.AddComponent<AudioListener>();

            battleAudio = gameObject.AddComponent<AudioSource>();
            battleAudio.playOnAwake = false;
            battleAudio.spatialBlend = 0f;
        }

        private void ResetBattleAudio()
        {
            lowIntegrityWarning = false;
            lowIntegrityMix = 0f;
            nextHull=nextRustle=nextStomp=0;
            if (lowIntegrityAudio) lowIntegrityAudio.volume=0;
            previousTurnWeapon = -1;
            nextTurretTurnSound = 0f;
            if (mortarReloadAudio != null)
                mortarReloadAudio.Stop();
            if (mortarChargeAudio != null)
            {
                mortarChargeAudio.Stop();
                mortarChargeAudio.loop = false;
            }
            if (battleAudio != null)
                battleAudio.Stop();

            nextShotSound = 0f;
            nextShellFlightSound = 0f;
            nextHitSound = 0f;
            nextSniperImpactSound = 0f;
            nextBurstSound = 0f;
            nextDestructionSound = 0f;
            nextGateBrokenSound = 0f;
        }

        private void PlayBattleSound(AudioClip clip, ref float nextTime, float minimumGap, float volume)
        {
            if (AutoGarden && clip)
            {
                if (clip==enemyDestroyedClip) { clip=scatter; volume=.23f; }
                else if (clip==wallHitClip || clip==colossusSlamClip || clip==ogreSlamImpactClip || clip==emberBurstImpactCue) clip=bough;
                else if (clip==gateBrokenClip) clip=snapWood;
                else if (clip==critterStepClip || clip==emberStepClip)
                {
                    if(Time.unscaledTime<nextRustle) return;
                    nextRustle=Time.unscaledTime+.30f;
                    clip=rustle;
                }
                else if (clip==ogreStepClip || clip==colossusStepClip)
                {
                    if(Time.unscaledTime<nextStomp) return;
                    nextStomp=Time.unscaledTime+.42f;
                    clip=stomp;
                    volume*=.68f;
                }
                else if (clip==ogreGrowlClip || clip==critterHissClip || clip==colossusRoarClip) { clip=chitter; volume*=.61f; }
                else if (clip==ogreSlamWindupClip || clip==emberBurstChargeCue) clip=scramble;
                else if (clip==metalImpactClip || clip==heavyImpactClip || clip==burstImpactClip || clip==frostImpactClip) clip=stomp;
            }
            float now = Time.unscaledTime;
            if (battleAudio == null || now < nextTime || !AudioReady(clip))
                return;

            nextTime = now + minimumGap;
            #if UNITY_EDITOR
            TraceSound(clip, volume);
#endif
            battleAudio.PlayOneShot(clip, volume);
        }

        private static bool AudioReady(AudioClip clip)
        {
            if (clip == null) return false;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return clip.loadState == AudioDataLoadState.Loaded;
        }

    }
}
