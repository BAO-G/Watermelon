using NUnit.Framework;
using UnityEngine;
using Watermelon.Data;

namespace Watermelon.Tests
{
    /// <summary>金币经济的 EditMode 测试（内存存档，不读写真实 PlayerPrefs）。</summary>
    public class CoinEconomyTests
    {
        private sealed class InMemorySaveStorage : ISaveStorage
        {
            public string ProfileJson;
            public string Backup;
            public bool HasLegacy;
            public int LegacyHighScore;

            public string ReadProfile() => ProfileJson;

            public void WriteProfile(string json)
            {
                ProfileJson = json;
            }

            public string ReadCorruptBackup() => Backup;

            public void WriteCorruptBackup(string raw)
            {
                Backup = raw;
            }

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

        [Test]
        public void AddCoins_PersistsAcrossReload_AndTracksLifetimeTotal()
        {
            var store = new InMemorySaveStorage();
            var service = LoadNew(store);

            Assert.AreEqual(7, service.AddCoins(7));
            Assert.AreEqual(3, service.AddCoins(3));
            Assert.AreEqual(10, service.Profile.coins);
            Assert.AreEqual(10, service.Profile.totalCoinsEarned);

            var reloaded = LoadNew(store);
            Assert.AreEqual(10, reloaded.Profile.coins);
            Assert.AreEqual(10, reloaded.Profile.totalCoinsEarned);
        }

        [Test]
        public void AddCoins_ZeroAndNegative_DoNothing()
        {
            var store = new InMemorySaveStorage();
            var service = LoadNew(store);

            Assert.AreEqual(0, service.AddCoins(0));
            Assert.AreEqual(0, service.AddCoins(-5));
            Assert.AreEqual(0, service.Profile.coins);
            Assert.AreEqual(0, service.Profile.totalCoinsEarned);
        }

        [Test]
        public void TrySpendCoins_OnlySucceedsWithEnoughBalance()
        {
            var store = new InMemorySaveStorage();
            var service = LoadNew(store);
            service.AddCoins(10);

            Assert.IsFalse(service.TrySpendCoins(11));
            Assert.IsFalse(service.TrySpendCoins(0));
            Assert.AreEqual(10, service.Profile.coins);

            Assert.IsTrue(service.TrySpendCoins(4));
            Assert.AreEqual(6, service.Profile.coins);
            Assert.AreEqual(10, service.Profile.totalCoinsEarned, "花费不应减少历史累计获得");

            var reloaded = LoadNew(store);
            Assert.AreEqual(6, reloaded.Profile.coins);
            Assert.AreEqual(10, reloaded.Profile.totalCoinsEarned);
        }

        [Test]
        public void ResetAll_ClearsCoinsAndLifetimeTotal()
        {
            var store = new InMemorySaveStorage();
            var service = LoadNew(store);
            service.AddCoins(20);

            service.ResetAll();

            Assert.AreEqual(0, service.Profile.coins);
            Assert.AreEqual(0, service.Profile.totalCoinsEarned);

            var reloaded = LoadNew(store);
            Assert.AreEqual(0, reloaded.Profile.coins);
            Assert.AreEqual(0, reloaded.Profile.totalCoinsEarned);
        }

        [Test]
        public void Load_V1Profile_MigratesCoinsToZero_AndPersistsV2()
        {
            var store = new InMemorySaveStorage
            {
                ProfileJson = "{\"version\":1,\"highScore\":50,\"soundOn\":false}",
            };

            var service = LoadNew(store);

            Assert.AreEqual(50, service.Profile.highScore);
            Assert.AreEqual(0, service.Profile.coins);
            Assert.AreEqual(0, service.Profile.totalCoinsEarned);
            Assert.AreEqual(PlayerProfile.CurrentVersion, service.Profile.version);
            StringAssert.Contains("\"version\":3", store.ProfileJson);
        }

        [Test]
        public void Load_NegativeCoins_ClampedAndLifetimeFloorApplied()
        {
            var store = new InMemorySaveStorage
            {
                ProfileJson = "{\"version\":3,\"highScore\":0,\"coins\":-5,\"totalCoinsEarned\":-9}",
            };

            var service = LoadNew(store);

            Assert.AreEqual(0, service.Profile.coins);
            Assert.AreEqual(0, service.Profile.totalCoinsEarned);

            service.SetCoins(12);
            Assert.AreEqual(12, service.Profile.coins);
            Assert.AreEqual(12, service.Profile.totalCoinsEarned);
        }

        [Test]
        public void OnProfileChanged_FiresOnlyForActualCoinChanges()
        {
            var store = new InMemorySaveStorage();
            var service = LoadNew(store);
            int events = 0;
            service.OnProfileChanged += _ => events++;

            service.AddCoins(5);
            Assert.AreEqual(1, events);

            service.AddCoins(0);
            Assert.AreEqual(1, events, "零入账不应触发事件");

            Assert.IsFalse(service.TrySpendCoins(99));
            Assert.AreEqual(1, events, "余额不足不应触发事件");

            Assert.IsTrue(service.TrySpendCoins(2));
            Assert.AreEqual(2, events);

            service.SetCoins(4);
            Assert.AreEqual(3, events);

            service.SetCoins(4);
            Assert.AreEqual(3, events, "值未变化不应触发事件");
        }
    }
}
