// ============================================================
// ScorePopup.cs —— 单个飘分文本的动画
// 挂载要求：同物体上有 UGUI Text（RequireComponent）。
// 动画：文本淡出 + anchoredPosition 向上飘 floatDistance，完成后 Destroy 自身；同时做一次缩放脉冲。
// 由 ScorePopupManager.Show() 实例化后调用 Play(duration, distance)。
// ============================================================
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

    // 播放飘分动画：淡出 + 上飘 + 缩放脉冲，结束后销毁自身
    public void Play(float duration, float floatDistance)
    {
        // 缺少 Text 组件直接自毁，避免空引用
        if (textComponent == null)
        {
            Destroy(gameObject);
            return;
        }

        // 记录起始 anchoredPosition：淡出与上移同时开始，上移完成时销毁物体
        RectTransform rt = GetComponent<RectTransform>();
        Vector2 startPos = rt.anchoredPosition;

        textComponent.DOFade(0f, duration).SetEase(Ease.InQuad);
        rt.DOAnchorPosY(startPos.y + floatDistance, duration).SetEase(Ease.OutQuad)
            .OnComplete(() => Destroy(gameObject));

        transform.DOScale(1.3f, duration * 0.3f).SetLoops(2, LoopType.Yoyo);
    }
    // 缩放脉冲：放大再恢复（Yoyo 循环 2 次 = 放大 + 缩小）
}
