using NUnit.Framework;
using UnityEngine;
using Watermelon.Data;

namespace Watermelon.Tests
{
    /// <summary>SaveService 的 EditMode 单元测试（使用内存存储，不读写真实 PlayerPrefs）。</summary>
    public class SaveServiceTests
    {
        private sealed class InMemorySaveStorage : ISaveStorage
        {
            public string ProfileJson;
            public string Backup;
            public bool HasLegacy;
            public int LegacyHighScore;
            public int WriteCount;
            public int BackupWriteCount;

            public string ReadProfile() => ProfileJson;

            public void WriteProfile(string json)
            {
                ProfileJson = json;
                WriteCount++;
            }

            public string ReadCorruptBackup() => Backup;

            public void WriteCorruptBackup(string raw)
            {
                Backup = raw;
                BackupWriteCount++;
            }

            public bool TryReadLegacyHighScore(out int highScore)
            {
                highScore = LegacyHighScore;
                return HasLegacy;
            }
        }

        private static SaveService LoadNew(InMemorySaveStorage store)
        {
            // 测试中传入空日志，避免坏档/高版本用例把预期的告警刷到 Unity Console
            var service = new SaveService(store, _ => { }, _ => { }, _ => { });
            service.Load();
            return service;
        }

        [Test]
        public void Load_EmptyStorage_ReturnsDefaults_AndPersistsProfile()
        {
            var store = new InMemorySaveStorage();

            var service = LoadNew(store);

            Assert.AreEqual(PlayerProfile.CurrentVersion, service.Profile.version);
            Assert.AreEqual(0, service.Profile.highScore);
            Assert.AreEqual(0, service.Profile.coins);
            Assert.AreEqual(0, service.Profile.totalCoinsEarned);
            Assert.IsTrue(service.Profile.soundOn);
            Assert.IsTrue(service.Profile.musicOn);
            Assert.IsTrue(service.Profile.hapticsOn);
            Assert.IsFalse(service.Profile.tutorialSeen);
            Assert.IsNotNull(store.ProfileJson);
            Assert.AreEqual(1, store.WriteCount);
        }

        [Test]
        public void Load_LegacyHighScore_MigratedIntoNewProfile_AndPersisted()
        {
            var store = new InMemorySaveStorage { HasLegacy = true, LegacyHighScore = 120 };

            var service = LoadNew(store);

            Assert.AreEqual(120, service.Profile.highScore);

            // 重新加载仍为 120，说明已写入新存档键
            var reloaded = LoadNew(store);
            Assert.AreEqual(120, reloaded.Profile.highScore);

            // 旧键只读迁移，不应被清除
            Assert.IsTrue(store.HasLegacy);
            Assert.AreEqual(120, store.LegacyHighScore);
        }

        [Test]
        public void Load_ExistingProfile_DoesNotOverwriteWithLegacyHighScore()
        {
            var store = new InMemorySaveStorage
            {
                ProfileJson = JsonUtility.ToJson(new PlayerProfile { highScore = 50 }),
                HasLegacy = true,
                LegacyHighScore = 999,
            };

            var service = LoadNew(store);

            Assert.AreEqual(50, service.Profile.highScore);
        }

        [Test]
        public void Sets_PersistAcrossReload()
        {
            var store = new InMemorySaveStorage();
            var service = LoadNew(store);

            service.SetSoundEnabled(false);
            service.SetMusicEnabled(false);
            service.SetHapticsEnabled(false);
            service.SetTutorialSeen(true);
            service.SetHighScoreIfGreater(250);
            service.AddCoins(30);

            var reloaded = LoadNew(store);

            Assert.IsFalse(reloaded.Profile.soundOn);
            Assert.IsFalse(reloaded.Profile.musicOn);
            Assert.IsFalse(reloaded.Profile.hapticsOn);
            Assert.IsTrue(reloaded.Profile.tutorialSeen);
            Assert.AreEqual(250, reloaded.Profile.highScore);
            Assert.AreEqual(30, reloaded.Profile.coins);
            Assert.AreEqual(30, reloaded.Profile.totalCoinsEarned);
        }

        [Test]
        public void SetHighScoreIfGreater_OnlyAcceptsStrictlyHigherScore()
        {
            var store = new InMemorySaveStorage();
            var service = LoadNew(store);

            Assert.IsTrue(service.SetHighScoreIfGreater(100));
            Assert.IsFalse(service.SetHighScoreIfGreater(100));
            Assert.IsFalse(service.SetHighScoreIfGreater(50));
            Assert.AreEqual(100, service.Profile.highScore);

            Assert.IsTrue(service.SetHighScoreIfGreater(180));
            Assert.AreEqual(180, service.Profile.highScore);
        }

