// ============================================================
// WatermelonPrefabSetup.cs —— 编辑器生成 P0-2/P0-3 所需素材与面板 Prefab（仅编辑器）
// 入口：菜单 Watermelon/Setup Assets；WatermelonSceneSetup.SetupScene 也会先调用 EnsureAllAssets()。
// 生成内容（已存在则跳过，不覆盖手工调整）：
//   - Assets/Material/MergeParticle.mat            合并粒子材质（Sprites/Default）
//   - Assets/Prefab/Effects/MergeParticle.prefab   粒子系统（Burst 16 颗，暖色，生命 0.25~0.45s）
//   - Assets/Prefab/UI/ScorePopup.prefab           飘分文本（Text + Shadow + ScorePopup）
//   - Assets/Prefab/UI/HomePanel.prefab            开始面板（西瓜图标/标题/最高分/开始/设置）
//   - Assets/Prefab/UI/GameHudPanel.prefab         对局 HUD（分数/最高分/金币/下一个预览）
//   - Assets/Prefab/UI/GameOverPanel.prefab        结算面板（最终分数/本局金币/新纪录/重新开始/设置）
// 分数类文字统一用深棕字 + 浅奶油描边（ApplyScoreTextStyle），避免浅色背景上白字看不清
//   - Assets/Prefab/UI/SettingsPanel.prefab        设置面板（音效/音乐/震动开关、重置存档、关闭）
//   - Assets/Prefab/UI/TutorialPanel.prefab        首局教程提示（知道了，开始游戏）
// ============================================================
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Watermelon.Data;

namespace WatermelonEditor
{
    /// <summary>编辑器素材/面板 Prefab 生成器，供场景 Setup 回填引用。</summary>
    public static class WatermelonPrefabSetup
    {
        public const string MergeParticleMaterialPath = "Assets/Material/MergeParticle.mat";
        public const string MergeParticlePrefabPath = "Assets/Prefab/Effects/MergeParticle.prefab";
        public const string ScorePopupPrefabPath = "Assets/Prefab/UI/ScorePopup.prefab";
        public const string HomePanelPrefabPath = "Assets/Prefab/UI/HomePanel.prefab";
        public const string GameHudPanelPrefabPath = "Assets/Prefab/UI/GameHudPanel.prefab";
        public const string GameOverPanelPrefabPath = "Assets/Prefab/UI/GameOverPanel.prefab";
        public const string SettingsPanelPrefabPath = "Assets/Prefab/UI/SettingsPanel.prefab";
        public const string TutorialPanelPrefabPath = "Assets/Prefab/UI/TutorialPanel.prefab";
        public const string RevivePanelPrefabPath = "Assets/Prefab/UI/RevivePanel.prefab";
        public const string DailyRewardPanelPrefabPath = "Assets/Prefab/UI/DailyRewardPanel.prefab";
        public const string LeaderboardPanelPrefabPath = "Assets/Prefab/UI/LeaderboardPanel.prefab";
        public const string AdTestPanelPrefabPath = "Assets/Prefab/UI/AdTestPanel.prefab";
        public const string DailyRewardConfigPath = "Assets/Resources/Config/DailyRewards.asset";
        public const string FruitConfigPath = "Assets/Resources/Config/Fruits.asset";

        private const string TextureFolder = "Assets/Texture/";
        private const string ButtonTextureName = "a7de1099-ffab-450b-8db5-54b51514fd54.png";
        private const string WatermelonTextureName = "5035266c-8df3-4236-8d82-a375e97a0d9c.png";

        // 分数类文字样式：浅色背景上用深棕字 + 奶油描边，保证可读性
        private static readonly Color ScoreTextColor = new Color(0.16f, 0.10f, 0.06f, 1f);
        private static readonly Color ScoreOutlineColor = new Color(1f, 0.96f, 0.82f, 0.95f);

        [MenuItem("Watermelon/Setup Assets", false, 1)]
        public static void SetupAssetsMenu()
        {
            EnsureAllAssets();
            Debug.Log("[WatermelonPrefabSetup] 素材与面板 Prefab 生成/检查完成。");
        }

        /// <summary>确保所有素材与面板 Prefab 存在（缺失则创建，已有则复用）。</summary>
        public static void EnsureAllAssets()
        {
            EnsureFolder("Assets/Prefab");
            EnsureFolder("Assets/Prefab/Effects");
            EnsureFolder("Assets/Prefab/UI");
            EnsureFolder("Assets/Material");

            Material particleMaterial = EnsureMergeParticleMaterial();
            EnsureMergeParticlePrefab(particleMaterial);
            EnsureScorePopupPrefab();
            EnsureHomePanelPrefab();
            EnsureGameHudPanelPrefab();
            EnsureGameOverPanelPrefab();
            EnsureSettingsPanelPrefab();
            EnsureTutorialPanelPrefab();
            EnsureConfigAssets();
            EnsureRevivePanelPrefab();
            EnsureDailyRewardPanelPrefab();
            EnsureLeaderboardPanelPrefab();
            EnsureAdTestPanelPrefab();

            // 已存在的 Prefab 不会被上面的 Ensure* 重建，这里按名字打补丁（保留 GUID 与场景实例连接）
            PatchExistingPanelPrefabs();

            AssetDatabase.SaveAssets();
        }

        // ==================== 基础工具 ====================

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

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(TextureFolder + fileName);
        }

