// ============================================================
// UIManager.cs —— UI 面板切换、分数/最高分文本、下一个水果预览与文字动效
// 接线：挂在 Managers/GameManager 对象上，由 WatermelonSceneSetup 在编辑器里回填所有引用。
// 面板：HomePanel（开始）/ GameHudPanel（对局 HUD）/ GameOverPanel（结算）为 Prefab 实例，切换走同一个 TransitionTo。
// 功能面板：SettingsPanel（设置，开关持久化/重置存档）与 TutorialPanel（仅首次进入对局显示）。
// 所有动画用 DOTween 并 SetUpdate(true)（Time.timeScale 为 0 时仍可播放）。
// 存档：Bind(SaveService) 注入；设置/重置后通过 OnProfileChanged 同步首页最高分与教程状态。
// ============================================================
using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Watermelon.Data;
using Watermelon.Services;

public class UIManager : MonoBehaviour
{
    // 三个主面板引用（场景中的 Prefab 实例，由 Setup Scene 赋值）
    [Header("面板")]
    public GameObject startPanel;
    public GameObject gamePanel;
    public GameObject gameOverPanel;

    // 功能面板与入口按钮（场景显式赋值：SafeAreaRoot 下的 SettingsPanel/TutorialPanel 实例及按钮）
    [Header("功能面板")]
    public SettingsPanel settingsPanel;
    public GameObject tutorialPanel;
    public RevivePanel revivePanel;
    public DailyRewardPanel dailyRewardPanel;
    public LeaderboardPanel leaderboardPanel;
    public Button homeSettingsButton;
    public Button gameOverSettingsButton;
    public Button hudSettingsButton;
    public Button tutorialDismissButton;
    public Button homeDailyRewardButton;
    public Button homeLeaderboardButton;
    public Button homeRateButton;
    public Button gameOverShareButton;
    public Button gameOverLeaderboardButton;

    // 各面板上的文本引用（startHighScoreText 当前场景中为 null）
    [Header("文本")]
    public Text scoreText;
    public Text highScoreText;
    /// <summary>对局 HUD 的总金币文本（来自存档）。</summary>
    public Text coinsText;
    /// <summary>结算面板的本局金币文本。</summary>
    public Text runCoinsText;
    public Text startTitleText;
    public Text startHighScoreText;
    public Text finalScoreText;
    public Text newRecordText;
    public Text leaderboardRankText;

    // 下一个水果预览图（GamePanel 右上角）
    [Header("下一个水果预览")]
    public Image nextFruitImage;

    // 面板切换与文字动效参数（时长单位：秒）
    [Header("动画参数")]
    [SerializeField] private float panelFadeDuration = 0.3f;
    [SerializeField] private float panelScaleDuration = 0.35f;
    [SerializeField] private float childStaggerDelay = 0.08f; // 子元素依次入场间隔
    [SerializeField] private float scorePunchScale = 0.25f;
    [SerializeField] private float nextFruitSwapDuration = 0.25f;

    // 三个面板的 CanvasGroup（Awake 时确保存在，用于淡入淡出）；currentTransition 为子元素交错动画序列
    private CanvasGroup startCanvasGroup;
    private CanvasGroup gameCanvasGroup;
    private CanvasGroup gameOverCanvasGroup;
    private Sequence currentTransition;
    // 注入的存档服务（Bind 时来自 GameManager）
    private SaveService saveService;
    // 每日奖励服务（从 Resources/Config/DailyRewards 读取配置；无配置时仍可打开面板但不可领）
    private DailyRewardService dailyRewardService;
    private int lastCurrentScore;
    // 是否由“对局中打开设置”触发了暂停（关闭设置时据此恢复 Time.timeScale）
    private bool settingsPausedTime;
    // 上一次显示的最高分：用于判断本次是否真正刷新纪录（避免每次加分都播放破纪录动画导致文字越弹越大）
    private int lastDisplayedHighScore = -1;
    // 分数类文字的基准色：从 Prefab 上的初始颜色缓存，动画结束回到它而不是写死白色
    private Color scoreBaseColor = Color.white;
    private Color highScoreBaseColor = Color.white;

