// ============================================================
// EffectsManager.cs —— 合并特效与相机震动
// 职责：合并时生成粒子 Prefab（mergeParticlePrefab）+ 主相机 DOTween 抖动。
// 现状：mergeParticlePrefab 在场景中为空（{fileID: 0}），因此只会有相机震动，没有粒子。
// 注意：PlayMergeEffect 每次都会记录当前相机位置并启动新的 DOShakePosition，未 Kill 旧 Tween；
//       短时间连续合并时多个 OnComplete 复位可能与新抖动叠加。
// ============================================================
using UnityEngine;
using DG.Tweening;

public class EffectsManager : MonoBehaviour
{
    public static EffectsManager Instance { get; private set; }

    [Header("合并特效预制体（可选）")]
    [SerializeField] private GameObject mergeParticlePrefab;

    [Header("屏幕震动")]
    [SerializeField] private bool enableCameraShake = true;
    [SerializeField] private float shakeDuration = 0.1f;
    [SerializeField] private float shakeStrength = 0.1f;

    private Camera mainCamera;
    private Vector3 cameraOriginalPos;

    private void Awake()
    {
        Instance = this;
        mainCamera = Camera.main;
    }

    // 合并表现入口：粒子（可选）+ 相机抖动（可选）
    public void PlayMergeEffect(Vector2 position, int fruitLevel)
    {
        // 1) 粒子：生成后 1 秒销毁（Prefab 为空则跳过）
        if (mergeParticlePrefab != null)
        {
            GameObject effect = Instantiate(mergeParticlePrefab, position, Quaternion.identity);
            Destroy(effect, 1f);
        }

        // 2) 相机震动：记录原位，抖动结束后复位
        if (enableCameraShake && mainCamera != null)
        {
            cameraOriginalPos = mainCamera.transform.position;
            mainCamera.transform.DOShakePosition(shakeDuration, shakeStrength)
                .OnComplete(() => mainCamera.transform.position = cameraOriginalPos);
        }
    }
}
