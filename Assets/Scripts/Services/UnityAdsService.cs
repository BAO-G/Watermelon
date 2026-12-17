using System;
using UnityEngine;
using UnityEngine.Advertisements;

namespace Watermelon.Services
{
    /// <summary>
    /// 真实 Unity Ads（Advertisement Legacy 4.12）服务，遵循本项目 IAdService 架构。
    /// ID 留空时不初始化，GameManager 会回退 MockAdService；
    /// 填入自己的 Game ID / Placement ID 并勾选 useRealAds 后可切换真实广告。
    /// 不复制参照项目的代码与 ID。
    /// </summary>
    public class UnityAdsService : MonoBehaviour, IAdService,
        IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
    {
        [Header("Unity Dashboard 的 ID（必须填自己的，不能借用其它项目）")]
        [SerializeField] private string androidGameId = "";
        [SerializeField] private string rewardedPlacementId = "";
        [SerializeField] private string interstitialPlacementId = "";
        [SerializeField] private string bannerPlacementId = "";
        [SerializeField] private bool testMode = true;

        private bool adsRemoved;
        private bool rewardedReady;
        private bool interstitialReady;
        private bool bannerShowing;
        private Action<bool> pendingRewardedCallback;

        /// <summary>去广告开关：开启时屏蔽插屏/Banner，激励入口由 UI 层隐藏。</summary>
        public bool AdsRemoved
        {
            get => adsRemoved;
            set
            {
                adsRemoved = value;
                if (value && bannerShowing) ShowBanner(false);
            }
        }

        /// <summary>是否具备初始化所需的最小配置。</summary>
        public bool HasValidConfig =>
            !string.IsNullOrEmpty(androidGameId) && !string.IsNullOrEmpty(rewardedPlacementId);

        public bool IsRewardedReady => HasValidConfig && !adsRemoved && rewardedReady;

        private void Start()
        {
            if (!HasValidConfig)
            {
                Debug.Log("[UnityAdsService] ID 未配置（testMode=" + testMode +
                    "，banner='" + bannerPlacementId + "'），真实广告不初始化；GameManager 使用 MockAdService。");
                return;
            }
            if (!Advertisement.isInitialized && Advertisement.isSupported)
            {
                Advertisement.Initialize(androidGameId, testMode, this);
            }
        }

        public void ShowRewarded(Action<bool> onCompleted)
        {
            if (!IsRewardedReady || onCompleted == null || pendingRewardedCallback != null)
            {
                onCompleted?.Invoke(false);
                return;
            }
            pendingRewardedCallback = onCompleted;
            Advertisement.Show(rewardedPlacementId, this);
        }

        public void ShowInterstitial()
        {
            if (adsRemoved || !HasValidConfig || string.IsNullOrEmpty(interstitialPlacementId) || !interstitialReady)
            {
                return;
            }
            Advertisement.Show(interstitialPlacementId, this);
        }

        public void ShowBanner(bool show)
        {
            if (!show || adsRemoved || string.IsNullOrEmpty(bannerPlacementId))
            {
                if (bannerShowing) Advertisement.Banner.Hide();
                bannerShowing = false;
                return;
            }
            Advertisement.Banner.SetPosition(BannerPosition.BOTTOM_CENTER);
            Advertisement.Banner.Load(bannerPlacementId);
            Advertisement.Banner.Show(bannerPlacementId);
            bannerShowing = true;
        }

        private void LoadRewarded()
        {
            rewardedReady = false;
            if (HasValidConfig) Advertisement.Load(rewardedPlacementId, this);
        }

        private void LoadInterstitial()
        {
            interstitialReady = false;
            if (HasValidConfig && !string.IsNullOrEmpty(interstitialPlacementId))
            {
                Advertisement.Load(interstitialPlacementId, this);
            }
        }

        public void OnInitializationComplete()
        {
            LoadRewarded();
            LoadInterstitial();
        }

        public void OnInitializationFailed(UnityAdsInitializationError error, string message)
        {
            Debug.LogWarning("[UnityAdsService] 初始化失败：" + error + " - " + message);
        }

        public void OnUnityAdsAdLoaded(string placementId)
        {
            if (placementId == rewardedPlacementId) rewardedReady = true;
            else if (placementId == interstitialPlacementId) interstitialReady = true;
        }

        public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
        {
            Debug.LogWarning("[UnityAdsService] 广告加载失败：" + placementId + " - " + error);
            if (placementId == rewardedPlacementId) rewardedReady = false;
            else if (placementId == interstitialPlacementId) interstitialReady = false;
        }

        public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState showCompletionState)
        {
            bool completed = showCompletionState == UnityAdsShowCompletionState.COMPLETED;
            if (placementId == rewardedPlacementId)
            {
                Action<bool> callback = pendingRewardedCallback;
                pendingRewardedCallback = null;
                rewardedReady = false;
                callback?.Invoke(completed);
                LoadRewarded();
            }
            else if (placementId == interstitialPlacementId)
            {
                interstitialReady = false;
                LoadInterstitial();
            }
        }

        public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
        {
            if (placementId == rewardedPlacementId)
            {
                Action<bool> callback = pendingRewardedCallback;
                pendingRewardedCallback = null;
                rewardedReady = false;
                callback?.Invoke(false);
                LoadRewarded();
            }
            else if (placementId == interstitialPlacementId)
            {
                interstitialReady = false;
                LoadInterstitial();
            }
        }

        public void OnUnityAdsShowStart(string placementId) { }

        public void OnUnityAdsShowClick(string placementId) { }
    }
}
