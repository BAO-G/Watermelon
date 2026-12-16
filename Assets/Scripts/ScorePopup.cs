// ============================================================
// ScorePopup.cs —— 单个飘分文本的动画（对象池复用）
// 挂载要求：同物体上有 UGUI Text（RequireComponent）。
// 动画：文本淡出 + anchoredPosition 向上飘 floatDistance + 缩放脉冲；
//       播放完成调用 onComplete（由 ScorePopupManager 归还对象池），不 Destroy 自身。
// 由 ScorePopupManager.Show() 从对象池取出后设置位置并调用 Play(duration, distance, onComplete)。
// ============================================================
using System;
using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class ScorePopup : MonoBehaviour
{
    private Text textComponent;

    // Awake 缓存同一物体上的 Text
    private void Awake()
    {
        textComponent = GetComponent<Text>();
    }

    // 播放飘分动画：复位 → 淡出 + 上飘 + 缩放脉冲 → 结束时回调（归还池）
    public void Play(float duration, float floatDistance, Action onComplete = null)
    {
        // 缺少 Text 组件：直接回调归还，避免空引用
        if (textComponent == null)
        {
            onComplete?.Invoke();
            return;
        }

        // 记录起始 anchoredPosition：淡出与上移同时开始
        RectTransform rt = (RectTransform)transform;
        Vector2 startPos = rt.anchoredPosition;

        // 对象池复用前清理上一次残留的 Tween、缩放和透明度
        transform.DOKill();
        DOTween.Kill(textComponent);
        transform.localScale = Vector3.one;
        Color color = textComponent.color;
        color.a = 1f;
        textComponent.color = color;

        textComponent.DOFade(0f, duration).SetEase(Ease.InQuad);
        rt.DOAnchorPosY(startPos.y + floatDistance, duration).SetEase(Ease.OutQuad)
            .OnComplete(() => onComplete?.Invoke());

        // 缩放脉冲：放大再恢复（Yoyo 循环 2 次 = 放大 + 缩小）
        transform.DOScale(1.3f, duration * 0.3f).SetLoops(2, LoopType.Yoyo)
            .OnComplete(() => transform.localScale = Vector3.one);
    }
}
