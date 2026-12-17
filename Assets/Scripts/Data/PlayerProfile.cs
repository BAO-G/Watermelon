using System;

namespace Watermelon.Data
{
    /// <summary>
    /// 玩家存档（以 JSON 存于 PlayerPrefs）。
    /// 约定：新增/变更字段时必须提升 CurrentVersion，并在 SaveService.Load() 中补充迁移逻辑。
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        /// <summary>当前存档结构版本（v2 金币，v3 每日奖励/排行榜/去广告开关）。</summary>
        public const int CurrentVersion = 3;

        // JsonUtility 只序列化 public 字段；值类型字段的默认值由字段初始化器给出。
        public int version = CurrentVersion;
        public int highScore;
        /// <summary>当前金币余额（可被复活等消耗）。</summary>
        public int coins;
        /// <summary>历史累计获得的金币（只增不减，重置存档时清零）。</summary>
        public int totalCoinsEarned;
        /// <summary>每日奖励下一次领取的 0 基天数索引（0..6）。</summary>
        public int dailyRewardDayIndex;
        /// <summary>连续领取天数（断签归零；记录累计天数，取模 7 得到当日索引）。</summary>
        public int dailyRewardStreak;
        /// <summary>最近一次领取日的 UTC 天数序号（1970-01-01 起算）；-1 表示未领过。</summary>
        public int lastClaimUtcDay = -1;
        /// <summary>去广告开关（预留：屏蔽插屏/Banner，激励广告仍可由玩家主动选择）。</summary>
        public bool removeAds;
        /// <summary>本地排行榜 Top 10（JsonUtility 用数组而非字典）。</summary>
        public LeaderboardEntry[] leaderboard = new LeaderboardEntry[0];
        /// <summary>累计游戏局数（插屏频控用）。</summary>
        public int gamesPlayed;
        public bool soundOn = true;
        public bool musicOn = true;
        public bool hapticsOn = true;
        public bool tutorialSeen;

        /// <summary>创建一份默认存档（最高分/金币 0，音效/音乐/震动全开，教程未看过）。</summary>
        public static PlayerProfile CreateDefault()
        {
            return new PlayerProfile();
        }

        /// <summary>浅拷贝（字段均为值类型，足够作为快照使用）。</summary>
        public PlayerProfile Clone()
        {
            return (PlayerProfile)MemberwiseClone();
        }
    }
}
