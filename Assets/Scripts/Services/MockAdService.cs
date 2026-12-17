using System;
using System.Collections;
using UnityEngine;

namespace Watermelon.Services
{
    /// <summary>
    /// 模拟广告服务：编辑器内可完整调试激励/插屏/Banner 流程，不联网、不依赖广告账号。
    /// 激励广告用真实时间倒计时，看完才回调 true；去广告开启时不发奖且不展示。
    /// </summary>
    public class MockAdService : MonoBehaviour, IAdService
    {
        [SerializeField]
        [Tooltip("模拟激励广告时长（秒，按真实时间计）")]
        private float mockRewardSeconds = 3f;

        private bool adsRemoved;

        /// <summary>由 GameManager 根据存档的 removeAds 开关同步。</summary>
        public bool AdsRemoved
        {
            get => adsRemoved;
            set => adsRemoved = value;
        }

        /// <summary>模拟广告始终可看，除非玩家已开启去广告。</summary>
        public bool IsRewardedReady => !adsRemoved;

        public void ShowRewarded(Action<bool> onCompleted)
        {
            if (adsRemoved || onCompleted == null)
            {
                onCompleted?.Invoke(false);
                return;
            }

            StartCoroutine(RewardedRoutine(onCompleted));
        }

        private IEnumerator RewardedRoutine(Action<bool> onCompleted)
        {
            Debug.Log("[MockAd] 模拟广告开始，倒计时后发放奖励。");
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, mockRewardSeconds));
            Debug.Log("[MockAd] 模拟广告看完，发放奖励。");
            onCompleted(true);
        }

        public void ShowInterstitial()
        {
            if (adsRemoved) return;
            Debug.Log("[MockAd] 模拟插屏广告。");
        }

        public void ShowBanner(bool show)
        {
            if (adsRemoved) show = false;
            Debug.Log(show ? "[MockAd] 显示模拟 Banner。" : "[MockAd] 隐藏模拟 Banner。");
        }
    }
}
