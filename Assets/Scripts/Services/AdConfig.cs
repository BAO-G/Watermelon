using System;
using UnityEngine;

namespace Watermelon.Services
{
    /// <summary>广告触发点与频控配置（可序列化在 GameManager 上）。</summary>
    [Serializable]
    public class AdConfig
    {
        [Tooltip("金币复活消耗")]
        public int reviveCoinCost = 50;

        [Tooltip("每 N 局尝试一次插屏广告；0 表示关闭")]
        public int interstitialEveryGames = 3;

        [Tooltip("是否启用插屏广告（去广告开关会再次屏蔽）")]
        public bool enableInterstitial = true;

        [Tooltip("是否在首页显示 Banner（去广告开关会再次屏蔽）")]
        public bool enableBanner;
    }
}
