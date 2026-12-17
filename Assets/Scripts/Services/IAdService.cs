using System;

namespace Watermelon.Services
{
    /// <summary>
    /// 广告服务抽象。真实 SDK 尚未接入，当前只有 Mock 实现；
    /// 激励广告只在 onCompleted(true) 时发奖，展示失败/未完成一律 false。
    /// </summary>
    public interface IAdService
    {
        /// <summary>去广告开关（由 GameManager 从存档同步）。</summary>
        bool AdsRemoved { get; set; }

        /// <summary>当前是否有可展示的激励广告。</summary>
        bool IsRewardedReady { get; }

        /// <summary>展示激励广告；完成后回调，参数为是否看完并发奖。</summary>
        void ShowRewarded(Action<bool> onCompleted);

        /// <summary>展示插屏广告（去广告开启时应由调用方或实现方屏蔽）。</summary>
        void ShowInterstitial();

        /// <summary>显示/隐藏 Banner（去广告开启时应由实现方屏蔽）。</summary>
        void ShowBanner(bool show);
    }
}
