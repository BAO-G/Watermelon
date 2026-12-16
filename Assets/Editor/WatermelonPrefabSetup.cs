// ============================================================
// WatermelonPrefabSetup.cs —— 编辑器生成 P0-2 所需素材资产（仅编辑器）
// 入口：菜单 Watermelon/Setup Assets；WatermelonSceneSetup.SetupScene 也会先调用 EnsureAllAssets()。
// 生成内容（已存在则跳过，不覆盖手工调整）：
//   - Assets/Material/MergeParticle.mat      合并粒子材质（Sprites/Default）
//   - Assets/Prefab/Effects/MergeParticle.prefab  粒子系统（Burst 14~18 颗，暖色，生命 0.25~0.45s）
//   - Assets/Prefab/UI/ScorePopup.prefab     飘分文本（Text + Shadow + ScorePopup）
// ============================================================
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace WatermelonEditor
{
    /// <summary>编辑器素材生成器：创建合并粒子与飘分 Prefab，供场景 Setup 回填引用。</summary>
    public static class WatermelonPrefabSetup
    {
        public const string MergeParticleMaterialPath = "Assets/Material/MergeParticle.mat";
        public const string MergeParticlePrefabPath = "Assets/Prefab/Effects/MergeParticle.prefab";
        public const string ScorePopupPrefabPath = "Assets/Prefab/UI/ScorePopup.prefab";

        [MenuItem("Watermelon/Setup Assets", false, 1)]
        public static void SetupAssetsMenu()
        {
            EnsureAllAssets();
            Debug.Log("[WatermelonPrefabSetup] 素材 Prefab 生成/检查完成（MergeParticle、ScorePopup）。");
        }

        /// <summary>确保本阶段所有素材资产存在（缺失则创建，已有则复用）。</summary>
        public static void EnsureAllAssets()
        {
            EnsureFolder("Assets/Prefab");
            EnsureFolder("Assets/Prefab/Effects");
            EnsureFolder("Assets/Prefab/UI");
            EnsureFolder("Assets/Material");

            Material particleMaterial = EnsureMergeParticleMaterial();
            EnsureMergeParticlePrefab(particleMaterial);
            EnsureScorePopupPrefab();

            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            string leaf = Path.GetFileName(folder);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static Material EnsureMergeParticleMaterial()
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(MergeParticleMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }

            if (shader == null)
            {
                Debug.LogError("[WatermelonPrefabSetup] 找不到适合粒子的 Shader（Sprites/Default / URP Particles Unlit）");
                return null;
            }

            Material material = new Material(shader) { color = Color.white };
            AssetDatabase.CreateAsset(material, MergeParticleMaterialPath);
            return material;
        }

        private static void EnsureMergeParticlePrefab(Material particleMaterial)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MergeParticlePrefabPath) != null)
            {
                return;
            }

            GameObject go = new GameObject("MergeParticle");
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startDelay = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.45f, 1f),
                new Color(1f, 0.65f, 0.2f, 1f));
            main.gravityModifier = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.stopAction = ParticleSystemStopAction.None;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, 16),
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;
            shape.radiusThickness = 0.2f;

            // 颜色：暖黄色 → 白色，生命周期内由不透明淡出到透明
            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0.3f)));

            ParticleSystemRenderer psRenderer = go.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                psRenderer.sortingOrder = 5;
                if (particleMaterial != null)
                {
                    psRenderer.sharedMaterial = particleMaterial;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(go, MergeParticlePrefabPath);
            Object.DestroyImmediate(go);
        }

        private static void EnsureScorePopupPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ScorePopupPrefabPath) != null)
            {
                return;
            }

            GameObject go = new GameObject("ScorePopup", typeof(RectTransform), typeof(Text));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(220f, 80f);
            rt.anchoredPosition = Vector2.zero;

            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = "+20";
            text.fontSize = 52;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.92f, 0.35f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(2f, -2f);

            // ScorePopup 需要同物体的 Text，放在 Text 之后添加
            go.AddComponent<ScorePopup>();

            PrefabUtility.SaveAsPrefabAsset(go, ScorePopupPrefabPath);
            Object.DestroyImmediate(go);
        }
    }
}
#endif
