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
        private Action<bool> pendingRewardedCallback;
        private Coroutine rewardedRoutine;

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
            if (adsRemoved || onCompleted == null || pendingRewardedCallback != null)
            {
                onCompleted?.Invoke(false);
                return;
            }

            pendingRewardedCallback = onCompleted;
            rewardedRoutine = StartCoroutine(RewardedRoutine());
        }

        private IEnumerator RewardedRoutine()
        {
            Debug.Log("[MockAd] 模拟广告开始，倒计时后发放奖励。");
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, mockRewardSeconds));
            Debug.Log("[MockAd] 模拟广告看完，发放奖励。");
            FinishRewarded(true, "看完");
        }

        // 结束当前模拟广告并回调；success=false 时调用方不会发奖
        private void FinishRewarded(bool success, string reason)
        {
            if (pendingRewardedCallback == null) return;
            if (rewardedRoutine != null)
            {
                StopCoroutine(rewardedRoutine);
                rewardedRoutine = null;
            }
            Action<bool> callback = pendingRewardedCallback;
            pendingRewardedCallback = null;
            Debug.Log("[MockAd] 模拟广告结束：" + reason + "，发奖=" + success);
            callback(success);
        }

        /// <summary>调试：立即走“看完”分支（正常 3 秒倒计时也会走这里）。</summary>
        public void DebugFinishNow() => FinishRewarded(true, "立即看完");

        /// <summary>调试：走“播放失败”分支，不发奖。</summary>
        public void DebugFail() => FinishRewarded(false, "播放失败");

        /// <summary>调试：走“用户跳过”分支，不发奖。</summary>
        public void DebugSkip() => FinishRewarded(false, "用户跳过");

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
