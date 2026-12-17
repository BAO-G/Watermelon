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
        /// <summary>当前存档结构版本（v2 起增加金币字段）。</summary>
        public const int CurrentVersion = 2;

        // JsonUtility 只序列化 public 字段；值类型字段的默认值由字段初始化器给出。
        public int version = CurrentVersion;
        public int highScore;
        /// <summary>当前金币余额（可被复活等消耗）。</summary>
        public int coins;
        /// <summary>历史累计获得的金币（只增不减，重置存档时清零）。</summary>
        public int totalCoinsEarned;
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
