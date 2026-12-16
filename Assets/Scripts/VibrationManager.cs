// ============================================================
// VibrationManager.cs —— 震动反馈
// 接线：挂在 Managers 对象上，由 GameManager 显式引用持有（不再提供静态单例，缺失会报错）。
// 现状：VibrateMerge / VibrateGameOver 都调用 Handheld.Vibrate()，仅真机 Android/iOS 生效，编辑器内不触发；
//       enableVibration 由 GameManager 根据 SaveService.Profile.hapticsOn 调用 SetEnabled() 设置；
//       两个方法逻辑相同。
// ============================================================
using UnityEngine;

public class VibrationManager : MonoBehaviour
{
    [Header("震动反馈")]
    // 震动总开关：false 时所有震动请求直接返回（SetEnabled 来自存档 hapticsOn）
    [SerializeField] private bool enableVibration = true;

    /// <summary>设置震动开关（由 GameManager 按存档设置调用）。</summary>
    public void SetEnabled(bool enabled)
    {
        enableVibration = enabled;
    }

    /// <summary>合并时震动（受 enableVibration 控制）。</summary>
    public void VibrateMerge()
    {
        if (!enableVibration)
        {
            return;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

    /// <summary>游戏结束时震动（受 enableVibration 控制）。</summary>
    public void VibrateGameOver()
    {
        if (!enableVibration)
        {
            return;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }
}
