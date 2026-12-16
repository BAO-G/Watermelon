namespace Watermelon.Data
{
    /// <summary>
    /// 存档存储抽象：正式环境用 PlayerPrefsSaveStorage，EditMode 测试用内存实现，
    /// 从而让 SaveService 不直接依赖 PlayerPrefs 静态类、可脱离场景与磁盘测试。
    /// </summary>
    public interface ISaveStorage
    {
        /// <summary>读取存档 JSON；不存在时返回 null 或空串。</summary>
        string ReadProfile();

        /// <summary>写入存档 JSON（覆盖旧值）。</summary>
        void WriteProfile(string json);

        /// <summary>读取最近一次坏档备份的原始文本；没有则返回空串/null。</summary>
        string ReadCorruptBackup();

        /// <summary>保存坏档的原始文本，供排查或人工恢复。</summary>
        void WriteCorruptBackup(string raw);

        /// <summary>尝试读取旧版本的“仅最高分”键（WatermelonHighScore）；返回是否存在该键。</summary>
        bool TryReadLegacyHighScore(out int highScore);
    }
}