        [Test]
        public void Load_CorruptJson_BacksUpRaw_FallsBackToDefaults_AndRewritesValidProfile()
        {
            var store = new InMemorySaveStorage { ProfileJson = "{broken json" };

            var service = LoadNew(store);

            Assert.AreEqual(0, service.Profile.highScore);
            Assert.IsTrue(service.Profile.soundOn);
            Assert.AreEqual("{broken json", store.Backup);
            Assert.AreEqual(1, store.BackupWriteCount);
            StringAssert.Contains("\"version\":2", store.ProfileJson);

            // 修正后再次加载应正常读出默认档，不再产生新的坏档备份
            var reloaded = LoadNew(store);
            Assert.AreEqual(0, reloaded.Profile.highScore);
            Assert.AreEqual(1, store.BackupWriteCount);
        }

        [Test]
        public void Load_NewerUnsupportedVersion_BacksUpAndFallsBackToDefaults()
        {
            var store = new InMemorySaveStorage { ProfileJson = "{\"version\":99,\"highScore\":888}" };

            var service = LoadNew(store);

            Assert.AreEqual(0, service.Profile.highScore);
            Assert.AreEqual(PlayerProfile.CurrentVersion, service.Profile.version);
            Assert.AreEqual("{\"version\":99,\"highScore\":888}", store.Backup);
            StringAssert.Contains("\"version\":2", store.ProfileJson);
        }

        [Test]
        public void Load_NegativeHighScore_IsClampedToZero_OtherFieldsPreserved()
        {
            var store = new InMemorySaveStorage
            {
                ProfileJson = "{\"version\":1,\"highScore\":-5,\"soundOn\":false,\"musicOn\":false,\"hapticsOn\":false,\"tutorialSeen\":true}",
            };

            var service = LoadNew(store);

            Assert.AreEqual(0, service.Profile.highScore);
            Assert.IsFalse(service.Profile.soundOn);
            Assert.IsFalse(service.Profile.musicOn);
            Assert.IsFalse(service.Profile.hapticsOn);
            Assert.IsTrue(service.Profile.tutorialSeen);
        }

        [Test]
        public void Load_UnversionedJson_TreatedAsV1_ThenUpgradedToCurrentVersion()
        {
            var store = new InMemorySaveStorage { ProfileJson = "{\"highScore\":42}" };

            var service = LoadNew(store);

            Assert.AreEqual(42, service.Profile.highScore);
            Assert.AreEqual(PlayerProfile.CurrentVersion, service.Profile.version);
            StringAssert.Contains("\"version\":2", store.ProfileJson);
        }

        [Test]
        public void ResetAll_RestoresDefaults_AndPersists()
        {
            var store = new InMemorySaveStorage();
            var service = LoadNew(store);
            service.SetSoundEnabled(false);
            service.SetMusicEnabled(false);
            service.SetHapticsEnabled(false);
            service.SetTutorialSeen(true);
            service.SetHighScoreIfGreater(300);
            service.AddCoins(50);

            service.ResetAll();

            Assert.AreEqual(0, service.Profile.highScore);
            Assert.AreEqual(0, service.Profile.coins);
            Assert.AreEqual(0, service.Profile.totalCoinsEarned);
            Assert.IsTrue(service.Profile.soundOn);
            Assert.IsTrue(service.Profile.musicOn);
            Assert.IsTrue(service.Profile.hapticsOn);
            Assert.IsFalse(service.Profile.tutorialSeen);

            var reloaded = LoadNew(store);
            Assert.AreEqual(0, reloaded.Profile.highScore);
            Assert.AreEqual(0, reloaded.Profile.coins);
            Assert.IsFalse(reloaded.Profile.tutorialSeen);
        }

        [Test]
        public void OnProfileChanged_FiresOnlyOnActualChanges()
        {
            var store = new InMemorySaveStorage();
            var service = new SaveService(store, _ => { }, _ => { }, _ => { });
            int events = 0;
            service.OnProfileChanged += _ => events++;

            service.Load();
            Assert.AreEqual(0, events, "Load 不应触发 OnProfileChanged");

            service.SetSoundEnabled(false);
            Assert.AreEqual(1, events);

            service.SetSoundEnabled(false);
            Assert.AreEqual(1, events, "值未变化不应触发事件");

            service.SetHighScoreIfGreater(10);
            Assert.AreEqual(2, events);

            service.SetHighScoreIfGreater(5);
            Assert.AreEqual(2, events, "未打破最高分不应触发事件");

            service.ResetAll();
            Assert.AreEqual(3, events);
        }
    }
}
