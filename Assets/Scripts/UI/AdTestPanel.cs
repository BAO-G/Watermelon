using UnityEngine;
using UnityEngine.UI;
using Watermelon.Services;

/// <summary>
/// 广告测试面板（开发/学习用）：从设置面板进入，一个入口测完三种 Mock 广告。
/// - 激励：走 MockAdService 的完整流程（3 秒倒计时 + 立即看完/失败/跳过调试分支），状态文本实时显示回调结果；
/// - 插屏：弹出可见的模拟插屏覆盖层（关闭按钮结束），与正常游玩时每 3 局的频控插屏同一实现；
/// - Banner：底部模拟横幅的显示/隐藏开关。
/// 面板引用由 WatermelonPrefabSetup 生成时绑定；mockAdService 由 Watermelon/Setup Scene 在场景层接线。
/// </summary>
public class AdTestPanel : MonoBehaviour
{
    [Header("服务（Setup Scene 接线 Managers 上的 MockAdService）")]
    [SerializeField] private MockAdService mockAdService;

    [Header("按钮与文本（AdTestPanel.prefab 内部赋值）")]
    [SerializeField] private Text statusText;
    [SerializeField] private Button rewardedButton;
    [SerializeField] private Button interstitialButton;
    [SerializeField] private Button bannerButton;
    [SerializeField] private Text bannerLabel;
    [SerializeField] private Button debugFinishButton;
    [SerializeField] private Button debugFailButton;
    [SerializeField] private Button debugSkipButton;
    [SerializeField] private Button closeButton;

    private const string BannerOnText = "Banner：显示中";
    private const string BannerOffText = "Banner：已隐藏";

    private bool bannerVisible;
    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;

        if (rewardedButton != null) rewardedButton.onClick.AddListener(TestRewarded);
        if (interstitialButton != null) interstitialButton.onClick.AddListener(TestInterstitial);
        if (bannerButton != null) bannerButton.onClick.AddListener(ToggleBanner);
        if (debugFinishButton != null) debugFinishButton.onClick.AddListener(OnDebugFinishClicked);
        if (debugFailButton != null) debugFailButton.onClick.AddListener(OnDebugFailClicked);
        if (debugSkipButton != null) debugSkipButton.onClick.AddListener(OnDebugSkipClicked);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    /// <summary>打开测试面板；没有 Mock 服务时禁用全部测试按钮并给出提示。</summary>
    public void Open()
    {
        Initialize();
        bool hasMock = mockAdService != null;
        if (rewardedButton != null) rewardedButton.interactable = hasMock;
        if (interstitialButton != null) interstitialButton.interactable = hasMock;
        if (bannerButton != null) bannerButton.interactable = hasMock;

        if (statusText != null)
        {
            statusText.text = hasMock
                ? "依次点下面的按钮测试三种 Mock 广告；\n状态会实时显示在这里。"
                : "未找到 MockAdService，请先执行 Watermelon/Setup Scene 接线。";
        }

        SetDebugButtonsVisible(false);
        RefreshBannerLabel();
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (mockAdService == null) return;
        // 激励广告播放期间显示三个调试分支按钮；结束后隐藏
        SetDebugButtonsVisible(mockAdService.IsRewardedShowing);
    }

    // —— 激励：完整回调链路测试 ——
    private void TestRewarded()
    {
        if (mockAdService == null) return;
        SetStatus("模拟激励广告播放中…（3 秒后自动“看完”；\n也可用下方调试按钮手动走分支）");
        mockAdService.ShowRewarded(success =>
        {
            SetStatus(success
                ? "回调：看完（success=true）→ 发放奖励 ✅\n真实场景对应“复活成功/金币翻倍”"
                : "回调：失败或跳过（success=false）→ 不发奖 ❌\n真实场景对应“保持原状态，不复活”");
        });
    }

    // —— 插屏：可见覆盖层，验证展示/关闭 ——
    private void TestInterstitial()
    {
        if (mockAdService == null) return;
        mockAdService.ShowInterstitial();
        SetStatus("模拟插屏已弹出（全屏遮罩）。\n点击覆盖层上的“关闭广告”结束。");
    }

    // —— Banner：显示/隐藏开关 ——
    private void ToggleBanner()
    {
        if (mockAdService == null) return;
        bannerVisible = !bannerVisible;
        mockAdService.ShowBanner(bannerVisible);
        RefreshBannerLabel();
        SetStatus(bannerVisible
            ? "模拟 Banner 已显示在屏幕底部。\n去广告开关打开时会自动被屏蔽。"
            : "模拟 Banner 已隐藏。");
    }

    private void OnDebugFinishClicked()
    {
        if (mockAdService == null) return;
        mockAdService.DebugFinishNow();
    }

    private void OnDebugFailClicked()
    {
        if (mockAdService == null) return;
        mockAdService.DebugFail();
    }

    private void OnDebugSkipClicked()
    {
        if (mockAdService == null) return;
        mockAdService.DebugSkip();
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
        Debug.Log("[AdTest] " + message.Replace("\n", " "));
    }

    private void SetDebugButtonsVisible(bool visible)
    {
        if (debugFinishButton != null) debugFinishButton.gameObject.SetActive(visible);
        if (debugFailButton != null) debugFailButton.gameObject.SetActive(visible);
        if (debugSkipButton != null) debugSkipButton.gameObject.SetActive(visible);
    }

    private void RefreshBannerLabel()
    {
        if (bannerLabel != null)
        {
            bannerLabel.text = bannerVisible ? BannerOnText : BannerOffText;
        }
    }
}
