using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Watermelon.Data;

/// <summary>
/// 设置面板：音效 / 音乐 / 震动三个开关 + 重置存档（二次确认）。
/// 所有修改写入 SaveService（Profile 持久化并触发 OnProfileChanged，由 GameManager 应用到音频/震动并同步最高分）；
/// 按钮引用全部在 SettingsPanel.prefab 内部序列化，由 WatermelonPrefabSetup 生成时绑定。
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    private const string ResetIdleText = "重置存档";
    private const string ResetConfirmText = "确认重置？再点一次";

    [Header("引用（SettingsPanel.prefab 内部赋值）")]
    [SerializeField] private Button soundButton;
    [SerializeField] private Text soundLabel;
    [SerializeField] private Button musicButton;
    [SerializeField] private Text musicLabel;
    [SerializeField] private Button hapticsButton;
    [SerializeField] private Text hapticsLabel;
    [SerializeField] private Button removeAdsButton;
    [SerializeField] private Text removeAdsLabel;
    [SerializeField] private Button resetButton;
    [SerializeField] private Text resetLabel;
    [SerializeField] private Button closeButton;
    [Header("广告测试（开发/学习用，Setup Scene 接线场景里的 AdTestPanel 实例）")]
    [SerializeField] private Button adTestButton;
    [SerializeField] private AdTestPanel adTestPanel;

    [Header("动画")]
    [SerializeField] private float openDuration = 0.2f;

    /// <summary>面板关闭时触发（UIManager 用于在局内暂停后恢复 Time.timeScale）。</summary>
    public event Action OnClosed;

    private SaveService saveService;
    private CanvasGroup canvasGroup;
    private bool initialized;
    private bool confirmReset;

    private void Awake()
    {
        Initialize();
    }

    // 绑定按钮监听并初始化 CanvasGroup（可重复调用，只生效一次）
    private void Initialize()
    {
        if (initialized)
        {
            return;
        }
        initialized = true;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        if (soundButton != null) soundButton.onClick.AddListener(ToggleSound);
        if (musicButton != null) musicButton.onClick.AddListener(ToggleMusic);
        if (hapticsButton != null) hapticsButton.onClick.AddListener(ToggleHaptics);
        if (removeAdsButton != null) removeAdsButton.onClick.AddListener(ToggleRemoveAds);
        if (resetButton != null) resetButton.onClick.AddListener(OnResetClicked);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (adTestButton != null) adTestButton.onClick.AddListener(OpenAdTestPanel);

        RefreshLabels();
    }

    /// <summary>打开设置面板并注入存档服务；每次打开重置“确认重置”二次确认状态。</summary>
    public void Open(SaveService save)
    {
        Initialize();
        saveService = save;
        confirmReset = false;
        RefreshLabels();

        gameObject.SetActive(true);
        transform.DOKill();
        transform.localScale = Vector3.one * 0.92f;
        transform.DOScale(Vector3.one, openDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.DOFade(1f, openDuration).SetUpdate(true);
        }
    }

    /// <summary>关闭设置面板并取消未完成的“确认重置”；若原本处于打开状态则通知 OnClosed。</summary>
    public void Close()
    {
        bool wasActive = gameObject.activeSelf;
        confirmReset = false;
        RefreshLabels();

        transform.DOKill();
        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
        }
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }

        if (wasActive)
        {
            OnClosed?.Invoke();
        }
    }

    // 打开广告测试面板（叠加在设置面板之上；关闭后回到设置）
    private void OpenAdTestPanel()
    {
        if (adTestPanel != null)
        {
            adTestPanel.Open();
        }
    }

    private void ToggleSound()
    {
        if (saveService == null) return;
        saveService.SetSoundEnabled(!saveService.Profile.soundOn);
        RefreshLabels();
    }

    private void ToggleMusic()
    {
        if (saveService == null) return;
        saveService.SetMusicEnabled(!saveService.Profile.musicOn);
        RefreshLabels();
    }

    private void ToggleHaptics()
    {
        if (saveService == null) return;
        saveService.SetHapticsEnabled(!saveService.Profile.hapticsOn);
        RefreshLabels();
    }

    private void ToggleRemoveAds()
    {
        if (saveService == null) return;
        saveService.SetRemoveAds(!saveService.Profile.removeAds);
        RefreshLabels();
    }

    // 第一次点只切换成“确认重置”，再次点击才真正重置（关闭面板/其它操作会取消确认态）
    private void OnResetClicked()
    {
        if (saveService == null) return;

        if (!confirmReset)
        {
            confirmReset = true;
            if (resetLabel != null)
            {
                resetLabel.text = ResetConfirmText;
            }
            return;
        }

        confirmReset = false;
        saveService.ResetAll();
        RefreshLabels();
    }

    // 按存档刷新所有开关/重置按钮文案
    private void RefreshLabels()
    {
        if (saveService == null)
        {
            if (resetLabel != null) resetLabel.text = ResetIdleText;
            return;
        }

        PlayerProfile profile = saveService.Profile;
        SetToggleLabel(soundLabel, "音效：", profile.soundOn);
        SetToggleLabel(musicLabel, "音乐：", profile.musicOn);
        SetToggleLabel(hapticsLabel, "震动：", profile.hapticsOn);
        SetToggleLabel(removeAdsLabel, "去广告：", profile.removeAds);

        if (resetLabel != null)
        {
            resetLabel.text = confirmReset ? ResetConfirmText : ResetIdleText;
        }
    }

    private static void SetToggleLabel(Text label, string prefix, bool on)
    {
        if (label != null)
        {
            label.text = prefix + (on ? "开" : "关");
        }
    }
}
