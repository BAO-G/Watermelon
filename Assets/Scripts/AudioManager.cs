// ============================================================
// AudioManager.cs —— 音效播放服务（单例）
// 职责：统一播放「下落 / 合并 / 游戏结束」三类一次性音效。
// 接线：挂在场景 Managers 对象上，缺失时由 GameManager.EnsureManagers() 兜底补建。
// 现状：dropClip / mergeClip / gameOverClip 在场景中均为空（{fileID: 0}），
//       Play() 遇到空 clip 直接 return，因此目前所有音效静默、不会报错。
// 开关：soundEnabled / musicEnabled 由 GameManager 按 SaveService.Profile 调用
//       SetSoundEnabled()/SetMusicEnabled() 应用；当前无 BGM 音源，musicEnabled 仅保存状态。
// 注意：SoundType 枚举当前未被引用。
// ============================================================
using UnityEngine;

/// <summary>音效类型枚举（预留，当前代码未使用）。</summary>
public enum SoundType
{
    Drop,
    Merge,
    GameOver,
}

/// <summary>音效管理器：单例，通过 AudioSource.PlayOneShot 播放一次性音效。</summary>
public class AudioManager : MonoBehaviour
{
    // 全局单例，供 GameManager / Fruit 等直接调用
    public static AudioManager Instance { get; private set; }

    // 三个音效剪辑：在 Inspector 中赋值；未赋值时对应播放调用静默跳过
    [Header("音效剪辑（可选，未赋值则静默）")]
    [SerializeField] private AudioClip dropClip;
    [SerializeField] private AudioClip mergeClip;
    [SerializeField] private AudioClip gameOverClip;

    // 统一音量（0~1），作为 PlayOneShot 的 volumeScale
    [Header("音量")]
    [SerializeField] [Range(0f, 1f)] private float masterVolume = 0.8f;

    private AudioSource audioSource;

    // 音效/音乐开关（来自存档设置；关闭时 Play 直接返回）
    private bool soundEnabled = true;
    private bool musicEnabled = true;

    public bool SoundEnabled => soundEnabled;
    public bool MusicEnabled => musicEnabled;

    // Awake：建立单例，缓存 AudioSource；没有则动态补一个（不自动播放）
    private void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
    }

    /// <summary>设置音效开关（由 GameManager 按存档设置调用）；关闭时停止正在播放的音效并让后续播放静默。</summary>
    public void SetSoundEnabled(bool enabled)
    {
        soundEnabled = enabled;
        if (!soundEnabled && audioSource != null)
        {
            audioSource.Stop();
        }
    }

    /// <summary>设置音乐开关（当前无 BGM 播放源，仅保存状态，待后续接入音乐资源时生效）。</summary>
    public void SetMusicEnabled(bool enabled)
    {
        musicEnabled = enabled;
    }

    /// <summary>播放水果释放音效（dropClip 为空时静默）。</summary>
    public void PlayDropSound()
    {
        Play(dropClip);
    }

    /// <summary>播放水果合并音效（mergeClip 为空时静默）。</summary>
    public void PlayMergeSound()
    {
        Play(mergeClip);
    }

    /// <summary>播放游戏结束音效（gameOverClip 为空时静默）。</summary>
    public void PlayGameOverSound()
    {
        Play(gameOverClip);
    }

    // 统一播放入口：音效被关闭、clip 或 AudioSource 为空时直接返回，保证无音频资源也不报错
    private void Play(AudioClip clip)
    {
        if (!soundEnabled || clip == null || audioSource == null)
        {
            return;
        }

        audioSource.PlayOneShot(clip, masterVolume);
    }
}
