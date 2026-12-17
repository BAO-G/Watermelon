using System;

namespace Watermelon.Data
{
    /// <summary>本地排行榜条目（JsonUtility 可序列化的普通类）。</summary>
    [Serializable]
    public class LeaderboardEntry
    {
        public string playerName;
        public int score;
        public long claimedUtcTicks;

        public LeaderboardEntry()
        {
        }

        public LeaderboardEntry(string playerName, int score, long claimedUtcTicks)
        {
            this.playerName = playerName;
            this.score = score;
            this.claimedUtcTicks = claimedUtcTicks;
        }
    }
}
