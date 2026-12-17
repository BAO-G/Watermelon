using System;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon.Data
{
    /// <summary>
    /// 存档服务（纯 C#，不依赖场景，可单元测试）：
    ///   - Load() 启动时加载一次：空档给默认值、坏档备份并回退默认、高版本拒绝并备份；
    ///   - 首次使用新存档键且旧键 WatermelonHighScore 有值时，把旧最高分迁入；
    ///   - v1 → v2 迁移时补上金币字段（键名不变，只提升 JSON 内 version）；
    ///   - 所有修改通过 setter 立即写盘，并触发 OnProfileChanged；
    ///   - 旧键只读不删，避免迁移过程不可逆。
    /// </summary>
    public class SaveService
    {
        private const string LogTag = "[SaveService]";

        private readonly ISaveStorage storage;
        private readonly Action<string> logInfo;
        private readonly Action<string> logWarning;
        private readonly Action<string> logError;

        /// <summary>当前生效的存档数据（只读访问；修改请走本类方法）。</summary>
        public PlayerProfile Profile { get; private set; }

        /// <summary>存档内容变化（Load/Reset 不触发，仅 setter 成功修改后触发）。</summary>
        public event Action<PlayerProfile> OnProfileChanged;

        /// <summary>
        /// 创建存档服务。日志默认输出到 Unity Console；测试可传入空实现以保持 Console 干净。
        /// </summary>
        public SaveService(ISaveStorage storage, Action<string> logInfo = null, Action<string> logWarning = null, Action<string> logError = null)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            this.logInfo = logInfo ?? Debug.Log;
            this.logWarning = logWarning ?? Debug.LogWarning;
            this.logError = logError ?? Debug.LogError;
            Profile = PlayerProfile.CreateDefault();
        }

        /// <summary>加载存档；应在游戏启动时调用一次。可重复调用（会重新以存储内容为准）。</summary>
        public void Load()
        {
            string raw = storage.ReadProfile();

            // 1) 新存档键不存在或为空：视为首次运行，尝试迁移旧最高分后写入默认档
            if (string.IsNullOrEmpty(raw))
            {
                Profile = PlayerProfile.CreateDefault();
                MigrateLegacyHighScore();
                Persist();
                return;
            }

            // 2) 解析并校验
            PlayerProfile parsed = null;
            string error = null;
            try
            {
                parsed = JsonUtility.FromJson<PlayerProfile>(raw);
                if (parsed == null)
                {
                    error = "反序列化结果为 null";
                }
            }
            catch (Exception ex)
            {
                error = "JSON 解析失败：" + ex.Message;
            }

            if (error == null && parsed.version > PlayerProfile.CurrentVersion)
            {
                error = $"存档版本 {parsed.version} 高于当前支持版本 {PlayerProfile.CurrentVersion}";
            }

            if (error != null)
            {
                BackupCorrupt(raw, error);
                Profile = PlayerProfile.CreateDefault();
                Persist();
                return;
            }

            // 3) 兼容早期/无版本字段数据：版本缺省按 v1 处理；数值字段不允许为负
            if (parsed.version < 1)
            {
                parsed.version = 1;
            }
            if (parsed.highScore < 0)
            {
                parsed.highScore = 0;
            }
            if (parsed.coins < 0)
            {
                parsed.coins = 0;
            }
            if (parsed.totalCoinsEarned < 0)
            {
                parsed.totalCoinsEarned = 0;
            }
            // 累计获得不应少于当前余额（坏档/手改存档的兜底）
            if (parsed.totalCoinsEarned < parsed.coins)
            {
                parsed.totalCoinsEarned = parsed.coins;
            }
            if (parsed.leaderboard == null)
            {
                parsed.leaderboard = new LeaderboardEntry[0];
            }
            if (parsed.lastClaimUtcDay < -1)
            {
                parsed.lastClaimUtcDay = -1;
            }
            if (parsed.lastClaimUtcDay == -1)
            {
                parsed.dailyRewardStreak = 0;
            }

            Profile = parsed;

            // 4) 规范化回写：旧版本升级、无 version 字段的早期 JSON、被修正的负数等，统一写回当前版本格式
            Profile.version = PlayerProfile.CurrentVersion;
            if (!string.Equals(raw, JsonUtility.ToJson(Profile), StringComparison.Ordinal))
            {
                Persist();
            }
        }

        /// <summary>仅当分数高于历史最高分时更新并保存；返回是否打破纪录。</summary>
        public bool SetHighScoreIfGreater(int score)
        {
            if (score <= Profile.highScore)
            {
                return false;
            }

            Profile.highScore = score;
            PersistAndNotify();
            return true;
        }

        /// <summary>增加金币并立即保存；返回实际入账数量（余额溢出时会被截断）。</summary>
        public int AddCoins(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int room = int.MaxValue - Profile.coins;
            int added = Math.Min(amount, room);
            if (added <= 0)
            {
                return 0;
            }

            Profile.coins += added;
            int earnedRoom = int.MaxValue - Profile.totalCoinsEarned;
            Profile.totalCoinsEarned += Math.Min(added, earnedRoom);
            PersistAndNotify();
            return added;
        }

        /// <summary>尝试花费金币；余额不足或金额非法时返回 false 且不写盘。</summary>
        public bool TrySpendCoins(int cost)
        {
            if (cost <= 0 || Profile.coins < cost)
            {
                return false;
            }

            Profile.coins -= cost;
            PersistAndNotify();
            return true;
        }

        /// <summary>直接设置余额（用于迁移/测试）；会保证累计获得不少于余额。</summary>
        public void SetCoins(int coins)
        {
            int value = Math.Max(0, coins);
            if (Profile.coins == value)
            {
                return;
            }

            Profile.coins = value;
            if (Profile.totalCoinsEarned < value)
            {
                Profile.totalCoinsEarned = value;
            }
            PersistAndNotify();
        }

        /// <summary>获取当前金币余额的只读快照访问（修改请走 AddCoins/TrySpendCoins/SetCoins）。</summary>
        public int Coins => Profile.coins;

        /// <summary>设置去广告开关（预留：影响插屏/Banner，不影响玩家主动看的激励广告）。</summary>
        public void SetRemoveAds(bool enabled)
        {
            if (Profile.removeAds == enabled) return;
            Profile.removeAds = enabled;
            PersistAndNotify();
        }

        /// <summary>保存每日奖励领取结果：下一次索引、连续天数、最近领取的 UTC 日序号。</summary>
        public void SetDailyRewardState(int nextDayIndex, int streak, int lastClaimUtcDay)
        {
            Profile.dailyRewardDayIndex = Mathf.Clamp(nextDayIndex, 0, 6);
            Profile.dailyRewardStreak = Mathf.Max(0, streak);
            Profile.lastClaimUtcDay = Mathf.Max(-1, lastClaimUtcDay);
            PersistAndNotify();
        }

        /// <summary>累计游戏局数（插屏频控）。</summary>
        public void IncrementGamesPlayed()
        {
            Profile.gamesPlayed++;
            PersistAndNotify();
        }

        /// <summary>写入本地排行榜（分数降序、同分按时间升序），返回 1 基名次；未进 Top 10 返回 -1。</summary>
        public int AddLeaderboardEntry(string playerName, int score, DateTime utcTime)
        {
            if (score <= 0) return -1;

            var entries = new List<LeaderboardEntry>(Profile.leaderboard ?? new LeaderboardEntry[0]);
            var entry = new LeaderboardEntry(playerName ?? "玩家", score, utcTime.ToUniversalTime().Ticks);
            entries.Add(entry);
            entries.Sort((a, b) =>
            {
                int byScore = b.score.CompareTo(a.score);
                return byScore != 0 ? byScore : a.claimedUtcTicks.CompareTo(b.claimedUtcTicks);
            });
            if (entries.Count > 10)
            {
                entries.RemoveRange(10, entries.Count - 10);
            }
            Profile.leaderboard = entries.ToArray();
            PersistAndNotify();
            return entries.IndexOf(entry) + 1;
        }

        public void SetSoundEnabled(bool enabled)
        {
            if (Profile.soundOn == enabled) return;
            Profile.soundOn = enabled;
            PersistAndNotify();
        }

        public void SetMusicEnabled(bool enabled)
        {
            if (Profile.musicOn == enabled) return;
            Profile.musicOn = enabled;
            PersistAndNotify();
        }

        public void SetHapticsEnabled(bool enabled)
        {
            if (Profile.hapticsOn == enabled) return;
            Profile.hapticsOn = enabled;
            PersistAndNotify();
        }

        public void SetTutorialSeen(bool seen)
        {
            if (Profile.tutorialSeen == seen) return;
            Profile.tutorialSeen = seen;
            PersistAndNotify();
        }

        /// <summary>快捷方法：标记首局教程已看过。</summary>
        public void MarkTutorialSeen()
        {
            SetTutorialSeen(true);
        }

        /// <summary>重置存档为默认值（最高分 0、三个开关全开、教程未看过）并立即写盘。</summary>
        public void ResetAll()
        {
            Profile = PlayerProfile.CreateDefault();
            PersistAndNotify();
        }

        private void MigrateLegacyHighScore()
        {
            int legacyHighScore;
            if (!storage.TryReadLegacyHighScore(out legacyHighScore) || legacyHighScore <= 0)
            {
                return;
            }

            Profile.highScore = legacyHighScore;
            logInfo($"{LogTag} 已从旧键迁移最高分：{legacyHighScore}");
        }

        private void Persist()
        {
            Profile.version = PlayerProfile.CurrentVersion;
            storage.WriteProfile(JsonUtility.ToJson(Profile));
        }

        private void PersistAndNotify()
        {
            Persist();
            OnProfileChanged?.Invoke(Profile);
        }

        private void BackupCorrupt(string raw, string reason)
        {
            try
            {
                storage.WriteCorruptBackup(raw ?? string.Empty);
            }
            catch (Exception ex)
            {
                logError($"{LogTag} 写入坏档备份失败：{ex.Message}");
            }

            logWarning($"{LogTag} 存档不可用（{reason}），已备份原始内容并回退为默认存档。");
        }
    }
}