        private static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static GameObject CreateStretchPanel(string name, float dimAlpha, bool raycastTarget)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image image = root.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, dimAlpha);
            image.raycastTarget = raycastTarget;
            return root;
        }

        private static RectTransform CreateCenteredBox(Transform parent, string name, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;

            Image image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return rt;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            Text text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            Shadow shadow = obj.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(2f, -2f);

            return text;
        }

        /// <summary>分数类文字统一样式：深棕字 + 浅奶油描边，移除旧阴影避免发糊。</summary>
        private static void ApplyScoreTextStyle(Text text)
        {
            if (text == null) return;

            text.color = ScoreTextColor;
            Shadow shadow = text.GetComponent<Shadow>();
            if (shadow != null)
            {
                Object.DestroyImmediate(shadow);
            }

            Outline outline = text.GetComponent<Outline>();
            if (outline == null)
            {
                outline = text.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = ScoreOutlineColor;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;
        }

        /// <summary>在 Prefab 的直接子节点中按名字找组件，供已存在 Prefab 的补丁使用。</summary>
        private static T FindChildComponent<T>(Transform parent, string name) where T : Component
        {
            Transform child = parent != null ? parent.Find(name) : null;
            return child != null ? child.GetComponent<T>() : null;
        }

        /// <summary>已有 Prefab 上按名字补一个按钮（存在则复用），并统一位置与文案。</summary>
        private static Button EnsureButton(Transform parent, string name, string label, float size, Vector2 position)
        {
            Button button = FindChildComponent<Button>(parent, name);
            if (button == null)
            {
                button = CreateButton(parent, name, label, size, 28);
            }
            button.GetComponent<RectTransform>().anchoredPosition = position;
            Text labelText = button.GetComponentInChildren<Text>();
            if (labelText != null) labelText.text = label;
            return button;
        }

        /// <summary>已有 Prefab 上按名字补一个文本（存在则复用）。</summary>
        private static Text EnsureText(Transform parent, string name, string content, int fontSize, Vector2 position, Vector2 size)
        {
            Text text = FindChildComponent<Text>(parent, name);
            if (text == null)
            {
                text = CreateText(parent, name, content, fontSize);
            }
            text.text = content;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = size;
            return text;
        }

        /// <summary>
        /// 子菜单按钮：Unity 原生 Image + Button 的矩形控件，不再复用西瓜圆形贴图。
        /// 深紫底 + 奶油描边，配合浅色文字，保证多行菜单清晰不重叠。
        /// </summary>
        private static Button CreateMenuButton(Transform parent, string name, string label, Vector2 size, int fontSize = 30)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;

            Image image = obj.GetComponent<Image>();
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = new Color(0.24f, 0.19f, 0.31f, 0.98f);
            image.raycastTarget = true;

            Outline outline = obj.GetComponent<Outline>();
            outline.effectColor = new Color(1f, 0.94f, 0.78f, 0.55f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            Button button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.1f, 1.05f, 1f);
            colors.pressedColor = new Color(0.75f, 0.72f, 0.8f, 1f);
            colors.selectedColor = new Color(1.05f, 1.02f, 1f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            Text text = CreateText(obj.transform, "Text", label, fontSize);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.color = new Color(1f, 0.98f, 0.92f, 1f);

            return button;
        }

        /// <summary>已有按钮改成子菜单矩形样式（保留 GameObject 与引用，只换外观/尺寸/位置）。</summary>
        private static Button EnsureMenuButton(Transform parent, string name, string label, Vector2 size, Vector2 position, int fontSize = 30)
        {
            Button button = FindChildComponent<Button>(parent, name);
            if (button == null)
            {
                button = CreateMenuButton(parent, name, label, size, fontSize);
            }
            else
            {
                Image image = button.GetComponent<Image>();
                if (image != null)
                {
                    image.sprite = null;
                    image.type = Image.Type.Simple;
                    image.preserveAspect = false;
                    image.color = new Color(0.24f, 0.19f, 0.31f, 0.98f);
                }
                Outline outline = button.GetComponent<Outline>();
                if (outline == null) outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.94f, 0.78f, 0.55f);
                outline.effectDistance = new Vector2(2f, -2f);
                outline.useGraphicAlpha = true;
                button.targetGraphic = image;
                ColorBlock colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.15f, 1.1f, 1.05f, 1f);
                colors.pressedColor = new Color(0.75f, 0.72f, 0.8f, 1f);
                colors.selectedColor = new Color(1.05f, 1.02f, 1f, 1f);
                colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
                button.colors = colors;

                Text labelText = button.GetComponentInChildren<Text>();
                if (labelText != null)
                {
                    labelText.text = label;
                    labelText.fontSize = fontSize;
                    labelText.color = new Color(1f, 0.98f, 0.92f, 1f);
                }
            }

            RectTransform rt = button.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return button;
        }

        private static Button CreateButton(Transform parent, string name, string label, float size = 180f, int fontSize = 34)
        {
            // 按钮贴图为 163x163 正圆形：必须等高宽 Simple + preserveAspect，不能拉伸/九宫格，否则会压扁成椭圆
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);

            Image image = obj.GetComponent<Image>();
            image.color = new Color(1f, 0.5f, 0.6f);
            Sprite buttonSprite = LoadSprite(ButtonTextureName);
            if (buttonSprite != null)
            {
                image.sprite = buttonSprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
            }

            Button button = obj.GetComponent<Button>();
            button.targetGraphic = image;

            Text text = CreateText(obj.transform, "Text", label, fontSize);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;

            obj.AddComponent<UIButtonAnimator>();
            return button;
        }

        private static void SetObjectRef(SerializedObject so, string propertyName, Object value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"[WatermelonPrefabSetup] 找不到序列化字段：{so.targetObject.GetType().Name}.{propertyName}");
                return;
            }
            property.objectReferenceValue = value;
        }

        // ==================== P0-2 素材 Prefab ====================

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

            SavePrefab(go, MergeParticlePrefabPath);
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

            SavePrefab(go, ScorePopupPrefabPath);
        }

        // ==================== P0-3 面板 Prefab ====================

        private static void EnsureHomePanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HomePanelPrefabPath) != null)
            {
                return;
            }

            GameObject root = CreateStretchPanel("HomePanel", 0.75f, true);

            // 完整西瓜图标（装饰）
            Sprite watermelonSprite = LoadSprite(WatermelonTextureName);
            if (watermelonSprite != null)
            {
                GameObject iconObj = new GameObject("WatermelonIcon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(root.transform, false);
                Image iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = watermelonSprite;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(0f, 520f);
                iconRt.sizeDelta = new Vector2(180f, 180f);
            }

            Text title = CreateText(root.transform, "TitleText", "合成大西瓜", 96);
            title.rectTransform.anchoredPosition = new Vector2(0f, 380f);
            title.rectTransform.sizeDelta = new Vector2(600f, 140f);

            Text highScore = CreateText(root.transform, "HighScoreText", "最高分: 0", 48);
            highScore.rectTransform.anchoredPosition = new Vector2(0f, 200f);
            highScore.rectTransform.sizeDelta = new Vector2(500f, 80f);
            ApplyScoreTextStyle(highScore);

            Button startButton = CreateButton(root.transform, "StartButton", "开始游戏", 180f, 34);
            startButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -80f);

            Button settingsButton = CreateButton(root.transform, "SettingsButton", "设置", 180f, 38);
            settingsButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -290f);

            EnsureMenuButton(root.transform, "DailyRewardButton", "每日奖励", new Vector2(220f, 76f), new Vector2(-240f, -480f), 28);
            EnsureMenuButton(root.transform, "LeaderboardButton", "排行榜", new Vector2(220f, 76f), new Vector2(0f, -480f), 28);
            EnsureMenuButton(root.transform, "RateButton", "评分", new Vector2(220f, 76f), new Vector2(240f, -480f), 28);

            SavePrefab(root, HomePanelPrefabPath);
        }

        private static void EnsureGameHudPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GameHudPanelPrefabPath) != null)
            {
                return;
            }

            GameObject root = CreateStretchPanel("GameHudPanel", 0f, false);
            // HUD 不画背景、不拦截射线
            Image bg = root.GetComponent<Image>();
            bg.enabled = false;

            // ── 左上角：圆形“设置”按钮（140×140），局内点击暂停并打开设置 ──
            Button hudSettingsButton = CreateButton(root.transform, "SettingsButton", "设置", 140f, 32);
            RectTransform hudBtnRt = hudSettingsButton.GetComponent<RectTransform>();
            hudBtnRt.anchorMin = new Vector2(0f, 1f);
            hudBtnRt.anchorMax = new Vector2(0f, 1f);
            hudBtnRt.pivot = new Vector2(0f, 1f);
            hudBtnRt.anchoredPosition = new Vector2(40f, -40f);
            hudBtnRt.sizeDelta = new Vector2(140f, 140f);

            // ── 右上角信息区（全部右对齐，自上而下：分数 / 最高分 / 金币 / 下一个标签+预览）──

            // 1) 当前分数
            Text score = CreateText(root.transform, "ScoreText", "分数: 0", 56);
            score.alignment = TextAnchor.MiddleRight;
            score.rectTransform.anchorMin = new Vector2(1f, 1f);
            score.rectTransform.anchorMax = new Vector2(1f, 1f);
            score.rectTransform.pivot = new Vector2(1f, 1f);
            score.rectTransform.anchoredPosition = new Vector2(-44f, -34f);
            score.rectTransform.sizeDelta = new Vector2(440f, 76f);
            ApplyScoreTextStyle(score);

            // 2) 最高分
            Text highScore = CreateText(root.transform, "HighScoreText", "最高分: 0", 36);
            highScore.alignment = TextAnchor.MiddleRight;
            highScore.rectTransform.anchorMin = new Vector2(1f, 1f);
            highScore.rectTransform.anchorMax = new Vector2(1f, 1f);
            highScore.rectTransform.pivot = new Vector2(1f, 1f);
            highScore.rectTransform.anchoredPosition = new Vector2(-44f, -112f);
            highScore.rectTransform.sizeDelta = new Vector2(440f, 48f);
            ApplyScoreTextStyle(highScore);

            // 3) 金币（存档中的总币）
            Text coins = CreateText(root.transform, "CoinsText", "金币: 0", 36);
            coins.alignment = TextAnchor.MiddleRight;
            coins.rectTransform.anchorMin = new Vector2(1f, 1f);
            coins.rectTransform.anchorMax = new Vector2(1f, 1f);
            coins.rectTransform.pivot = new Vector2(1f, 1f);
            coins.rectTransform.anchoredPosition = new Vector2(-44f, -164f);
            coins.rectTransform.sizeDelta = new Vector2(440f, 48f);
            ApplyScoreTextStyle(coins);

            // 4) “下一个”标签（与预览图同一行，位于预览图左侧）
            Text previewLabel = CreateText(root.transform, "NextLabel", "下一个", 32);
            previewLabel.alignment = TextAnchor.MiddleRight;
            previewLabel.rectTransform.anchorMin = new Vector2(1f, 1f);
            previewLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            previewLabel.rectTransform.pivot = new Vector2(1f, 1f);
            previewLabel.rectTransform.anchoredPosition = new Vector2(-154f, -232f);
            previewLabel.rectTransform.sizeDelta = new Vector2(120f, 48f);
            ApplyScoreTextStyle(previewLabel);

            // 5) 下一个水果预览图（固定 100×100 框，preserveAspect 自适应，锚点/轴心右上）
            GameObject previewObj = new GameObject("NextFruitPreview", typeof(RectTransform), typeof(Image));
            previewObj.transform.SetParent(root.transform, false);
            RectTransform previewRt = previewObj.GetComponent<RectTransform>();
            previewRt.anchorMin = new Vector2(1f, 1f);
            previewRt.anchorMax = new Vector2(1f, 1f);
            previewRt.pivot = new Vector2(1f, 1f);
            previewRt.anchoredPosition = new Vector2(-44f, -214f);
            previewRt.sizeDelta = new Vector2(100f, 100f);
            Image previewImage = previewObj.GetComponent<Image>();
            previewImage.preserveAspect = true;
            previewImage.raycastTarget = false;

            SavePrefab(root, GameHudPanelPrefabPath);
        }

        private static void EnsureGameOverPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPanelPrefabPath) != null)
            {
                return;
            }

            GameObject root = CreateStretchPanel("GameOverPanel", 0.75f, true);

            Text title = CreateText(root.transform, "TitleText", "游戏结束", 84);
            title.rectTransform.anchoredPosition = new Vector2(0f, 300f);
            title.rectTransform.sizeDelta = new Vector2(500f, 120f);

            Text finalScore = CreateText(root.transform, "FinalScoreText", "最终分数: 0", 60);
            finalScore.rectTransform.anchoredPosition = new Vector2(0f, 100f);
            finalScore.rectTransform.sizeDelta = new Vector2(600f, 100f);
            ApplyScoreTextStyle(finalScore);

            // 本局金币：位于最终分数与新纪录之间
            Text runCoins = CreateText(root.transform, "RunCoinsText", "本局金币: 0", 36);
            runCoins.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            runCoins.rectTransform.sizeDelta = new Vector2(600f, 48f);
            ApplyScoreTextStyle(runCoins);

            Text newRecord = CreateText(root.transform, "NewRecordText", "新纪录!", 60);
            newRecord.rectTransform.anchoredPosition = new Vector2(0f, -80f);
            newRecord.rectTransform.sizeDelta = new Vector2(400f, 100f);
            ApplyScoreTextStyle(newRecord);
            newRecord.gameObject.SetActive(false);

            Button restartButton = CreateButton(root.transform, "RestartButton", "重新开始", 180f, 32);
            restartButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -230f);

            Button settingsButton = CreateButton(root.transform, "SettingsButton", "设置", 180f, 38);
            settingsButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -450f);

            Text rank = CreateText(root.transform, "LeaderboardRankText", "上榜! 第 1 名", 36);
            rank.rectTransform.anchoredPosition = new Vector2(0f, 178f);
            rank.rectTransform.sizeDelta = new Vector2(600f, 48f);
            ApplyScoreTextStyle(rank);
            rank.gameObject.SetActive(false);
            CreateMenuButton(root.transform, "ShareButton", "分享", new Vector2(220f, 76f), 28)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-140f, -650f);
            CreateMenuButton(root.transform, "GameOverLeaderboardButton", "排行榜", new Vector2(220f, 76f), 28)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(140f, -650f);

            SavePrefab(root, GameOverPanelPrefabPath);
        }

        private static void EnsureSettingsPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPanelPrefabPath) != null)
            {
                return;
            }

            GameObject root = CreateStretchPanel("SettingsPanel", 0.85f, true);
            root.AddComponent<CanvasGroup>();

            RectTransform box = CreateCenteredBox(root.transform, "Container", new Vector2(880f, 1240f),
                new Color(0.16f, 0.13f, 0.2f, 0.97f));

            Text title = CreateText(box, "TitleText", "设置", 72);
            title.rectTransform.anchoredPosition = new Vector2(0f, 530f);
            title.rectTransform.sizeDelta = new Vector2(500f, 100f);

            Text desc = CreateText(box, "DescText", "修改会自动保存 · 重置会清空最高分并重新显示教程", 24);
            desc.rectTransform.anchoredPosition = new Vector2(0f, 445f);
            desc.rectTransform.sizeDelta = new Vector2(800f, 44f);
            desc.color = new Color(0.8f, 0.8f, 0.88f, 1f);

            // 子菜单统一矩形按钮：行高 88、行距 140，避免圆形按钮堆叠重叠
            Button soundButton = CreateMenuButton(box, "SoundButton", "音效：开", new Vector2(420f, 88f), 32);
            soundButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 300f);

            Button musicButton = CreateMenuButton(box, "MusicButton", "音乐：开", new Vector2(420f, 88f), 32);
            musicButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 160f);

            Button hapticsButton = CreateMenuButton(box, "HapticsButton", "震动：开", new Vector2(420f, 88f), 32);
            hapticsButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 20f);

            Button removeAdsButton = CreateMenuButton(box, "RemoveAdsButton", "去广告：关", new Vector2(420f, 88f), 32);
            removeAdsButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -120f);

            Button adTestButton = CreateMenuButton(box, "AdTestButton", "广告测试", new Vector2(420f, 88f), 32);
            adTestButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -260f);

            Button resetButton = CreateMenuButton(box, "ResetButton", "重置存档", new Vector2(420f, 88f), 32);
            resetButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -400f);

            Button closeButton = CreateMenuButton(box, "CloseButton", "关闭", new Vector2(300f, 82f), 32);
            closeButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -560f);

            SettingsPanel panel = root.AddComponent<SettingsPanel>();
            SerializedObject so = new SerializedObject(panel);
            SetObjectRef(so, "soundButton", soundButton);
            SetObjectRef(so, "soundLabel", soundButton.GetComponentInChildren<Text>());
            SetObjectRef(so, "musicButton", musicButton);
            SetObjectRef(so, "musicLabel", musicButton.GetComponentInChildren<Text>());
            SetObjectRef(so, "hapticsButton", hapticsButton);
            SetObjectRef(so, "hapticsLabel", hapticsButton.GetComponentInChildren<Text>());
            SetObjectRef(so, "removeAdsButton", removeAdsButton);
            SetObjectRef(so, "removeAdsLabel", removeAdsButton.GetComponentInChildren<Text>());
            SetObjectRef(so, "adTestButton", adTestButton);
            SetObjectRef(so, "resetButton", resetButton);
            SetObjectRef(so, "resetLabel", resetButton.GetComponentInChildren<Text>());
            SetObjectRef(so, "closeButton", closeButton);
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, SettingsPanelPrefabPath);
        }

        private static void EnsureTutorialPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TutorialPanelPrefabPath) != null)
            {
                return;
            }

            GameObject root = CreateStretchPanel("TutorialPanel", 0.55f, true);

            RectTransform box = CreateCenteredBox(root.transform, "Container", new Vector2(840f, 820f),
                new Color(0.16f, 0.13f, 0.2f, 0.97f));

            Text title = CreateText(box, "TitleText", "玩法提示", 72);
            title.rectTransform.anchoredPosition = new Vector2(0f, 320f);
            title.rectTransform.sizeDelta = new Vector2(600f, 100f);

            Text body = CreateText(box, "BodyText",
                "1. 按住屏幕，左右拖动水果\n2. 松手，让水果自然落下\n3. 两个相同水果相碰，会合成更大的水果\n4. 水果堆过红色死亡线 2 秒，游戏结束",
                38);
            body.alignment = TextAnchor.MiddleLeft;
            body.lineSpacing = 1.25f;
            body.rectTransform.anchoredPosition = new Vector2(0f, 55f);
            body.rectTransform.sizeDelta = new Vector2(730f, 380f);

            Button dismissButton = CreateButton(box, "DismissButton", "知道了\n开始游戏", 200f, 32);
            dismissButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -270f);
            Text dismissLabel = dismissButton.GetComponentInChildren<Text>();
            if (dismissLabel != null)
            {
                dismissLabel.lineSpacing = 1.05f;
            }

            SavePrefab(root, TutorialPanelPrefabPath);
        }

        // ==================== P1 新增配置与面板 ====================

        private static void EnsureConfigAssets()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Config");

            if (AssetDatabase.LoadAssetAtPath<DailyRewardConfig>(DailyRewardConfigPath) == null)
            {
                var rewards = ScriptableObject.CreateInstance<DailyRewardConfig>();
                AssetDatabase.CreateAsset(rewards, DailyRewardConfigPath);
            }

            if (AssetDatabase.LoadAssetAtPath<FruitConfig>(FruitConfigPath) == null)
            {
                var fruits = ScriptableObject.CreateInstance<FruitConfig>();
                fruits.entries = new List<FruitConfigEntry>
                {
                    new FruitConfigEntry { type = FruitType.Fruit1, spawnWeight = 1, mergeScore = 10 },
                    new FruitConfigEntry { type = FruitType.Fruit2, spawnWeight = 1, mergeScore = 20 },
                    new FruitConfigEntry { type = FruitType.Fruit3, spawnWeight = 1, mergeScore = 30 },
                    new FruitConfigEntry { type = FruitType.Fruit4, spawnWeight = 0, mergeScore = 40 },
                    new FruitConfigEntry { type = FruitType.Fruit5, spawnWeight = 0, mergeScore = 50 },
                    new FruitConfigEntry { type = FruitType.Fruit6, spawnWeight = 0, mergeScore = 60 },
                };
                AssetDatabase.CreateAsset(fruits, FruitConfigPath);
            }
        }

        private static void EnsureRevivePanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RevivePanelPrefabPath) != null) return;

            GameObject root = CreateStretchPanel("RevivePanel", 0.92f, true);
            RectTransform box = CreateCenteredBox(root.transform, "Container", new Vector2(800f, 760f),
                new Color(0.13f, 0.11f, 0.17f, 0.99f));

            Text title = CreateText(box, "TitleText", "再试一次?", 64);
            title.rectTransform.anchoredPosition = new Vector2(0f, 290f);
            title.rectTransform.sizeDelta = new Vector2(600f, 90f);

            Text countdown = CreateText(box, "CountdownText", "是否复活？5 秒后结算", 34);
            countdown.rectTransform.anchoredPosition = new Vector2(0f, 190f);
            countdown.rectTransform.sizeDelta = new Vector2(680f, 60f);

            Button watchAd = CreateMenuButton(box, "WatchAdButton", "看广告复活", new Vector2(420f, 84f), 32);
            watchAd.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 60f);

            Button useCoins = CreateMenuButton(box, "UseCoinsButton", "金币复活 (50)", new Vector2(420f, 84f), 32);
            useCoins.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -80f);

            Button giveUp = CreateMenuButton(box, "GiveUpButton", "放弃结算", new Vector2(300f, 78f), 30);
            giveUp.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -220f);

            Button debugFinish = CreateMenuButton(box, "DebugFinishButton", "立即看完", new Vector2(180f, 64f), 24);
            debugFinish.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, -320f);
            Button debugFail = CreateMenuButton(box, "DebugFailButton", "模拟失败", new Vector2(180f, 64f), 24);
            debugFail.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -320f);
            Button debugSkip = CreateMenuButton(box, "DebugSkipButton", "模拟跳过", new Vector2(180f, 64f), 24);
            debugSkip.GetComponent<RectTransform>().anchoredPosition = new Vector2(190f, -320f);

            var panel = root.AddComponent<RevivePanel>();
            var so = new SerializedObject(panel);
            SetObjectRef(so, "watchAdButton", watchAd);
            SetObjectRef(so, "useCoinsButton", useCoins);
            SetObjectRef(so, "useCoinsLabel", useCoins.GetComponentInChildren<Text>());
            SetObjectRef(so, "giveUpButton", giveUp);
            SetObjectRef(so, "countdownText", countdown);
            SetObjectRef(so, "debugFinishButton", debugFinish);
            SetObjectRef(so, "debugFailButton", debugFail);
            SetObjectRef(so, "debugSkipButton", debugSkip);
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, RevivePanelPrefabPath);
        }

        private static void EnsureAdTestPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(AdTestPanelPrefabPath) != null) return;

            GameObject root = CreateStretchPanel("AdTestPanel", 0.92f, true);
            RectTransform box = CreateCenteredBox(root.transform, "Container", new Vector2(880f, 1160f),
                new Color(0.13f, 0.11f, 0.17f, 0.99f));

            Text title = CreateText(box, "TitleText", "广告测试 (Mock)", 56);
            title.rectTransform.anchoredPosition = new Vector2(0f, 490f);
            title.rectTransform.sizeDelta = new Vector2(640f, 90f);

            Text status = CreateText(box, "StatusText", "依次点下面的按钮测试三种 Mock 广告", 28);
            status.rectTransform.anchoredPosition = new Vector2(0f, 300f);
            status.rectTransform.sizeDelta = new Vector2(760f, 220f);
            status.color = new Color(1f, 0.88f, 0.4f, 1f);

            Button rewarded = CreateMenuButton(box, "RewardedButton", "测试激励广告", new Vector2(420f, 84f), 32);
            rewarded.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 80f);

            Button interstitial = CreateMenuButton(box, "InterstitialButton", "测试插屏广告", new Vector2(420f, 84f), 32);
            interstitial.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -60f);

            Button banner = CreateMenuButton(box, "BannerButton", "Banner：已隐藏", new Vector2(420f, 84f), 32);
            banner.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -200f);

            Button debugFinish = CreateMenuButton(box, "DebugFinishButton", "立即看完", new Vector2(180f, 64f), 24);
            debugFinish.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, -330f);
            Button debugFail = CreateMenuButton(box, "DebugFailButton", "模拟失败", new Vector2(180f, 64f), 24);
            debugFail.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -330f);
            Button debugSkip = CreateMenuButton(box, "DebugSkipButton", "模拟跳过", new Vector2(180f, 64f), 24);
            debugSkip.GetComponent<RectTransform>().anchoredPosition = new Vector2(190f, -330f);

            Button close = CreateMenuButton(box, "CloseButton", "关闭", new Vector2(300f, 78f), 30);
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -450f);

            var panel = root.AddComponent<AdTestPanel>();
            var so = new SerializedObject(panel);
            SetObjectRef(so, "statusText", status);
            SetObjectRef(so, "rewardedButton", rewarded);
            SetObjectRef(so, "interstitialButton", interstitial);
            SetObjectRef(so, "bannerButton", banner);
            SetObjectRef(so, "bannerLabel", banner.GetComponentInChildren<Text>());
            SetObjectRef(so, "debugFinishButton", debugFinish);
            SetObjectRef(so, "debugFailButton", debugFail);
            SetObjectRef(so, "debugSkipButton", debugSkip);
            SetObjectRef(so, "closeButton", close);
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, AdTestPanelPrefabPath);
        }

        private static void EnsureDailyRewardPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(DailyRewardPanelPrefabPath) != null) return;

            GameObject root = CreateStretchPanel("DailyRewardPanel", 0.92f, true);
            RectTransform box = CreateCenteredBox(root.transform, "Container", new Vector2(820f, 720f),
                new Color(0.13f, 0.11f, 0.17f, 0.99f));

            Text title = CreateText(box, "TitleText", "每日奖励", 64);
            title.rectTransform.anchoredPosition = new Vector2(0f, 280f);
            title.rectTransform.sizeDelta = new Vector2(600f, 90f);

            Text day = CreateText(box, "DayText", "第 1 天奖励", 40);
            day.rectTransform.anchoredPosition = new Vector2(0f, 160f);
            day.rectTransform.sizeDelta = new Vector2(640f, 60f);

            Text reward = CreateText(box, "RewardText", "+50 金币", 48);
            reward.rectTransform.anchoredPosition = new Vector2(0f, 70f);
            reward.rectTransform.sizeDelta = new Vector2(640f, 70f);
            reward.color = new Color(1f, 0.88f, 0.4f, 1f);

            Button claim = CreateMenuButton(box, "ClaimButton", "领取今日奖励", new Vector2(420f, 84f), 32);
            claim.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -60f);

            Button close = CreateMenuButton(box, "CloseButton", "关闭", new Vector2(300f, 78f), 30);
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -190f);

            var panel = root.AddComponent<DailyRewardPanel>();
            var so = new SerializedObject(panel);
            SetObjectRef(so, "dayText", day);
            SetObjectRef(so, "rewardText", reward);
            SetObjectRef(so, "claimButton", claim);
            SetObjectRef(so, "closeButton", close);
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, DailyRewardPanelPrefabPath);
        }

        private static void EnsureLeaderboardPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(LeaderboardPanelPrefabPath) != null) return;

            GameObject root = CreateStretchPanel("LeaderboardPanel", 0.92f, true);
            RectTransform box = CreateCenteredBox(root.transform, "Container", new Vector2(820f, 1000f),
                new Color(0.13f, 0.11f, 0.17f, 0.99f));

            Text entries = CreateText(box, "EntriesText", "本地排行榜 Top 10", 30);
            entries.alignment = TextAnchor.UpperLeft;
            entries.rectTransform.anchoredPosition = new Vector2(0f, 60f);
            entries.rectTransform.sizeDelta = new Vector2(740f, 780f);

            Button close = CreateMenuButton(box, "CloseButton", "关闭", new Vector2(300f, 78f), 30);
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -430f);

            var panel = root.AddComponent<LeaderboardPanel>();
            var so = new SerializedObject(panel);
            SetObjectRef(so, "entriesText", entries);
            SetObjectRef(so, "closeButton", close);
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(root, LeaderboardPanelPrefabPath);
        }

        // ==================== 已存在 Prefab 的补丁（保留 GUID 与场景实例连接） ====================

        private static void PatchExistingPanelPrefabs()
        {
            PatchPrefab(HomePanelPrefabPath, PatchHomePanelTexts);
            PatchPrefab(GameHudPanelPrefabPath, PatchGameHudPanelTexts);
            PatchPrefab(GameOverPanelPrefabPath, PatchGameOverPanelTexts);
            PatchPrefab(SettingsPanelPrefabPath, PatchSettingsPanelButtons);
            PatchPrefab(RevivePanelPrefabPath, PatchRevivePanelLayout);
            PatchPrefab(DailyRewardPanelPrefabPath, PatchDailyRewardPanelLayout);
            PatchPrefab(LeaderboardPanelPrefabPath, PatchLeaderboardPanelLayout);
        }

        private static void PatchPrefab(string path, System.Action<GameObject> patch)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;

            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                patch(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void PatchHomePanelTexts(GameObject root)
        {
            ApplyScoreTextStyle(FindChildComponent<Text>(root.transform, "HighScoreText"));
            EnsureMenuButton(root.transform, "DailyRewardButton", "每日奖励", new Vector2(220f, 76f), new Vector2(-240f, -480f), 28);
            EnsureMenuButton(root.transform, "LeaderboardButton", "排行榜", new Vector2(220f, 76f), new Vector2(0f, -480f), 28);
            EnsureMenuButton(root.transform, "RateButton", "评分", new Vector2(220f, 76f), new Vector2(240f, -480f), 28);
        }

        private static void SetPanelDim(GameObject root, float alpha, Color boxColor)
        {
            Image dim = root.GetComponent<Image>();
            if (dim != null) dim.color = new Color(0f, 0f, 0f, alpha);
            Transform box = root.transform.Find("Container");
            if (box != null)
            {
                Image boxImage = box.GetComponent<Image>();
                if (boxImage != null) boxImage.color = boxColor;
            }
        }

        private static void PatchRevivePanelLayout(GameObject root)
        {
            SetPanelDim(root, 0.92f, new Color(0.13f, 0.11f, 0.17f, 0.99f));
            Transform box = root.transform.Find("Container");
            if (box == null) return;

            Text title = FindChildComponent<Text>(box, "TitleText");
            if (title != null)
            {
                title.rectTransform.anchoredPosition = new Vector2(0f, 290f);
                title.rectTransform.sizeDelta = new Vector2(600f, 90f);
            }
            Text countdown = FindChildComponent<Text>(box, "CountdownText");
            if (countdown != null)
            {
                countdown.rectTransform.anchoredPosition = new Vector2(0f, 190f);
                countdown.rectTransform.sizeDelta = new Vector2(680f, 60f);
            }
            EnsureMenuButton(box, "WatchAdButton", "看广告复活", new Vector2(420f, 84f), new Vector2(0f, 60f), 32);
            EnsureMenuButton(box, "UseCoinsButton", "金币复活 (50)", new Vector2(420f, 84f), new Vector2(0f, -80f), 32);
            EnsureMenuButton(box, "GiveUpButton", "放弃结算", new Vector2(300f, 78f), new Vector2(0f, -220f), 30);
            Button debugFinish = EnsureMenuButton(box, "DebugFinishButton", "立即看完", new Vector2(180f, 64f), new Vector2(-190f, -320f), 24);
            Button debugFail = EnsureMenuButton(box, "DebugFailButton", "模拟失败", new Vector2(180f, 64f), new Vector2(0f, -320f), 24);
            Button debugSkip = EnsureMenuButton(box, "DebugSkipButton", "模拟跳过", new Vector2(180f, 64f), new Vector2(190f, -320f), 24);

            RevivePanel panel = root.GetComponent<RevivePanel>();
            if (panel != null)
            {
                var so = new SerializedObject(panel);
                SetObjectRef(so, "debugFinishButton", debugFinish);
                SetObjectRef(so, "debugFailButton", debugFail);
                SetObjectRef(so, "debugSkipButton", debugSkip);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PatchDailyRewardPanelLayout(GameObject root)
        {
            SetPanelDim(root, 0.92f, new Color(0.13f, 0.11f, 0.17f, 0.99f));
            Transform box = root.transform.Find("Container");
            if (box == null) return;

            Text title = FindChildComponent<Text>(box, "TitleText");
            if (title != null)
            {
                title.rectTransform.anchoredPosition = new Vector2(0f, 280f);
                title.rectTransform.sizeDelta = new Vector2(600f, 90f);
            }
            Text day = FindChildComponent<Text>(box, "DayText");
            if (day != null)
            {
                day.rectTransform.anchoredPosition = new Vector2(0f, 160f);
                day.rectTransform.sizeDelta = new Vector2(640f, 60f);
            }
            Text reward = FindChildComponent<Text>(box, "RewardText");
            if (reward != null)
            {
                reward.rectTransform.anchoredPosition = new Vector2(0f, 70f);
                reward.rectTransform.sizeDelta = new Vector2(640f, 70f);
            }
            EnsureMenuButton(box, "ClaimButton", "领取今日奖励", new Vector2(420f, 84f), new Vector2(0f, -60f), 32);
            EnsureMenuButton(box, "CloseButton", "关闭", new Vector2(300f, 78f), new Vector2(0f, -190f), 30);
        }

        private static void PatchLeaderboardPanelLayout(GameObject root)
        {
            SetPanelDim(root, 0.92f, new Color(0.13f, 0.11f, 0.17f, 0.99f));
            Transform box = root.transform.Find("Container");
            if (box == null) return;
            EnsureMenuButton(box, "CloseButton", "关闭", new Vector2(300f, 78f), new Vector2(0f, -430f), 30);
        }

        private static void PatchSettingsPanelButtons(GameObject root)
        {
            Transform container = root.transform.Find("Container");
            if (container == null) return;

            Vector2 row = new Vector2(420f, 88f);
            EnsureMenuButton(container, "SoundButton", "音效：开", row, new Vector2(0f, 300f), 32);
            EnsureMenuButton(container, "MusicButton", "音乐：开", row, new Vector2(0f, 160f), 32);
            EnsureMenuButton(container, "HapticsButton", "震动：开", row, new Vector2(0f, 20f), 32);
            EnsureMenuButton(container, "RemoveAdsButton", "去广告：关", row, new Vector2(0f, -120f), 32);
            EnsureMenuButton(container, "AdTestButton", "广告测试", row, new Vector2(0f, -260f), 32);
            EnsureMenuButton(container, "ResetButton", "重置存档", row, new Vector2(0f, -400f), 32);
            EnsureMenuButton(container, "CloseButton", "关闭", new Vector2(300f, 82f), new Vector2(0f, -560f), 32);

            SettingsPanel settings = root.GetComponent<SettingsPanel>();
            if (settings == null) return;

            Button removeAds = FindChildComponent<Button>(container, "RemoveAdsButton");
            Button adTestBtn = FindChildComponent<Button>(container, "AdTestButton");
            var so = new SerializedObject(settings);
            SetObjectRef(so, "removeAdsButton", removeAds);
            SetObjectRef(so, "removeAdsLabel", removeAds != null ? removeAds.GetComponentInChildren<Text>() : null);
            SetObjectRef(so, "adTestButton", adTestBtn);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PatchGameHudPanelTexts(GameObject root)
        {
            ApplyScoreTextStyle(FindChildComponent<Text>(root.transform, "ScoreText"));
            ApplyScoreTextStyle(FindChildComponent<Text>(root.transform, "HighScoreText"));

            Text previewLabel = FindChildComponent<Text>(root.transform, "NextLabel");
            if (previewLabel != null)
            {
                previewLabel.rectTransform.anchoredPosition = new Vector2(-154f, -232f);
            }
            ApplyScoreTextStyle(previewLabel);

            Transform preview = root.transform.Find("NextFruitPreview");
            if (preview != null)
            {
                RectTransform previewRt = preview.GetComponent<RectTransform>();
                if (previewRt != null)
                {
                    previewRt.anchoredPosition = new Vector2(-44f, -214f);
                }
            }

            Text coins = FindChildComponent<Text>(root.transform, "CoinsText");
            if (coins == null)
            {
                coins = CreateText(root.transform, "CoinsText", "金币: 0", 36);
            }
            coins.alignment = TextAnchor.MiddleRight;
            RectTransform coinsRt = coins.rectTransform;
            coinsRt.anchorMin = new Vector2(1f, 1f);
            coinsRt.anchorMax = new Vector2(1f, 1f);
            coinsRt.pivot = new Vector2(1f, 1f);
            coinsRt.anchoredPosition = new Vector2(-44f, -164f);
            coinsRt.sizeDelta = new Vector2(440f, 48f);
            ApplyScoreTextStyle(coins);
        }

        private static void PatchGameOverPanelTexts(GameObject root)
        {
            ApplyScoreTextStyle(FindChildComponent<Text>(root.transform, "FinalScoreText"));

            Text newRecord = FindChildComponent<Text>(root.transform, "NewRecordText");
            if (newRecord != null)
            {
                newRecord.rectTransform.anchoredPosition = new Vector2(0f, -80f);
            }
            ApplyScoreTextStyle(newRecord);

            Text runCoins = FindChildComponent<Text>(root.transform, "RunCoinsText");
            if (runCoins == null)
            {
                runCoins = CreateText(root.transform, "RunCoinsText", "本局金币: 0", 36);
            }
            runCoins.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            runCoins.rectTransform.sizeDelta = new Vector2(600f, 48f);
            ApplyScoreTextStyle(runCoins);

            // 排行榜名次与结算页入口
            Text rank = EnsureText(root.transform, "LeaderboardRankText", "上榜! 第 1 名", 36,
                new Vector2(0f, 178f), new Vector2(600f, 48f));
            ApplyScoreTextStyle(rank);
            rank.gameObject.SetActive(false);
            EnsureMenuButton(root.transform, "ShareButton", "分享", new Vector2(220f, 76f), new Vector2(-140f, -650f), 28);
            EnsureMenuButton(root.transform, "GameOverLeaderboardButton", "排行榜", new Vector2(220f, 76f), new Vector2(140f, -650f), 28);
        }
    }
}
#endif
