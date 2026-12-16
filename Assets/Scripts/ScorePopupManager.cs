// ============================================================
// ScorePopupManager.cs —— 飘分（+分数）显示管理器（对象池）
// 接线：显式引用 scoreTextPrefab（ScorePopup Prefab 上的 Text）、parentCanvas、popupPoolRoot，
//       由 Watermelon/Setup Scene 或 Inspector 赋值，不再用 FindObjectOfType 查找 Canvas。
// 流程：Show(世界坐标, 分数) → 从池取出 Text 挂到 Canvas → 世界坐标转 Canvas 本地坐标
//       → 设置 anchoredPosition → 播放 ScorePopup → 完成后归还池。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Watermelon.Services;

public class ScorePopupManager : MonoBehaviour
{
    // 飘分 Text 预制体（需自带 ScorePopup 组件；场景中指向 ScorePopup.prefab 上的 Text）
    [Header("接线（场景显式赋值）")]
    [SerializeField] private Text scoreTextPrefab;
    // 飘分挂载的 Canvas
    [SerializeField] private Canvas parentCanvas;
    // 对象池闲置对象收纳节点（Canvas 子物体）
    [SerializeField] private Transform popupPoolRoot;

    // 飘分时长（秒）与上飘距离（Canvas 单位）
    [Header("显示设置")]
    [SerializeField] private float floatDuration = 0.8f;
    [SerializeField] private float floatDistance = 50f;
    // 预热数量：避免开局第一次合并才 Instantiate
    [SerializeField] private int prewarmCount = 5;

    private GameObjectPool<Text> popupPool;
    private Camera cachedCamera;

    private void Awake()
    {
        cachedCamera = Camera.main;
        if (scoreTextPrefab != null)
        {
            popupPool = new GameObjectPool<Text>(scoreTextPrefab, popupPoolRoot, prewarmCount);
        }
    }

    private void Start()
    {
        if (scoreTextPrefab == null)
        {
            Debug.LogError("[ScorePopupManager] scoreTextPrefab 未赋值（请运行 Watermelon/Setup Scene）");
        }

        if (parentCanvas == null)
        {
            Debug.LogError("[ScorePopupManager] parentCanvas 未赋值（请运行 Watermelon/Setup Scene）");
        }
    }

    /// <summary>在指定世界坐标处显示“+分数”飘字，播完自动归还对象池。</summary>
    public void Show(Vector2 worldPosition, int score)
    {
        // 未完成接线时静默返回，避免报错刷屏
        if (popupPool == null || parentCanvas == null)
        {
            return;
        }

        if (cachedCamera == null)
        {
            cachedCamera = Camera.main;
            if (cachedCamera == null)
            {
                return;
            }
        }

        // 从对象池取出并挂到 Canvas 下
        Text popup = popupPool.Get(parentCanvas.transform);
        // 设置显示内容：+分数
        popup.text = "+" + score;

        // 坐标换算：世界坐标 → 屏幕坐标 → Canvas 本地坐标
        Vector2 screenPos = cachedCamera.WorldToScreenPoint(worldPosition);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)parentCanvas.transform,
            screenPos,
            parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cachedCamera,
            out Vector2 localPos);

        // 将飘分放到对应位置并复位旋转
        RectTransform rt = popup.rectTransform;
        rt.anchoredPosition = localPos;
        rt.localRotation = Quaternion.identity;

        // 播放动画；结束时归还对象池
        ScorePopup anim = popup.GetComponent<ScorePopup>();
        if (anim == null)
        {
            anim = popup.gameObject.AddComponent<ScorePopup>();
        }

        anim.Play(floatDuration, floatDistance, () => popupPool?.Release(popup));
    }
}
