using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using TTSDK;
#endif

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [Header("Douyin Rewarded Video")]
        [Tooltip("Use real rewarded videos in the Douyin WebGL build. Unity Play Mode always uses the local demo.")]
        [SerializeField] private bool useDouyinRewardedAds;
        [Tooltip("Rewarded video adUnitId from the same Douyin app configured in TTSDK Build Tool.")]
        [SerializeField] private string douyinRewardedAdUnitId = "";

        private RewardAd failedDouyinAd;
        private bool douyinAdShowing;
        private bool DouyinAdFailed => failedDouyinAd != RewardAd.None;
        private float douyinAdLoadTimeLeft;

#if UNITY_WEBGL && !UNITY_EDITOR
        private TTRewardedVideoAd douyinAd;
        private bool douyinSdkReady;
        private int douyinAdRequest;
#endif

        private bool UseLiveAds
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return useDouyinRewardedAds && !string.IsNullOrWhiteSpace(douyinRewardedAdUnitId);
#else
                return false;
#endif
            }
        }

#if UNITY_EDITOR
        [Tooltip("Preview rewarded offers with the local demo in the editor only.")]
        [SerializeField] private bool previewRewardedAds = true;
        private bool AdsAvailable => previewRewardedAds;
#else
        private bool AdsAvailable => UseLiveAds;
#endif
        private bool DroneBonusReady => state == RunState.Ready && Depot.droneOpened && !Depot.droneBonus;
        private bool OfflineBonusReady => state == RunState.Ready && Depot.bonusCargo>0 && !Depot.bonusUsed;
        private string adDay;
        private int promisedCargo;
        [SerializeField] private bool reportRewardEvents;
        private enum AdStep { Offer, Request, Loaded, Cancel, Fail, Complete, Reward, Expired }
        private int visibleOffers;
        private int offeredThisFrame;
        private void Offer(RewardAd slot)
        {
            if (Event.current.type != EventType.Repaint || !GUI.enabled || !AdsAvailable) return;
            int bit = 1 << (int)slot;
            if ((visibleOffers & bit)==0) TrackAd(slot,AdStep.Offer);
            offeredThisFrame |= bit;
        }

        private void TrackAd(RewardAd slot, AdStep step)
        {
            if (slot == RewardAd.None) return;
#if UNITY_EDITOR
            Debug.Log($"[IAA demo] {slot} {step}");
#elif UNITY_WEBGL
            if (!UseLiveAds) return;
            string key = "IAA." + slot + "." + step;
            PlayerPrefs.SetInt(key,PlayerPrefs.GetInt(key,0)+1);
            if (step == AdStep.Cancel || step == AdStep.Fail || step == AdStep.Reward || step == AdStep.Expired)
                PlayerPrefs.Save();
            if (reportRewardEvents)
            {
                try
                {
                    TT.ReportAnalytics("supply_video",new System.Collections.Generic.Dictionary<string,string>
                    {
                        { "placement", slot.ToString() }, { "step", step.ToString() },
                        { "stage", (stageIndex+1).ToString() }
                    });
                }
                catch (System.Exception error) { Debug.LogWarning(error.Message); }
            }
#endif
        }

        private void StartDouyinAd()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(douyinRewardedAdUnitId))
            {
                FailDouyinAd("No rewarded ad unit ID configured.");
                return;
            }

            int request = ++douyinAdRequest;
            douyinAdLoadTimeLeft = 15f;
            try
            {
                if (douyinSdkReady)
                {
                    LoadDouyinAd(request);
                    return;
                }

                TT.InitSDK((code, environment) =>
                {
                    if (request != douyinAdRequest || rewardAd == RewardAd.None)
                        return;

                    if (code != 0)
                    {
                        FailDouyinAd($"TTSDK initialization callback returned {code}.");
                        return;
                    }

                    douyinSdkReady = true;
                    LoadDouyinAd(request);
                });
            }
            catch (System.Exception exception)
            {
                FailDouyinAd(exception.Message);
            }
#else
            FailDouyinAd("Real ads require the Douyin Unity WebGL player.");
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void LoadDouyinAd(int request)
        {
            try
            {
                var ad = TT.CreateRewardedVideoAd(new CreateRewardedVideoAdParam
                {
                    AdUnitId = douyinRewardedAdUnitId.Trim()
                });
                if (ad == null)
                {
                    FailDouyinAd("TTSDK did not create a rewarded ad.");
                    return;
                }

                douyinAd = ad;
                bool showRequested = false;
                ad.OnLoad += () =>
                {
                    if (request != douyinAdRequest || showRequested)
                        return;

                    showRequested = true;
                    TrackAd(rewardAd,AdStep.Loaded);
                    douyinAdLoadTimeLeft = 120f;
                    douyinAdShowing = true;
                    try
                    {
                        ad.Show();
                    }
                    catch (System.Exception exception)
                    {
                        FailDouyinAd(exception.Message);
                    }
                };
                ad.OnError += (code, message) =>
                {
                    if (request == douyinAdRequest)
                        FailDouyinAd($"TTSDK rewarded ad error {code}: {message}");
                };
                ad.OnClose += (ended, count) =>
                {
                    if (request != douyinAdRequest || !showRequested)
                        return;

                    FinishDouyinAd(ended);
                };
                ad.Load();
            }
            catch (System.Exception exception)
            {
                FailDouyinAd(exception.Message);
            }
        }
#endif

        private void AdvanceDouyinAd(float delta)
        {
            if (douyinAdLoadTimeLeft <= 0f)
                return;

            douyinAdLoadTimeLeft -= delta;
            if (douyinAdLoadTimeLeft <= 0f)
                FailDouyinAd("TTSDK rewarded ad timed out.");
        }

        private void FailDouyinAd(string detail)
        {
            Debug.LogWarning($"Douyin rewarded video: {detail}", this);
            if (rewardAd == RewardAd.None) return;
            TrackAd(rewardAd,AdStep.Fail);
            failedDouyinAd = rewardAd;
            CancelDouyinAd();
        }

        private void RetryDouyinAd()
        {
            RewardAd placement = failedDouyinAd;
            DismissDouyinAdError();
            if (placement != RewardAd.None)
                OpenAd(placement);
        }

        private void DismissDouyinAdError()
        {
            failedDouyinAd = RewardAd.None;
        }

        private void FinishDouyinAd(bool fullyWatched)
        {
            ReleaseDouyinAd();
            if (fullyWatched)
                GrantAdReward();
            else
                CancelAd();
        }

        private void CancelDouyinAd()
        {
            CancelAd();
            ReleaseDouyinAd();
        }

        private void ReleaseDouyinAd()
        {
            douyinAdLoadTimeLeft = 0f;
            douyinAdShowing = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            douyinAdRequest++;
            var ad = douyinAd;
            douyinAd = null;
            try
            {
                ad?.Destroy();
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"TTSDK could not release the rewarded video: {exception.Message}", this);
            }
#endif
        }
    }
}
