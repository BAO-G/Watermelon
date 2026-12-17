using System;

namespace Watermelon.Data
{
    /// <summary>
    /// 7 日每日奖励服务（纯 C#，时钟可注入以便测试跨天与断签）。
    /// 规则：按 UTC 自然日判断；连续领取时天数索引递增并循环；断签后从第 1 天重新开始；同一天只能领一次。
    /// </summary>
    public sealed class DailyRewardService
    {
        private static readonly DateTime UtcEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly SaveService save;
        private readonly DailyRewardConfig config;
        private readonly Func<DateTime> utcNow;

        public DailyRewardService(SaveService save, DailyRewardConfig config, Func<DateTime> utcNow = null)
        {
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.config = config;
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>把 UTC 日期转成自 1970-01-01 起的天数序号。</summary>
        public static int ToUtcDay(DateTime date)
        {
            return (int)(date.ToUniversalTime().Date - UtcEpoch).TotalDays;
        }

        private int TodayDay => ToUtcDay(utcNow());

        /// <summary>今天是否可领取。</summary>
        public bool CanClaim => save.Profile.lastClaimUtcDay != TodayDay;

        /// <summary>下一次领取的 0 基天数索引（0..6）。</summary>
        public int NextDayIndex => Math.Max(0, save.Profile.dailyRewardDayIndex % 7);

        /// <summary>下一次可领取的金币数。</summary>
        public int NextRewardCoins => config != null ? config.GetReward(NextDayIndex) : 0;

        /// <summary>尝试领取今日奖励；成功时入账并保存，失败时 coins 为 0。</summary>
        public bool TryClaim(out int coins)
        {
            int today = TodayDay;
            if (save.Profile.lastClaimUtcDay == today)
            {
                coins = 0;
                return false;
            }

            int streak = save.Profile.dailyRewardStreak;
            if (save.Profile.lastClaimUtcDay < 0 || today - save.Profile.lastClaimUtcDay != 1)
            {
                streak = 0;
            }

            int dayIndex = streak % 7;
            coins = config != null ? config.GetReward(dayIndex) : 0;
            save.SetDailyRewardState((dayIndex + 1) % 7, streak + 1, today);
            if (coins > 0)
            {
                save.AddCoins(coins);
            }
            return true;
        }
    }
}
