using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int PrecisionCannon = 0;
        private const int MortarWeapon = 1;
        private const int SniperWeapon = 2;
        private const float SniperChargeTime = 0.62f;
        private const float SniperRange = 12f;
        private const float SniperQuickShotMargin = 0.46f;
        private const float SniperFullChargeMargin = 0.10f;
        private const float SniperFullChargeBossMultiplier = 1.30f;
        private const float SniperQuickShotDamageMultiplier = 0.25f;
        private const float SniperReloadTime = 1f;
        private bool UsesShortSniperCycle => selectedWeapon == SniperWeapon;
        private float SniperAimDuration => (UsesShortSniperCycle ? 0.85f : SniperChargeTime) /
            (1f + 0.20f * Mathf.Min(UpgradeRank(Upgrade.SniperFocus, SniperWeapon), 5));
        private float SniperReloadDuration => Mathf.Max(UsesShortSniperCycle ? 0.80f : 0f,
            (UsesShortSniperCycle ? 1.60f : SniperReloadTime) * EquipmentIntervalMultiplier(SniperWeapon) /
            (1f + 0.12f * Mathf.Min(UpgradeRank(Upgrade.SniperReload, SniperWeapon), 5) +
            0.24f * UpgradeRank(Upgrade.Rate, SniperWeapon)));
        private const float NightBotReturnDelay = 5f / 24f;
        private const float SniperBoltDelay = 0.27f;
        private const float SniperSupportInterval = 3.8f;
        private static readonly Vector2 SniperPivotOffset = Vector2.down * (0.55f * FormationArtScale);

        private SpriteRenderer sniperCarriage;
        private SpriteRenderer sniperDeck;
        private SpriteRenderer sniperAimLine;
        private SpriteRenderer sniperTwinAimLine;
        private SpriteRenderer sniperAimLeft;
        private SpriteRenderer sniperAimRight;
        private SpriteRenderer sniperTracer;
        private SpriteRenderer sniperTracerBand;
        private SpriteRenderer sniperTwinTracer;
        private SpriteRenderer sniperReticle;
        private Material nightBeamMaterial, nightRingMaterial;
        private static readonly int FocusState = Shader.PropertyToID("_Focus");
        private static readonly int BeamState = Shader.PropertyToID("_Beam");
        private Sprite[] sniperFlashFrames;
        private SpriteRenderer nightMask;
        private float nightTurn, nightBrace, nightKick;
        private float nightTurnRate, nightBraceRate;
        private float nightFan, nightFanRate;
        private int nightPoseFrame = -1;
        private float nightReleaseYaw, nightTracking;
        private float NightScale => 1.43f * FormationArtScale / 194f;

        private AudioClip sniperShotClip;
        private AudioClip sniperChargeClip;
        private AudioClip nightReadyClip;
        private float nextNightReady;
        private bool nightReadyPlayed;
        private AudioClip sniperLoadClip;
        private float sniperHeld;
        private float sniperCooldown;
        private const float SniperTracerDuration = 0.11f;
        private float sniperTracerAge;
        private Vector2 sniperTracerStart;
        private Vector2 sniperTracerEnd;
        private float sniperTracerWidth;
        private float sniperTracerBandMargin;
        private Vector2 sniperTwinTracerOffset;
        private float nextSniperSound;
        private float nextSniperImpactSound;
        private float nextSniperChargeSound;
        private float nextSniperLoadSound;
        private bool sniperAiming;
        private bool sniperChargeCue;
        private Vector2 sniperAimPoint;
        private float sniperX;
        private float sniperY;
        private float sniperSupportDelay;
        private float sniperRecoil;
        private Vector2 sniperFacing = Vector2.up;

        private bool MortarAvailable => WeaponAvailableAt(MortarWeapon, Wave);
        private bool SniperAvailable => WeaponAvailableAt(SniperWeapon, Wave);
        private Vector2 SniperOrigin => new Vector2(sniperX, sniperY);
        private Vector2 SniperPivot => SniperOrigin + SniperPivotOffset;
        private Vector2 SniperDeploymentOffset => IsDeploying(SniperWeapon)
            ? Vector2.up * weaponDeploymentOffset : Vector2.zero;

        private void PrepareSniper()
        {
            PrepareNightRig();
            sniperAimLine = Shape("Sniper aim line", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperTwinAimLine = Shape("Sniper twin aim line", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperAimLeft = Shape("Sniper spread left", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperAimRight = Shape("Sniper spread right", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperTracer = Shape("Sniper tracer", square, SniperOrigin, Vector2.one, Color.white, 11);
            sniperTracerBand = Shape("Sniper charged tracer band", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperTwinTracer = Shape("Sniper twin tracer", square, SniperOrigin, Vector2.one, Color.white, 11);
            sniperReticle = Shape("Nightwatch focus",square,SniperOrigin,Vector2.one*.85f,Color.white,12);
            var focusShader = Resources.Load<Shader>("DefenseArena/NightBot/NightwatchFocus");
            nightBeamMaterial = new Material(focusShader);
            nightRingMaterial = new Material(focusShader);
            nightRingMaterial.SetFloat("_Ring",1f);
            sniperAimLine.sharedMaterial = sniperTwinAimLine.sharedMaterial = nightBeamMaterial;
            sniperReticle.sharedMaterial = nightRingMaterial;
            sniperFlashFrames = LoadSniperFrames("SniperFlash");
            nightTurn = 0f;
            sniperShotClip = Resources.Load<AudioClip>("DefenseArena/TrackedSniperReport") ??
                Resources.Load<AudioClip>("DefenseArena/SniperDischarge") ??
                Resources.Load<AudioClip>("DefenseArena/PrecisionLaunch");
            nightReadyClip = Resources.Load<AudioClip>("DefenseArena/NightwatchReady");
            AudioReady(nightReadyClip);
            sniperChargeClip = Resources.Load<AudioClip>("DefenseArena/TrackedSniperAimFoley") ??
                Resources.Load<AudioClip>("DefenseArena/SniperCharge");
            sniperLoadClip = Resources.Load<AudioClip>("DefenseArena/CannonReloadReady") ??
                Resources.Load<AudioClip>("DefenseArena/TrackedSniperReloadCue") ??
                Resources.Load<AudioClip>("DefenseArena/TrackedSniperBolt") ??
                Resources.Load<AudioClip>("DefenseArena/SniperLoadClick");
        }

        private static Sprite[] LoadSniperFrames(string folder)
        {
            Sprite[] frames = Resources.LoadAll<Sprite>("DefenseArena/" + folder);
            System.Array.Sort(frames, (left, right) => string.CompareOrdinal(left.name, right.name));
            return frames;
        }

        private void ResetSniper()
        {
            nightTurn = nightBrace = 0f;
            nightReleaseYaw = nightTracking = nightKick = 0f;
            nightTurnRate = nightBraceRate = 0f;
            nightFan = nightFanRate = 0f;
            nightPoseFrame = -1;
            sniperX = 0f;
            sniperSupportDelay = 0.35f;
            sniperRecoil = 0f;
            sniperCooldown = 0f;
            nextSniperSound = 0f;
            nextNightReady = nextSniperChargeSound = 0f;
            nextSniperLoadSound = 0f;
            sniperTracerAge = 0f;
            sniperTracer.enabled = false;
            sniperTracerBand.enabled = false;
            sniperTracerBandMargin = 0f;
            sniperTwinTracer.enabled = false;
            CancelSniperAim();
        }

        private void RefreshWeaponUnlocks()
        {
            bool cannonVisible = WeaponAvailableAt(PrecisionCannon, Wave) && pendingUnlockedWeapon != PrecisionCannon;
            if (heavyTravelArt != null)
                heavyTravelArt.enabled = cannonVisible;
            if (platformShadow != null)
                platformShadow.gameObject.SetActive(cannonVisible && !AutoGarden && !GardenField);
            mortarMount.gameObject.SetActive(MortarAvailable && pendingUnlockedWeapon != MortarWeapon);
            UpdateSniperArt();
        }

        private void UpdateSniperArt()
        {
            bool visible = SniperAvailable && pendingUnlockedWeapon != SniperWeapon &&
                !(IsDeploying(SniperWeapon) && IsWeaponReveal);
            sniperCarriage.enabled = sniperDeck.enabled = nightMask.enabled = visible;
            nightView.enabled = visible;
            if (!visible) nightLink.enabled = false;
            if (!visible) return;

            Vector2 origin = SniperPivot + SniperDeploymentOffset + Vector2.up * HoverBodyOffset(SniperWeapon);
            float unit = NightScale;
            sniperDeck.transform.localPosition = origin;
            Vector2 look = sniperFacing;
            if (sniperAiming && sniperCooldown <= 0f && TrySniperDirection(out Vector2 direction))
                look = direction;
            float angle = Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg;
            float elapsed = SniperReloadDuration - sniperCooldown;
            bool recovering = sniperCooldown > 0f;
            bool firing = recovering && elapsed < .16f;
            // A visual follow-through survives the gameplay direction reset.
            if (recovering)
            {
                float recovery = Mathf.InverseLerp(.16f, Mathf.Min(.74f, .87f * SniperReloadDuration), elapsed);
                angle = nightReleaseYaw * (1f - Mathf.SmoothStep(0f, 1f, recovery));
            }
            float charge = sniperAiming ? Mathf.Clamp01(sniperHeld / SniperAimDuration) : 0f;
            // Integrate once per rendered frame, even when release and fire both refresh the rig.
            float dt = nightPoseFrame == Time.frameCount ? 0f : Time.deltaTime;
            nightPoseFrame = Time.frameCount;
            if (dt > 0f)
            {
                float scan = !sniperAiming && sniperCooldown <= 0f
                    ? 5f * Mathf.Sin(Time.time * 1.4f) : 0f;
                nightTurn = Mathf.SmoothDamp(nightTurn, angle + scan, ref nightTurnRate,
                    sniperAiming ? .078f : .092f, 550f, dt);
                float brace = sniperAiming ? .42f + .58f * charge : firing ? nightBrace : 0f;
                nightBrace = Mathf.SmoothDamp(nightBrace, brace, ref nightBraceRate, .13f, 12f, dt);
            }
            nightKick = recovering ? Mathf.SmoothStep(0f, 1f, elapsed / .065f) *
                (1f - Mathf.SmoothStep(0f, 1f, (elapsed - .065f) / .22f)) : 0f;
            nightView.transform.localPosition = origin + Vector2.up * (74f * unit);
            sniperCarriage.transform.localPosition = origin + Vector2.up * (61.5f * unit);
            nightMask.transform.localPosition = origin + Vector2.up * (101.5f * unit);
            // Bound only visual slew on a new drag. Pointer and hit tests stay immediate.
            float targetYaw = sniperAiming || firing ? angle : nightTurn;
            if (firing) nightTracking = angle;
            else if (dt > 0f)
            {
                float error = Mathf.Abs(targetYaw - nightTracking);
                float speed = Mathf.Lerp(280f, 570f, Mathf.InverseLerp(4f, 42f, error));
                nightTracking = Mathf.MoveTowards(nightTracking, targetYaw, speed * dt);
            }
            if (dt > 0f)
                nightFan = Mathf.SmoothDamp(nightFan, nightBrace, ref nightFanRate, .115f, 12f, dt);
        }

        private void BeginSniperAim(Vector2 world)
        {
            if (selectedWeapon != SniperWeapon || !SniperAvailable || IsDeploying(SniperWeapon))
                return;
            sniperHeld = 0f;
            nightReadyPlayed = sniperChargeCue = false;
            sniperAimPoint = world;
            sniperAiming = sniperCooldown <= 0f;
        }

        private void CancelSniperAim()
        {
            sniperAiming = false;
            sniperAimLine.enabled = false;
            sniperTwinAimLine.enabled = false;
            sniperAimLeft.enabled = sniperAimRight.enabled = false;
            sniperReticle.enabled = false;
            if (sniperCooldown <= 0f || sniperRecoil <= 0f)
                sniperFacing = Vector2.up;
            UpdateSniperArt();
        }

        private void UpdateSniper(float delta)
        {
            float previousCooldown = sniperCooldown;
            sniperCooldown = Mathf.Max(0f, sniperCooldown - delta);
            if (previousCooldown > 0f && sniperCooldown <= 0f && dragPointer != NoPointer && dragSniperAim)
                BeginSniperAim(sniperAimPoint);
            if (previousCooldown > SniperReloadDuration - SniperBoltDelay &&
                sniperCooldown <= SniperReloadDuration - SniperBoltDelay)
                PlayBattleSound(sniperLoadClip, ref nextSniperLoadSound, 0.35f, WeaponSoundVolume(SniperWeapon, 0.34f));
            sniperTracerAge = Mathf.Max(0f, sniperTracerAge - delta);
            sniperTracer.enabled = sniperTracerAge > 0f;
            sniperTracerBand.enabled = sniperTracer.enabled && sniperTracerBandMargin > 0f;
            sniperTwinTracer.enabled = sniperTracer.enabled && sniperTwinTracerOffset != Vector2.zero;
            if (sniperTracer.enabled)
            {
                float remaining = sniperTracerAge / SniperTracerDuration;
                Vector2 tail = Vector2.Lerp(sniperTracerEnd, sniperTracerStart, remaining * remaining);
                Color tracer = Color.Lerp(WeaponAccent[SniperWeapon], Color.white, remaining * 0.65f);
                tracer.a = remaining;
                float width = sniperTracerWidth * Mathf.Lerp(0.35f, 1f, remaining);
                DrawSniperLine(sniperTracer, tail, sniperTracerEnd, width, tracer);
                if (sniperTracerBand.enabled)
                    DrawSniperLine(sniperTracerBand, tail, sniperTracerEnd, sniperTracerBandMargin * 2f,
                        WithOpacity(tracer, remaining * 0.32f));
                if (sniperTwinTracer.enabled)
                    DrawSniperLine(sniperTwinTracer, tail + sniperTwinTracerOffset, sniperTracerEnd + sniperTwinTracerOffset,
                        width * 0.75f, tracer);
            }
            sniperRecoil = Mathf.MoveTowards(sniperRecoil, 0f, 2.6f * delta);
            if (!sniperAiming)
            {
                if (sniperRecoil <= 0f &&
                    SniperReloadDuration - sniperCooldown >= NightBotReturnDelay)
                    sniperFacing = Vector2.up;
                UpdateSniperArt();
                return;
            }

            if (!TrySniperDirection(out Vector2 direction))
            {
                sniperAimLine.enabled = false;
                sniperTwinAimLine.enabled = false;
                sniperAimLeft.enabled = sniperAimRight.enabled = false;
                sniperReticle.enabled = false;
                sniperFacing = Vector2.up;
                UpdateSniperArt();
                return;
            }

            sniperHeld += Mathf.Max(0f, delta - previousCooldown);
            if (!sniperChargeCue)
            {
                sniperChargeCue = true;
                PlayBattleSound(sniperChargeClip, ref nextSniperChargeSound, 0.35f, 0.38f);
            }
            Vector2 muzzle = SniperMuzzle(direction);
            sniperFacing = direction;
            UpdateSniperArt();
            float charge = Mathf.Clamp01(sniperHeld / SniperAimDuration);
            bool fullyCharged = charge >= 1f;
            if (fullyCharged && !nightReadyPlayed)
            {
                nightReadyPlayed = true;
                PlayBattleSound(nightReadyClip, ref nextNightReady, 0f, WeaponSoundVolume(SniperWeapon, .68f));
            }
            float aimMargin = fullyCharged ? SniperFullChargeMargin : SniperQuickShotMargin;
            Vector2 aimStart = fullyCharged ? muzzle : SniperPivot;
            float aimRange = fullyCharged ? SniperChargedRange(direction) : SniperRange;
            Vector2 end = aimStart + direction * aimRange;
            Enemy target = FindSniperTarget(aimStart, end, aimMargin, fullyCharged);
            bool counterAim = false;
            if (fullyCharged)
            {
                foreach (Enemy enemy in enemies)
                {
                    if (!CanWeakenSlam(enemy) || !TrySniperIntersection(enemy, aimStart, direction, aimRange, out _, aimMargin, true))
                        continue;
                    target = enemy;
                    counterAim = HitsSlamWeakPoint(enemy, SniperPivot, direction);
                    break;
                }
            }
            bool showWeakPoint = target != null && IsGuardedStageBoss(target) && CanWeakenSlam(target);
            Vector2 marker = showWeakPoint ? BossGuardWeakPoint(target) :
                target != null ? SniperTargetCenter(target) : sniperAimPoint;
            float yawError = Mathf.Abs(Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg - nightTracking);
            float aligned = 1f - Mathf.SmoothStep(0f, 1f, yawError / 25f);
            float flash = fullyCharged ? 1f - Mathf.Clamp01((sniperHeld - SniperAimDuration) / .24f) : 0f;
            bool locked = counterAim || (!showWeakPoint && target != null);
            Vector4 focus = new Vector4(charge, sniperHeld, locked ? 1f : 0f, flash);
            Vector2 path = end - muzzle;
            float markerAlong = Vector2.Dot(marker - muzzle, path.normalized);
            nightBeamMaterial.SetVector(FocusState,focus);
            nightBeamMaterial.SetVector(BeamState,new Vector4(path.magnitude,aimMargin,fullyCharged ? 1f : aligned,markerAlong));
            DrawSniperLine(sniperAimLine,muzzle,end,1.12f,Color.white);
            sniperTwinAimLine.enabled = !fullyCharged && UpgradeRank(Upgrade.Twin, SniperWeapon) > 0;
            if (sniperTwinAimLine.enabled)
            {
                Vector2 offset = SniperTwinOffset(direction);
                DrawSniperLine(sniperTwinAimLine,muzzle+offset,end+offset,1.12f,Color.white);
            }
            sniperAimLeft.enabled = sniperAimRight.enabled = false;
            sniperReticle.enabled = true;
            sniperReticle.transform.localPosition = marker;
            nightRingMaterial.SetVector(FocusState,focus);
        }

        private Vector2 SniperMuzzle(Vector2 direction)
        {
            return SniperPivot + direction * (1.43f * FormationArtScale) + Vector2.up * HoverBodyOffset(SniperWeapon);
        }

        private bool TrySniperDirection(out Vector2 direction)
        {
            Vector2 aim = sniperAimPoint - SniperOrigin;
            direction = Vector2.zero;
            if (aim.y < 0.60f || aim.sqrMagnitude < 1.2f)
                return false;
            direction = (sniperAimPoint - SniperPivot).normalized;
            return true;
        }

        private void ReleaseSniperAim()
        {
            if (!sniperAiming)
                return;
            bool firing = TrySniperDirection(out Vector2 direction);
            float charge = Mathf.Clamp01(sniperHeld / SniperAimDuration);
            CancelSniperAim();
            if (firing)
                FireSniper(direction, charge >= 1f ? 1f : 0f);
        }

        private void AdvanceSniperSupport(float delta)
        {
            if (!SniperAvailable || selectedWeapon == SniperWeapon || IsDeploying(SniperWeapon) || !SupportCanFire(SniperWeapon))
                return;

            sniperSupportDelay = Mathf.Max(0f, sniperSupportDelay - delta);
            if (sniperSupportDelay > 0f || sniperCooldown > 0f)
                return;

            Enemy best = null;
            float bestScore = float.NegativeInfinity;
            foreach (Enemy enemy in enemies)
            {
                Vector2 target = SniperTargetCenter(enemy);
                Vector2 offset = target - SniperPivot;
                if (enemy.Health <= 0f || enemy.Type == EnemyType.BuildCarrier || target.y > PortraitCameraSize - 1f ||
                    offset.y < 0.8f || offset.sqrMagnitude > SniperRange * SniperRange)
                    continue;
                float score = (IsLargeEnemy(enemy.Type) ? 5f : 0f) - offset.magnitude;
                if (score > bestScore)
                {
                    best = enemy;
                    bestScore = score;
                }
            }

            if (best == null)
                return;

            float interval = selectedWeapon == PrecisionCannon ? 5.5f : SniperSupportInterval;
            sniperSupportDelay = interval * EquipmentIntervalMultiplier(SniperWeapon) / (1f + 0.24f * UpgradeRank(Upgrade.Rate, SniperWeapon));
            FireSniper((SniperTargetCenter(best) - SniperPivot).normalized, 1f);
        }

        private void FireSniper(Vector2 direction, float charge)
        {
#if UNITY_EDITOR
            CountTraceShot(SniperWeapon);
            if (selectedWeapon == SniperWeapon)
                campaignAudit?.CountProfilePointerShot(SniperWeapon, direction, charge >= 1f);
#endif
            nightReleaseYaw = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            sniperCooldown = SniperReloadDuration;
            sniperFacing = direction;
            sniperRecoil = 0.38f;
            UpdateSniperArt();
            bool manual = selectedWeapon == SniperWeapon;
            bool fullyCharged = manual && charge >= 1f;
            bool quickShot = manual && !fullyCharged;
            Vector2 muzzle = SniperMuzzle(direction);
            Vector2 start = fullyCharged ? muzzle : SniperPivot;
            float range = fullyCharged ? SniperChargedRange(direction) : SniperRange;
            Vector2 end = start + direction * range;
            // A charged shot clears only the one visible line, even with the Twin upgrade.
            int twinRank = fullyCharged ? 0 : UpgradeRank(Upgrade.Twin, SniperWeapon);
            Vector2 twinOffset = twinRank > 0 ? SniperTwinOffset(direction) : Vector2.zero;
            float twinDamage = twinRank > 0 ? TwinShotMultiplier(twinRank) : 0f;
            float baseDamage = Mathf.Lerp(65f, 145f, charge) + 8f * UpgradeRank(Upgrade.Power, SniperWeapon) +
                5f * UpgradeRank(Upgrade.Mortar, SniperWeapon);
            int chill = UpgradeRank(Upgrade.Chill, SniperWeapon);
            int stagger = Mathf.Min(UpgradeRank(Upgrade.SniperStagger, SniperWeapon), 5);
            float damageScale = WeaponDamageScale(SniperWeapon);
            float shotMargin = quickShot ? SniperQuickShotMargin : fullyCharged ? SniperFullChargeMargin : 0f;
            int hitCount = 0;
            int previousKills = kills;
            var trialHits = sniperTrialActive ? new System.Collections.Generic.List<string>() : null;
            foreach (Enemy target in enemies)
            {
                bool primary = TrySniperIntersection(target, start, direction, range, out _, shotMargin, fullyCharged);
                bool secondary = twinRank > 0 &&
                    TrySniperIntersection(target, start + twinOffset, direction, SniperRange, out _, shotMargin);
                if (!primary && !secondary)
                    continue;

                bool boss = target.Type == EnemyType.Boss || target.Type == EnemyType.Colossus;
                float damage = target.Health;
                bool clearOrdinary = fullyCharged && target.Type != EnemyType.BuildCarrier && !boss;
                if (!clearOrdinary)
                {
                    damage = boss ? baseDamage * 3f *
                        (1f + 0.17f * Mathf.Min(UpgradeRank(Upgrade.SniperHunter, SniperWeapon), 6)) : baseDamage;
                    if (target.Health <= target.MaxHealth * 0.30f)
                        damage *= 1f + 0.25f * Mathf.Min(UpgradeRank(Upgrade.SniperFinish, SniperWeapon), 6);
                    float primaryScale = fullyCharged && boss ? SniperFullChargeBossMultiplier : 1f;
                    if (fullyCharged && target.Type == EnemyType.BuildCarrier)
                        primaryScale = 1.25f;
                    damage *= (primary ? primaryScale : 0f) + (secondary ? twinDamage : 0f);
                    if (quickShot)
                        damage *= sniperTrialActive ? SniperTrialQuickShotDamage / baseDamage : SniperQuickShotDamageMultiplier;
                }

                if (fullyCharged && primary && CanWeakenSlam(target) &&
                    HitsSlamWeakPoint(target, start, direction))
                {
                    TryBreakBossGuard(target);
                    target.SlamWeakened = true;
                }
                DamageEnemy(target, clearOrdinary ? target.Health : damage * damageScale, chill, direction, 1f + stagger * 0.13f);
#if UNITY_EDITOR
                if (selectedWeapon != SniperWeapon)
                    RecordCampaignCannonSupportKill(target, "夜哨");
#endif
                target.SlowTime = Mathf.Max(target.SlowTime, stagger * 0.22f);
                if (trialHits != null && trialEnemyLabels.TryGetValue(target, out string label))
                    trialHits.Add(label);
                if (hitCount++ < 4 || boss)
                {
                    Vector2 impact = SniperTargetCenter(target);
                    if (!ContactAt(impact,direction,boss ? 1.2f : .96f,ContactKind.Pierce,
                        new Color32(196,156,255,255),(heavyShotEffect?.Length ?? 0)/42f))
                        PlayBattleEffect(heavyShotEffect, impact, Mathf.Clamp(target.Size * 0.8f, 0.92f, 1.8f), 42f,
                            waitForWaveEnd: true);
                }
            }
            if (hitCount > 0)
            {
                PlayBattleSound(heavyImpactClip ?? metalImpactClip, ref nextSniperImpactSound, 0.10f, WeaponSoundVolume(SniperWeapon, 0.62f));
                RemoveDefeatedEnemies();
            }
            if (trialHits != null)
                RecordSniperTrialShot(fullyCharged, kills - previousKills, trialHits);
            PlayBattleEffect(sniperFlashFrames, muzzle, 0.95f + charge * 0.32f, 32f);
            if (Vector2.Dot(end - muzzle, direction) > 0f)
            {
                sniperTracerStart = muzzle;
                sniperTracerEnd = end;
                sniperTracerWidth = 0.045f + charge * 0.025f;
                sniperTracerAge = SniperTracerDuration;
                sniperTracerBandMargin = manual ? (fullyCharged ? SniperFullChargeMargin : SniperQuickShotMargin) : 0f;
                sniperTwinTracerOffset = twinOffset;
                DrawSniperLine(sniperTracer, muzzle, end, sniperTracerWidth, Color.white);
                sniperTracerBand.enabled = sniperTracerBandMargin > 0f;
                if (sniperTracerBand.enabled)
                    DrawSniperLine(sniperTracerBand, muzzle, end, sniperTracerBandMargin * 2f,
                        WithOpacity(WeaponAccent[SniperWeapon], 0.35f));
                sniperTwinTracer.enabled = twinRank > 0;
                if (sniperTwinTracer.enabled)
                    DrawSniperLine(sniperTwinTracer, muzzle + twinOffset, end + twinOffset,
                        sniperTracerWidth * 0.75f, Color.white);
            }
            if (selectedWeapon == SniperWeapon)
                KickImpactCamera(-direction, hitCount > 0 ? 0.080f : 0.046f, 0.16f);
            PlayBattleSound(sniperShotClip ?? turretShotClip, ref nextSniperSound, 0.3f, WeaponSoundVolume(SniperWeapon, 0.74f));
        }

        private Vector2 SniperTwinOffset(Vector2 direction) =>
            new Vector2(direction.y, -direction.x) * (SniperPivot.x > 0f ? -0.72f : 0.72f);

        private static void DrawSniperLine(SpriteRenderer view, Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 offset = end - start;
            view.enabled = true;
            view.color = color;
            view.transform.localPosition = (start + end) * 0.5f;
            view.transform.localScale = new Vector3(width, offset.magnitude, 1f);
            view.transform.localRotation = Quaternion.FromToRotation(Vector3.up, offset);
        }

        private Vector2 SniperTargetCenter(Enemy enemy)
        {
            Vector2 center = EnemyAimPoint(enemy);
            if (enemy.Type == EnemyType.Colossus)
                center.y = Mathf.Min(center.y - enemy.Size * 0.30f, PortraitCameraSize - 0.7f);
            return center;
        }

        private Vector2 BossGuardWeakPoint(Enemy enemy) =>
            SniperTargetCenter(enemy) + new Vector2(enemy.Size * 0.35f, enemy.Size * 0.18f);

        private bool HitsSlamWeakPoint(Enemy enemy, Vector2 start, Vector2 direction)
        {
            if (!IsGuardedStageBoss(enemy))
                return true;

            Vector2 offset = BossGuardWeakPoint(enemy) - start;
            return Mathf.Abs(offset.x * direction.y - offset.y * direction.x) <= 0.18f;
        }

        private float SniperChargedRange(Vector2 direction) =>
            SniperRange - Vector2.Dot(SniperMuzzle(direction) - SniperPivot, direction);

        private Enemy FindSniperTarget(Vector2 start, Vector2 end, float extraWidth, bool narrow = false)
        {
            Enemy nearest = null;
            float nearestDistance = Vector2.Distance(start, end);
            Vector2 direction = (end - start).normalized;
            foreach (Enemy enemy in enemies)
            {
                if (!TrySniperIntersection(enemy, start, direction, nearestDistance, out float projection, extraWidth, narrow))
                    continue;
                nearestDistance = projection;
                nearest = enemy;
            }
            return nearest;
        }

        private bool TrySniperIntersection(Enemy enemy, Vector2 start, Vector2 direction, float range,
            out float projection, float extraWidth = 0f, bool narrow = false)
        {
            projection = 0f;
            if (enemy.Health <= 0f || (enemy.Type == EnemyType.BuildCarrier && selectedWeapon != SniperWeapon))
                return false;

            Vector2 offset = SniperTargetCenter(enemy) - start;
            projection = Vector2.Dot(offset, direction);
            if (narrow)
            {
                // Intersect the visible beam with the enemy's body. A grazing body counts,
                // but there is no aim-assist padding or extra band around the beam.
                Vector2 body = enemy.CrowdBodyHalfSize.x > 0f ? enemy.CrowdBodyHalfSize : enemy.CrowdHalfSize;
                if (SniperBeamOverlapsBody(offset, body, direction, range, extraWidth))
                {
                    projection = Mathf.Clamp(projection, 0f, range);
                    return true;
                }
                if (!IsGuardedStageBoss(enemy))
                    return false;

                // A separately marked weak point can also be hit by the same beam.
                Vector2 weakOffset = BossGuardWeakPoint(enemy) - start;
                projection = Vector2.Dot(weakOffset, direction);
                return SniperBeamOverlapsBody(weakOffset, Vector2.zero, direction, range, extraWidth);
            }

            if (projection <= 0f || projection > range)
                return false;
            float radius = Mathf.Min(enemy.Size * 0.43f + (UsesShortSniperCycle ? 0.34f : 0.12f), 1.65f) + extraWidth;
            return (offset - direction * projection).sqrMagnitude <= radius * radius;
        }

        private static bool SniperBeamOverlapsBody(Vector2 bodyOffset, Vector2 bodyHalfSize,
            Vector2 direction, float range, float beamHalfWidth)
        {
            // Separating axes for the finite beam rectangle and the body's axis-aligned box.
            Vector2 side = new Vector2(-direction.y, direction.x);
            float halfRange = range * 0.5f;
            Vector2 delta = bodyOffset - direction * halfRange;
            float x = Mathf.Abs(direction.x);
            float y = Mathf.Abs(direction.y);
            return Mathf.Abs(Vector2.Dot(delta, direction)) <= halfRange + x * bodyHalfSize.x + y * bodyHalfSize.y &&
                Mathf.Abs(Vector2.Dot(delta, side)) <= beamHalfWidth + y * bodyHalfSize.x + x * bodyHalfSize.y &&
                Mathf.Abs(delta.x) <= bodyHalfSize.x + x * halfRange + y * beamHalfWidth &&
                Mathf.Abs(delta.y) <= bodyHalfSize.y + y * halfRange + x * beamHalfWidth;
        }
    }
}
