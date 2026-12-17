using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Watermelon.Data;

/// <summary>本地排行榜面板：显示存档里的 Top 10（名字/分数/UTC 时间）。</summary>
public class LeaderboardPanel : MonoBehaviour
{
    [SerializeField] private Text entriesText;
    [SerializeField] private Button closeButton;

    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    public void Open(SaveService save)
    {
        Initialize();
        if (entriesText != null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("本地排行榜 Top 10");
            var entries = save != null ? save.Profile.leaderboard : null;
            if (entries == null || entries.Length == 0)
            {
                sb.AppendLine("暂无记录");
            }
            else
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    var entry = entries[i];
                    if (entry == null) continue;
                    string when = new System.DateTime(entry.claimedUtcTicks, System.DateTimeKind.Utc)
                        .ToLocalTime().ToString("MM-dd HH:mm");
                    sb.AppendLine((i + 1) + ". " + entry.playerName + "  " + entry.score + " 分  " + when);
                }
            }
            entriesText.text = sb.ToString();
        }
        gameObject.SetActive(true);
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
