using UnityEngine;

namespace Watermelon.Data
{
    /// <summary>7 日每日奖励配置（ScriptableObject，编辑器可改数值）。</summary>
    [CreateAssetMenu(menuName = "Watermelon/Config/Daily Rewards", fileName = "DailyRewards")]
    public class DailyRewardConfig : ScriptableObject
    {
        [Tooltip("第 1 天到第 7 天的金币奖励")]
        public int[] coinRewards = { 50, 60, 70, 80, 90, 100, 200 };

        /// <summary>取指定天数（0 基）的奖励；越界时回退到最后一档。</summary>
        public int GetReward(int dayIndex)
        {
            if (coinRewards == null || coinRewards.Length == 0) return 0;
            int index = Mathf.Clamp(dayIndex, 0, coinRewards.Length - 1);
            return Mathf.Max(0, coinRewards[index]);
        }

        public int DayCount => coinRewards != null ? coinRewards.Length : 0;
    }
}
