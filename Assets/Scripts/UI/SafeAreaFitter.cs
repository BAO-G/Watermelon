using UnityEngine;

/// <summary>
/// 安全区适配：挂在 Canvas 下的 SafeAreaRoot 上，按 Screen.safeArea 调整该 RectTransform 的锚点，
/// 让所有 UI 面板避开刘海/挖孔/圆角区域；CanvasBackground 留在 Canvas 直属子节点保持全屏铺满。
/// 在分辨率或安全区变化时自动重算（编辑器/桌面端安全区等于全屏，不产生偏移）。
/// </summary>
public class SafeAreaFitter : MonoBehaviour
{
    private RectTransform rectTransform;
    private Rect lastSafeArea = new Rect(0f, 0f, 0f, 0f);
    private Vector2Int lastResolution = new Vector2Int(0, 0);

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        ApplySafeArea();
    }

    private void OnEnable()
    {
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }
        ApplySafeArea();
    }

    private void Update()
    {
        Vector2Int resolution = new Vector2Int(Screen.width, Screen.height);
        if (Screen.safeArea != lastSafeArea || resolution != lastResolution)
        {
            ApplySafeArea();
        }
    }

    private void ApplySafeArea()
    {
        if (rectTransform == null || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        Rect safeArea = Screen.safeArea;
        lastSafeArea = safeArea;
        lastResolution = new Vector2Int(Screen.width, Screen.height);

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;
        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