    // Awake：为三个面板补齐 CanvasGroup，并绑定设置/教程按钮、确保教程初始隐藏
    private void Awake()
    {
        // 先缓存分数类文字的初始颜色，后续 DOTween 动画以它为基准恢复
        if (scoreText != null) scoreBaseColor = scoreText.color;
        if (highScoreText != null) highScoreBaseColor = highScoreText.color;

        EnsureCanvasGroup(ref startCanvasGroup, startPanel);
        EnsureCanvasGroup(ref gameCanvasGroup, gamePanel);
        EnsureCanvasGroup(ref gameOverCanvasGroup, gameOverPanel);

        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }

        if (homeSettingsButton != null) homeSettingsButton.onClick.AddListener(OpenSettings);
        if (gameOverSettingsButton != null) gameOverSettingsButton.onClick.AddListener(OpenSettings);
        if (hudSettingsButton != null) hudSettingsButton.onClick.AddListener(OpenSettings);
        if (tutorialDismissButton != null) tutorialDismissButton.onClick.AddListener(DismissTutorial);
        if (homeDailyRewardButton != null) homeDailyRewardButton.onClick.AddListener(OpenDailyReward);
        if (homeLeaderboardButton != null) homeLeaderboardButton.onClick.AddListener(OpenLeaderboard);
        if (gameOverLeaderboardButton != null) gameOverLeaderboardButton.onClick.AddListener(OpenLeaderboard);
        if (homeRateButton != null)
        {
            homeRateButton.gameObject.SetActive(ShareService.CanRate);
            homeRateButton.onClick.AddListener(OpenRate);
        }
        if (gameOverShareButton != null) gameOverShareButton.onClick.AddListener(ShareCurrentScore);
        if (settingsPanel != null) settingsPanel.OnClosed += HandleSettingsClosed;
    }

    /// <summary>注入存档服务（由 GameManager.Start 调用）：同步首页最高分并订阅存档变化。</summary>
    public void Bind(SaveService save)
    {
        if (saveService != null)
        {
            saveService.OnProfileChanged -= HandleProfileChanged;
        }

        saveService = save;
        if (saveService != null)
        {
            DailyRewardConfig rewardConfig = Resources.Load<DailyRewardConfig>("Config/DailyRewards");
            dailyRewardService = new DailyRewardService(saveService, rewardConfig);
            saveService.OnProfileChanged += HandleProfileChanged;
            UpdateStartHighScore(saveService.Profile.highScore);
            UpdateCoins(saveService.Profile.coins);
        }
    }

    // 存档变化（设置开关/重置/最高分/金币刷新）：同步首页最高分与 HUD 总币
    private void HandleProfileChanged(PlayerProfile profile)
    {
        UpdateStartHighScore(profile.highScore);
        UpdateCoins(profile.coins);
    }

    // 首页 / 结算 / 对局 HUD 的“设置”按钮：打开设置面板（面板内部自行刷新开关状态）
    private void OpenSettings()
    {
        if (settingsPanel == null || saveService == null)
        {
            return;
        }

        // 从对局 HUD 打开（GameHudPanel 正处于显示状态）视为局内暂停：冻结时间
        // 首页/结算打开时 gamePanel 已隐藏，不改变 Time.timeScale
        if (!settingsPanel.gameObject.activeSelf && gamePanel != null && gamePanel.activeSelf)
        {
            settingsPausedTime = true;
            Time.timeScale = 0f;
        }

        settingsPanel.Open(saveService);
    }

    // 设置面板关闭：若此前是局内暂停打开的，恢复时间流速
    private void HandleSettingsClosed()
    {
        if (settingsPausedTime)
        {
            settingsPausedTime = false;
            Time.timeScale = 1f;
        }
    }

    /// <summary>首次进入对局时显示教程提示；已看过 tutorialSeen 或未接线时不显示。</summary>
    public void ShowTutorialIfNeeded()
    {
        if (tutorialPanel == null || saveService == null)
        {
            return;
        }

        if (saveService.Profile.tutorialSeen)
        {
            return;
        }

        tutorialPanel.SetActive(true);
    }

    /// <summary>点击“知道了，开始游戏”：关闭教程并写入 tutorialSeen，以后不再显示。</summary>
    public void DismissTutorial()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }
        saveService?.MarkTutorialSeen();
    }

    /// <summary>打开 7 日奖励面板（首页入口）。</summary>
    public void OpenDailyReward()
    {
        dailyRewardPanel?.Open(saveService, dailyRewardService);
    }

    /// <summary>打开本地排行榜面板（首页/结算入口）。</summary>
    public void OpenLeaderboard()
    {
        leaderboardPanel?.Open(saveService);
    }

    /// <summary>分享当前分数；无商店链接时只复制文案。</summary>
    public void ShareCurrentScore()
    {
        ShareService.ShareScore(lastCurrentScore);
    }

    /// <summary>跳转评分；包名未确定时安全返回。</summary>
    public void OpenRate()
    {
        ShareService.OpenRate();
    }

    // 取面板上的 CanvasGroup；没有则动态添加
    private void EnsureCanvasGroup(ref CanvasGroup cg, GameObject panel)
    {
        if (panel == null) return;
        cg = panel.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            cg = panel.AddComponent<CanvasGroup>();
        }
    }

    // ==================== 面板切换 ====================

    /// <summary>显示开始面板并刷新首页最高分，同时播放标题呼吸动画。</summary>
    public void ShowStartPanel(int highScore)
    {
        // 刷新首页最高分文本（startHighScoreText 为空时什么也不做）
        UpdateStartHighScore(highScore);
        TransitionTo(startPanel, startCanvasGroup, true);
        PlayTitleBreathe();
    }

    /// <summary>进入对局：显示 GamePanel（无子元素交错动画）。</summary>
    public void ShowGamePanel()
    {
        TransitionTo(gamePanel, gameCanvasGroup, false);
    }

    /// <summary>打开复活选择面板（倒计时与三种选择由 RevivePanel 自己处理）。</summary>
    public void ShowRevivePanel(SaveService save, IAdService ads, int coinCost,
        Action reviveWithAd, Action reviveWithCoins, Action giveUp)
    {
        revivePanel?.Open(save, ads, coinCost, reviveWithAd, reviveWithCoins, giveUp);
    }

    /// <summary>显示结算面板：填充最终分数、本局金币、按条件显示“新纪录!”并弹入。</summary>
    public void ShowGameOverPanel(int finalScore, int highScore, int runCoins = 0, int rank = -1)
    {
        // 填充最终分数文本
        if (finalScoreText != null)
            finalScoreText.text = "最终分数: " + finalScore;

        // 填充本局金币文本
        if (runCoinsText != null)
            runCoinsText.text = "本局金币: " + runCoins;

        // 本地排行榜名次（未进榜则隐藏）
        if (leaderboardRankText != null)
        {
            bool hasRank = rank > 0;
            leaderboardRankText.gameObject.SetActive(hasRank);
            if (hasRank) leaderboardRankText.text = "上榜! 第 " + rank + " 名";
        }

        // 新纪录判定：finalScore >= highScore 且分数 > 0（注意：此处 highScore 可能是刚被本局刷新后的值）
        if (newRecordText != null)
        {
            bool isNewRecord = finalScore >= highScore && finalScore > 0;
            newRecordText.gameObject.SetActive(isNewRecord);
        }

        // 切到结算面板；若显示“新纪录!”，面板出现后让它从 0 弹到 1
        TransitionTo(gameOverPanel, gameOverCanvasGroup, true, () =>
        {
            if (newRecordText != null && newRecordText.gameObject.activeSelf)
            {
                newRecordText.transform.localScale = Vector3.zero;
                newRecordText.transform.DOScale(1f, 0.4f)
                    .SetEase(Ease.OutBack)
                    .SetDelay(0.2f);
            }
        });
    }

    /// <summary>
    /// 核心面板切换：当前面板淡出 → 目标面板淡入+缩放弹入
    /// </summary>
    private void TransitionTo(GameObject targetPanel, CanvasGroup targetCg, bool animateChildren, System.Action onComplete = null)
    {
        // 清除之前的过渡动画
        // 终止上一次的子元素交错序列
        currentTransition?.Kill();

        if (targetPanel == null) return;

        // 激活目标面板并做 alpha 0→1
        targetPanel.SetActive(true);
        if (targetCg != null)
        {
            targetCg.alpha = 0f;
            targetCg.DOFade(1f, panelFadeDuration).SetUpdate(true);
        }

        // 对目标面板做缩放弹入
        Transform targetTransform = targetPanel.transform;
        targetTransform.localScale = Vector3.one * 0.9f;
        targetTransform.DOScale(1f, panelScaleDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);

        // 隐藏另外两个面板
        // 隐藏其他面板
        HidePanel(startPanel, startCanvasGroup, targetPanel);
        HidePanel(gamePanel, gameCanvasGroup, targetPanel);
        HidePanel(gameOverPanel, gameOverCanvasGroup, targetPanel);

        // 子元素依次入场
        // 可选：对面板直接子物体做交错入场
        if (animateChildren)
        {
            AnimateChildrenSequence(targetPanel, targetTransform);
        }
    }

    // 隐藏非目标面板：先 DOKill，再淡出并在完成后 SetActive(false)
    private void HidePanel(GameObject panel, CanvasGroup cg, GameObject except)
    {
        if (panel == null || panel == except) return;
        if (cg != null)
        {
        // 防止同一面板残留旧 Tween 干扰
            cg.DOKill();
            cg.DOFade(0f, panelFadeDuration * 0.5f)
                .SetUpdate(true)
                .OnComplete(() => panel.SetActive(false));
        }
        else
        {
            panel.SetActive(false);
        }
    }

    /// <summary>
    /// 面板子元素依次入场：从下往上淡入，带交错延迟
    /// </summary>
    private void AnimateChildrenSequence(GameObject panel, Transform panelTransform)
    {
        int childCount = panelTransform.childCount;
        if (childCount == 0) return;

        currentTransition = DOTween.Sequence();
        // 新建交错动画序列并保存到 currentTransition

        for (int i = 0; i < childCount; i++)
        {
        // 每个子物体：先记录目标位置，再把位置下移 30、alpha 置 0
            Transform child = panelTransform.GetChild(i);
            CanvasGroup childCg = child.GetComponent<CanvasGroup>();
            if (childCg == null) childCg = child.gameObject.AddComponent<CanvasGroup>();

            Vector3 targetPos = child.localPosition;
            child.localPosition = targetPos + new Vector3(0, -30, 0);
            childCg.alpha = 0f;

        // 延迟 = 序号 × childStaggerDelay
            float delay = i * childStaggerDelay;

            currentTransition.Insert(delay,
                child.DOLocalMove(targetPos, 0.35f).SetEase(Ease.OutCubic));
            currentTransition.Insert(delay,
                childCg.DOFade(1f, 0.3f));
        }

        // 序列自然结束（未被 Kill）时清空引用
        currentTransition.OnComplete(() => currentTransition = null);
    }

    // ==================== 分数更新 ====================

    /// <summary>刷新当前分数与最高分文本，并播放加分/打破纪录动效。</summary>
    public void UpdateScore(int score, int highScore)
    {
        lastCurrentScore = score;
        // 只有最高分比上一次显示值更高时才播放破纪录闪烁（等值/首次显示不算，避免每分都叠加动画）
        bool isNewHighScore = lastDisplayedHighScore >= 0 && score > 0 && highScore > lastDisplayedHighScore;
        lastDisplayedHighScore = highScore;

        // 分数文本（右上角“分数: N”）：先清掉旧 Tween 并复位颜色/缩放，再播放脉冲与变色
        if (scoreText != null)
        {
            scoreText.text = "分数: " + score;
            DOTween.Kill(scoreText);
            scoreText.transform.DOKill();
            scoreText.color = scoreBaseColor;
            scoreText.transform.localScale = Vector3.one;
            scoreText.transform.DOPunchScale(Vector3.one * scorePunchScale, 0.3f, 6);
            scoreText.DOColor(new Color(1f, 0.85f, 0.3f), 0.15f)
                .OnComplete(() =>
                {
                    if (scoreText != null)
                    {
                        scoreText.DOColor(scoreBaseColor, 0.25f);
                    }
                });
        }

        if (highScoreText != null)
        {
            highScoreText.text = "最高分: " + highScore;
        }

        // 真正打破最高分时播放闪烁效果
        if (isNewHighScore)
        {
            PlayHighScoreBreak();
        }
    }

    /// <summary>刷新 HUD 总金币文本（来自存档的累计余额）。</summary>
    public void UpdateCoins(int coins)
    {
        if (coinsText != null)
        {
            coinsText.text = "金币: " + coins;
        }
    }

    /// <summary>刷新首页最高分文本（startHighScoreText 已由 Setup Scene 指向 HomePanel 内文本）。</summary>
    public void UpdateStartHighScore(int highScore)
    {
        if (startHighScoreText != null)
        {
            startHighScoreText.text = "最高分: " + highScore;
        }
    }

    // ==================== 下一个水果预览 ====================

    /// <summary>更新“下一个水果”预览图：从水果 Prefab 取 SpriteRenderer.sprite，缩小→换图→弹回。</summary>
    public void UpdateNextFruitPreview(Fruit fruitPrefab)
    {
        if (nextFruitImage == null || fruitPrefab == null) return;

        // 从 Prefab 子物体上找 SpriteRenderer 取 sprite（Prefab 上没有则跳过）
        SpriteRenderer sr = fruitPrefab.GetComponentInChildren<SpriteRenderer>();
        if (sr == null) return;

        // 缩放消失 → 换图 → 弹入
        nextFruitImage.transform.DOKill();
        nextFruitImage.transform.DOScale(0.5f, nextFruitSwapDuration * 0.5f)
            .SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                // 换图并保持比例，在固定预览框内自适应显示，不再改 RectTransform 尺寸（避免影响右上角布局）
                nextFruitImage.sprite = sr.sprite;
                nextFruitImage.preserveAspect = true;
                nextFruitImage.transform.DOScale(1f, nextFruitSwapDuration * 0.5f)
                    .SetEase(Ease.OutBack);
            });
    }

    // 销毁时终止面板切换序列、解绑按钮监听并取消存档订阅
    private void OnDestroy()
    {
        currentTransition?.Kill();

        if (homeSettingsButton != null) homeSettingsButton.onClick.RemoveListener(OpenSettings);
        if (gameOverSettingsButton != null) gameOverSettingsButton.onClick.RemoveListener(OpenSettings);
        if (hudSettingsButton != null) hudSettingsButton.onClick.RemoveListener(OpenSettings);
        if (tutorialDismissButton != null) tutorialDismissButton.onClick.RemoveListener(DismissTutorial);
        if (homeDailyRewardButton != null) homeDailyRewardButton.onClick.RemoveListener(OpenDailyReward);
        if (homeLeaderboardButton != null) homeLeaderboardButton.onClick.RemoveListener(OpenLeaderboard);
        if (gameOverLeaderboardButton != null) gameOverLeaderboardButton.onClick.RemoveListener(OpenLeaderboard);
        if (homeRateButton != null) homeRateButton.onClick.RemoveListener(OpenRate);
        if (gameOverShareButton != null) gameOverShareButton.onClick.RemoveListener(ShareCurrentScore);
        if (settingsPanel != null) settingsPanel.OnClosed -= HandleSettingsClosed;

        // 若面板被销毁时仍处于局内暂停状态，兜底恢复时间流速，避免 timeScale 卡在 0
        if (settingsPausedTime)
        {
            settingsPausedTime = false;
            Time.timeScale = 1f;
        }

        if (saveService != null)
        {
            saveService.OnProfileChanged -= HandleProfileChanged;
        }
    }

    // ==================== 文字动效 ====================

    /// <summary>
    /// 开始面板标题呼吸效果：无限循环的轻微缩放，吸引注意力但不干扰阅读。
    /// 使用 Ease.InOutSine 确保缓动平滑自然，LoopType.Yoyo 实现往复运动。
    /// </summary>
    private void PlayTitleBreathe()
    {
        if (startTitleText == null) return;
        startTitleText.transform.DOKill();
        startTitleText.transform.localScale = Vector3.one;
        startTitleText.transform.DOScale(1.05f, 1.2f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true);
    }

    /// <summary>
    /// 打破最高分时的闪烁效果：文字短暂变金色 + 放大脉冲。
    /// 使用 Sequence 确保颜色变化和缩放动画同步，完成后恢复白色。
    /// </summary>
    private void PlayHighScoreBreak()
    {
        if (highScoreText == null) return;

        // 先终止旧 Tween 并复位缩放/颜色：旧实现每次合成都新建 Sequence 叠加 DOPunchScale，
        // 连续的 DOPunchScale 会在未归零的缩放上继续累加，导致最高分文字越变越大。
        DOTween.Kill(highScoreText);
        highScoreText.transform.DOKill();
        highScoreText.color = highScoreBaseColor;
        highScoreText.transform.localScale = Vector3.one;

        highScoreText.transform.DOPunchScale(Vector3.one * 0.12f, 0.35f, 8);
        highScoreText.DOColor(new Color(1f, 0.85f, 0.3f), 0.12f)
            .OnComplete(() =>
            {
                if (highScoreText != null)
                {
                    highScoreText.DOColor(highScoreBaseColor, 0.25f);
                }
            });
    }
}