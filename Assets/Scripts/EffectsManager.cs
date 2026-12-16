// ============================================================
// EffectsManager.cs —— 合并特效与相机震动（对象池）
// 接线：显式引用 mergeParticlePrefab（粒子 Prefab）、particlePoolRoot、mainCamera。
// 职责：合并时从池中取粒子播放并按寿命归还；主相机用 DOTween 抖动后复位。
// 说明：抖动前先 DOKill 旧 Tween 并复位到初始位置，避免连续合并时多个 OnComplete 相互干扰。
// ============================================================
using System.Collections;
using UnityEngine;
using DG.Tweening;
using Watermelon.Services;

public class EffectsManager : MonoBehaviour
{
    // 合并粒子 Prefab（ParticleSystem）与闲置对象收纳节点
    [Header("接线（场景显式赋值）")]
    [SerializeField] private ParticleSystem mergeParticlePrefab;
    [SerializeField] private Transform particlePoolRoot;
    [SerializeField] private Camera mainCamera;

    [Header("屏幕震动")]
    [SerializeField] private bool enableCameraShake = true;
    [SerializeField] private float shakeDuration = 0.1f;
    [SerializeField] private float shakeStrength = 0.1f;
    // 预热粒子数量
    [SerializeField] private int particlePrewarmCount = 4;

    private GameObjectPool<ParticleSystem> particlePool;
    private Vector3 cameraOriginalPos;

    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera != null)
        {
            cameraOriginalPos = mainCamera.transform.position;
        }

        if (mergeParticlePrefab != null)
        {
            particlePool = new GameObjectPool<ParticleSystem>(mergeParticlePrefab, particlePoolRoot, particlePrewarmCount);
        }
    }

    private void Start()
    {
        if (mergeParticlePrefab == null)
        {
            Debug.LogError("[EffectsManager] mergeParticlePrefab 未赋值（请运行 Watermelon/Setup Scene）");
        }

        if (mainCamera == null)
        {
            Debug.LogError("[EffectsManager] 场景中找不到主相机，合并震屏不可用");
        }
    }

    // 合并表现入口：粒子（对象池）+ 相机抖动（可选）
    public void PlayMergeEffect(Vector2 position, int fruitLevel)
    {
        // 1) 粒子：取池对象，放到合并点播放，按粒子总寿命归还（不再 Destroy）
        if (particlePool != null)
        {
            ParticleSystem ps = particlePool.Get(new Vector3(position.x, position.y, 0f), Quaternion.identity);
            ps.Clear(true);
            ps.Play(true);
            StartCoroutine(ReleaseParticle(ps));
        }

        // 2) 相机震动：先终止旧抖动并复位，再启动新抖动，结束后复位到初始位置
        if (enableCameraShake && mainCamera != null)
        {
            Transform cam = mainCamera.transform;
            cam.DOKill();
            cam.position = cameraOriginalPos;
            cam.DOShakePosition(shakeDuration, shakeStrength)
                .OnComplete(() =>
                {
                    if (cam != null)
                    {
                        cam.position = cameraOriginalPos;
                    }
                });
        }
    }

    // 等待粒子自然播放完毕（duration + 最长粒子寿命）后归还对象池
    private IEnumerator ReleaseParticle(ParticleSystem ps)
    {
        float lifetime = ps.main.duration + ps.main.startLifetime.constantMax + 0.05f;
        yield return new WaitForSeconds(lifetime);

        if (ps != null && particlePool != null)
        {
            particlePool.Release(ps);
        }
    }
}
