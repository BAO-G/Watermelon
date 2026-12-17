using UnityEngine;

namespace Watermelon.Data
{
    /// <summary>
    /// 基于 PlayerPrefs 的存档存储实现。
    /// 键位约定：
    ///   Watermelon.Profile.v1          —— 新存档（JSON 字符串；键名是历史遗留，JSON 内 version 当前为 2）
    ///   Watermelon.Profile.CorruptBackup —— 坏档备份（原始字符串，仅容错时写入）
    ///   WatermelonHighScore            —— 旧版最高分键（只读迁移来源，不删除、不修改）
    /// </summary>
    public class PlayerPrefsSaveStorage : ISaveStorage
    {
        public const string ProfileKey = "Watermelon.Profile.v1";
        public const string CorruptBackupKey = "Watermelon.Profile.CorruptBackup";
        public const string LegacyHighScoreKey = "WatermelonHighScore";

        public string ReadProfile()
        {
            return PlayerPrefs.HasKey(ProfileKey) ? PlayerPrefs.GetString(ProfileKey, string.Empty) : null;
        }

        public void WriteProfile(string json)
        {
            PlayerPrefs.SetString(ProfileKey, json ?? string.Empty);
            PlayerPrefs.Save();
        }

        public string ReadCorruptBackup()
        {
            return PlayerPrefs.GetString(CorruptBackupKey, string.Empty);
        }

        public void WriteCorruptBackup(string raw)
        {
            PlayerPrefs.SetString(CorruptBackupKey, raw ?? string.Empty);
            PlayerPrefs.Save();
        }

        public bool TryReadLegacyHighScore(out int highScore)
        {
            if (!PlayerPrefs.HasKey(LegacyHighScoreKey))
            {
                highScore = 0;
                return false;
            }

            highScore = PlayerPrefs.GetInt(LegacyHighScoreKey, 0);
            return true;
        }
    }
}
