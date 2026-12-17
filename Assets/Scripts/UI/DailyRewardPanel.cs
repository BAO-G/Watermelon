using System;
using UnityEngine;
using UnityEngine.UI;
using Watermelon.Data;

/// <summary>7 日奖励面板：显示下一天奖励、领取入账；今日已领则禁用按钮。</summary>
public class DailyRewardPanel : MonoBehaviour
{
    [SerializeField] private Text dayText;
    [SerializeField] private Text rewardText;
    [SerializeField] private Button claimButton;
    [SerializeField] private Button closeButton;

    private SaveService save;
    private DailyRewardService service;
    private Action<int> onClaimed;
    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        if (claimButton != null) claimButton.onClick.AddListener(OnClaimClicked);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    public void Open(SaveService saveService, DailyRewardService rewardService, Action<int> claimed = null)
    {
        Initialize();
        save = saveService;
        service = rewardService;
        onClaimed = claimed;
        Refresh();
        gameObject.SetActive(true);
    }

    private void Refresh()
    {
        if (service == null) return;

        bool canClaim = service.CanClaim;
        int day = service.NextDayIndex + 1;
        if (dayText != null)
        {
            dayText.text = canClaim ? "第 " + day + " 天奖励" : "今日已领取，明天再来";
        }
        if (rewardText != null)
        {
            rewardText.text = "+" + service.NextRewardCoins + " 金币";
        }
        if (claimButton != null)
        {
            claimButton.interactable = canClaim && save != null;
        }
    }

    private void OnClaimClicked()
    {
        if (service == null) return;
        if (service.TryClaim(out int coins))
        {
            Refresh();
            onClaimed?.Invoke(coins);
        }
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
