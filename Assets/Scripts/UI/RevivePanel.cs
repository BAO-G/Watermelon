using System;
using UnityEngine;
using UnityEngine.UI;
using Watermelon.Data;
using Watermelon.Services;

/// <summary>
/// 复活面板：每局一次、5 秒倒计时（真实时间，不受 timeScale 影响）。
/// 可看激励广告复活或花金币复活；广告未完成不发奖，点放弃/倒计时结束直接结算。
/// </summary>
public class RevivePanel : MonoBehaviour
{
    [Header("按钮与文本（RevivePanel.prefab 内部赋值）")]
    [SerializeField] private Button watchAdButton;
    [SerializeField] private Button useCoinsButton;
    [SerializeField] private Text useCoinsLabel;
    [SerializeField] private Button giveUpButton;
    [SerializeField] private Text countdownText;

    [Header("参数")]
    [SerializeField] private float reviveSeconds = 5f;

    private Action onReviveWithAd;
    private Action onReviveWithCoins;
    private Action onGiveUp;
    private IAdService adService;
    private float remaining;
    private bool waitingAd;
    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;

        if (watchAdButton != null) watchAdButton.onClick.AddListener(OnWatchAdClicked);
        if (useCoinsButton != null) useCoinsButton.onClick.AddListener(OnUseCoinsClicked);
        if (giveUpButton != null) giveUpButton.onClick.AddListener(OnGiveUpClicked);
    }

    /// <summary>打开复活面板并绑定三种选择；倒计时按未缩放时间走。</summary>
    public void Open(SaveService save, IAdService ads, int coinCost,
        Action reviveWithAd, Action reviveWithCoins, Action giveUp)
    {
        Initialize();
        onReviveWithAd = reviveWithAd;
        onReviveWithCoins = reviveWithCoins;
        onGiveUp = giveUp;
        adService = ads;
        remaining = Mathf.Max(0.1f, reviveSeconds);
        waitingAd = false;

        bool canUseCoins = save != null && save.Profile.coins >= coinCost;
        bool canWatchAd = ads != null && ads.IsRewardedReady;
        if (watchAdButton != null) watchAdButton.gameObject.SetActive(canWatchAd);
        if (useCoinsButton != null) useCoinsButton.interactable = canUseCoins;
        if (useCoinsLabel != null) useCoinsLabel.text = "金币复活 (" + coinCost + ")";
        UpdateCountdownText();

        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!gameObject.activeSelf || waitingAd) return;

        remaining -= Time.unscaledDeltaTime;
        if (remaining <= 0f)
        {
            remaining = 0f;
            Close();
            onGiveUp?.Invoke();
            return;
        }
        UpdateCountdownText();
    }

    private void UpdateCountdownText()
    {
        if (countdownText != null)
        {
            countdownText.text = "是否复活？" + Mathf.CeilToInt(remaining) + " 秒后结算";
        }
    }

    private void OnWatchAdClicked()
    {
        if (waitingAd || adService == null || !adService.IsRewardedReady) return;
        waitingAd = true;
        if (countdownText != null) countdownText.text = "模拟广告播放中…";
        adService.ShowRewarded(success =>
        {
            waitingAd = false;
            if (success)
            {
                Close();
                onReviveWithAd?.Invoke();
            }
            else
            {
                UpdateCountdownText();
            }
        });
    }

    private void OnUseCoinsClicked()
    {
        if (waitingAd) return;
        Close();
        onReviveWithCoins?.Invoke();
    }

    private void OnGiveUpClicked()
    {
        if (waitingAd) return;
        Close();
        onGiveUp?.Invoke();
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
