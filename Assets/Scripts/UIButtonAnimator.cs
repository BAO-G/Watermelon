// ============================================================
// UIButtonAnimator.cs —— UI 按钮交互反馈动画
// 用法：挂在带 Button 的物体上（[RequireComponent(typeof(Button))]），由编辑器建按钮时自动添加。
// 效果：悬停放大 + 半透明；按下缩小 + 更透明；抬起回到悬停态；移出恢复原样。均基于 DOTween。
// 备注：isPressed 字段仅赋值、未参与逻辑；事件回调会检查 button.interactable。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

/// <summary>
/// 为 UI 按钮添加悬停、点击反馈动画。
/// 直接挂载到任意 Button 所在的 GameObject 上即可生效。
/// 所有动画时长控制在 0.15-0.3s 范围内，确保响应灵敏。
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    // 缩放参数：悬停放大倍率 / 按下缩小倍率 / 过渡时长
    [Header("缩放")]
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float pressScale = 0.95f;
    [SerializeField] private float scaleDuration = 0.15f;

    // 透明度参数：悬停 / 按下时的 CanvasGroup alpha 与过渡时长
    [Header("透明度")]
    [SerializeField] private float hoverAlpha = 0.85f;
    [SerializeField] private float pressAlpha = 0.7f;
    [SerializeField] private float fadeDuration = 0.15f;

    // 缓存的按钮、动态补上的 CanvasGroup、初始缩放（还原基准）、按下标记
    private Button button;
    private CanvasGroup canvasGroup;
    private Vector3 originalScale;
    private bool isPressed;

    private void Awake()
    {
        // 获取 Button 与初始缩放；没有 CanvasGroup 就补一个用来做淡变
        button = GetComponent<Button>();
        originalScale = transform.localScale;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    /// <summary>指针移入：放大 + 半透明（OutBack 带回弹）。</summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable) return;

        transform.DOKill();
        transform.DOScale(originalScale * hoverScale, scaleDuration)
            .SetEase(Ease.OutBack, 0.5f);
        canvasGroup.DOFade(hoverAlpha, fadeDuration);
    }

    /// <summary>指针移出：恢复原始缩放与完全不透明。</summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (!button.interactable) return;

        transform.DOKill();
        transform.DOScale(originalScale, scaleDuration)
            .SetEase(Ease.OutBack, 0.5f);
        canvasGroup.DOFade(1f, fadeDuration);
    }

    /// <summary>按下：缩小 + 更透明，制造“按下去”的反馈。</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable) return;
        isPressed = true;

        transform.DOKill();
        transform.DOScale(originalScale * pressScale, scaleDuration * 0.6f)
            .SetEase(Ease.InBack);
        canvasGroup.DOFade(pressAlpha, fadeDuration * 0.6f);
    }

    /// <summary>抬起：回到悬停态（放大 + 半透明）。</summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (!button.interactable) return;
        isPressed = false;

        transform.DOKill();
        transform.DOScale(originalScale * hoverScale, scaleDuration)
            .SetEase(Ease.OutBack, 0.5f);
        canvasGroup.DOFade(hoverAlpha, fadeDuration);
    }

    // 组件禁用时终止全部 Tween，避免面板关闭后动画残留
    private void OnDisable()
    {
        transform.DOKill();
        canvasGroup.DOKill();
    }
}