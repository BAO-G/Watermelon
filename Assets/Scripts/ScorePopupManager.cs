// ============================================================
// ScorePopupManager.cs —— 飘分（+分数）显示管理器（单例）
// 接线：挂在 Managers 对象上；scoreTextPrefab 需指向一个 Canvas 下的 Text 预制体。
// 流程：Show(世界坐标, 分数) → 世界坐标转屏幕坐标 → 转 Canvas 本地坐标 → 设置 anchoredPosition → 播放动画。
// 现状：场景中 scoreTextPrefab 为空（{fileID: 0}）→ Show() 直接 return，合并时看不到飘分。
// ============================================================
using UnityEngine;
using UnityEngine.UI;

public class ScorePopupManager : MonoBehaviour
{
    public static ScorePopupManager Instance { get; private set; }

    // 飘分 Text 预制体（Canvas 下）；当前场景为 null → Show 直接返回
    [Header("飘分文本预制体（Canvas 下的 Text）")]
    [SerializeField] private Text scoreTextPrefab;

    // 飘分时长（秒）与上飘距离（Canvas 单位）
    [Header("显示设置")]
    [SerializeField] private float floatDuration = 0.8f;
    [SerializeField] private float floatDistance = 50f;
    // 运行时缓存的 Canvas 引用（取场景中找到的第一个 Canvas）

    private Canvas parentCanvas;

    private void Awake()
    {
        // 单例赋值并查找 Canvas
        Instance = this;
        parentCanvas = FindObjectOfType<Canvas>();
    }

    public void Show(Vector2 worldPosition, int score)
    {
        // 没有预制体或 Canvas 时静默返回
        if (scoreTextPrefab == null || parentCanvas == null)
        {
            return;
        }

        // 实例化飘分文本并挂到 Canvas 下
        Text popup = Instantiate(scoreTextPrefab, parentCanvas.transform);
        // 设置显示内容：+分数
        popup.text = "+" + score;

        // 坐标换算：世界坐标 → 屏幕坐标 → Canvas 本地坐标
        Vector2 screenPos = Camera.main.WorldToScreenPoint(worldPosition);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.GetComponent<RectTransform>(),
            screenPos,
            parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Camera.main,
            out Vector2 localPos);

        // 将飘分放到对应位置
        RectTransform rt = popup.GetComponent<RectTransform>();
        rt.anchoredPosition = localPos;

        // 播放动画；若预制体没有 ScorePopup 组件则动态补一个再播放
        ScorePopup anim = popup.GetComponent<ScorePopup>();
        if (anim != null)
        {
            anim.Play(floatDuration, floatDistance);
        }
        else
        {
            popup.gameObject.AddComponent<ScorePopup>().Play(floatDuration, floatDistance);
        }
    }
}
