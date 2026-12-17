using System;
using NUnit.Framework;
using UnityEngine;
using Watermelon.Data;

namespace Watermelon.Tests
{
    /// <summary>P1 服务层测试：每日奖励（注入时钟）、排行榜、去广告开关。</summary>
    public class P1ServicesTests
    {
        private sealed class InMemorySaveStorage : ISaveStorage
        {
            public string ProfileJson;
            public string Backup;
            public bool HasLegacy;
            public int LegacyHighScore;

            public string ReadProfile() => ProfileJson;
            public void WriteProfile(string json) { ProfileJson = json; }
            public string ReadCorruptBackup() => Backup;
            public void WriteCorruptBackup(string raw) { Backup = raw; }
            public bool TryReadLegacyHighScore(out int highScore)
            {
                highScore = LegacyHighScore;
                return HasLegacy;
            }
        }

        private static SaveService LoadNew(InMemorySaveStorage store)
        {
            var service = new SaveService(store, _ => { }, _ => { }, _ => { });
            service.Load();
            return service;
        }

        private static DailyRewardConfig MakeConfig()
        {
            var config = ScriptableObject.CreateInstance<DailyRewardConfig>();
            config.coinRewards = new[] { 10, 20, 30, 40, 50, 60, 70 };
            return config;
        }

        [Test]
        public void DailyReward_SameUtcDay_CannotClaimTwice()
        {
            var store = new InMemorySaveStorage();
            var save = LoadNew(store);
            DateTime now = new DateTime(2026, 12, 17, 3, 0, 0, DateTimeKind.Utc);
            var service = new DailyRewardService(save, MakeConfig(), () => now);

            Assert.IsTrue(service.TryClaim(out int first));
            Assert.AreEqual(10, first);
            Assert.IsFalse(service.TryClaim(out int second));
            Assert.AreEqual(0, second);
            Assert.AreEqual(10, save.Profile.coins);
        }

        [Test]
        public void DailyReward_ConsecutiveDays_IncreaseIndexAndReward()
        {
            var store = new InMemorySaveStorage();
            var save = LoadNew(store);
            DateTime day = new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);
            var service = new DailyRewardService(save, MakeConfig(), () => day);

            Assert.IsTrue(service.TryClaim(out int d1));
            day = day.AddDays(1);
            Assert.IsTrue(service.TryClaim(out int d2));
            day = day.AddDays(1);
            Assert.IsTrue(service.TryClaim(out int d3));

            Assert.AreEqual(10, d1);
            Assert.AreEqual(20, d2);
            Assert.AreEqual(30, d3);
            Assert.AreEqual(60, save.Profile.coins);
            Assert.AreEqual(3, save.Profile.dailyRewardStreak);
        }

        [Test]
        public void DailyReward_MissedDay_ResetsToFirstDay()
        {
            var store = new InMemorySaveStorage();
            var save = LoadNew(store);
            DateTime day = new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);
            var service = new DailyRewardService(save, MakeConfig(), () => day);
            service.TryClaim(out _);
            day = day.AddDays(1);
            service.TryClaim(out _);

            // 断签 3 天后再领，应回到第 1 天
            day = day.AddDays(4);
            Assert.IsTrue(service.TryClaim(out int reward));
            Assert.AreEqual(10, reward);
            Assert.AreEqual(1, save.Profile.dailyRewardStreak);
        }

        [Test]
        public void DailyReward_SevenDayCycle_Wraps()
        {
            var store = new InMemorySaveStorage();
            var save = LoadNew(store);
            DateTime day = new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);
            var service = new DailyRewardService(save, MakeConfig(), () => day);

            int last = 0;
            for (int i = 0; i < 8; i++)
            {
                service.TryClaim(out last);
                day = day.AddDays(1);
            }
            Assert.AreEqual(10, last, "第 8 次应回到第 1 天奖励");
        }

        [Test]
        public void Leaderboard_SortsDescending_KeepsTop10_AndReportsRank()
        {
            var store = new InMemorySaveStorage();
            var save = LoadNew(store);
            DateTime utc = new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);

            Assert.AreEqual(1, save.AddLeaderboardEntry("玩家", 100, utc));
            save.AddLeaderboardEntry("玩家", 300, utc);
            Assert.AreEqual(1, save.AddLeaderboardEntry("玩家", 500, utc));
            for (int i = 0; i < 10; i++) save.AddLeaderboardEntry("玩家", i + 1, utc);

            Assert.AreEqual(10, save.Profile.leaderboard.Length);
            Assert.AreEqual(500, save.Profile.leaderboard[0].score);
            Assert.AreEqual(-1, save.AddLeaderboardEntry("玩家", 0, utc));

            var reloaded = LoadNew(store);
            Assert.AreEqual(500, reloaded.Profile.leaderboard[0].score);
        }

        [Test]
        public void RemoveAds_PersistsAcrossReload()
        {
            var store = new InMemorySaveStorage();
            var save = LoadNew(store);
            save.SetRemoveAds(true);

            var reloaded = LoadNew(store);
            Assert.IsTrue(reloaded.Profile.removeAds);
        }
    }
}
