// ============================================================
// WatermelonPrefabSetup.cs —— 编辑器生成 P0-2/P0-3 所需素材与面板 Prefab（仅编辑器）
// 入口：菜单 Watermelon/Setup Assets；WatermelonSceneSetup.SetupScene 也会先调用 EnsureAllAssets()。
// 生成内容（已存在则跳过，不覆盖手工调整）：
//   - Assets/Material/MergeParticle.mat            合并粒子材质（Sprites/Default）
//   - Assets/Prefab/Effects/MergeParticle.prefab   粒子系统（Burst 16 颗，暖色，生命 0.25~0.45s）
//   - Assets/Prefab/UI/ScorePopup.prefab           飘分文本（Text + Shadow + ScorePopup）
//   - Assets/Prefab/UI/HomePanel.prefab            开始面板（西瓜图标/标题/最高分/开始/设置）
//   - Assets/Prefab/UI/GameHudPanel.prefab         对局 HUD（分数/最高分/下一个预览）
//   - Assets/Prefab/UI/GameOverPanel.prefab        结算面板（最终分数/新纪录/重新开始/设置）
//   - Assets/Prefab/UI/SettingsPanel.prefab        设置面板（音效/音乐/震动开关、重置存档、关闭）
//   - Assets/Prefab/UI/TutorialPanel.prefab        首局教程提示（知道了，开始游戏）
// ============================================================
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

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

        private const string TextureFolder = "Assets/Texture/";
        private const string ButtonTextureName = "a7de1099-ffab-450b-8db5-54b51514fd54.png";
        private const string WatermelonTextureName = "5035266c-8df3-4236-8d82-a375e97a0d9c.png";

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

            Button startButton = CreateButton(root.transform, "StartButton", "开始游戏", 180f, 34);
            startButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -80f);

            Button settingsButton = CreateButton(root.transform, "SettingsButton", "设置", 180f, 38);
            settingsButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -290f);

            SavePrefab(root, HomePanelPrefabPath);
        }

        private static void EnsureGameHudPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GameHudPanelPrefabPath) != null)
            {
                // 兼容 P0-3 旧版 HUD Prefab：若缺少“设置”按钮则补进 Prefab 资产（保留 GUID 与实例连接）
                EnsureHudSettingsButtonOnExistingPrefab();
                return;
            }

            GameObject root = CreateStretchPanel("GameHudPanel", 0f, false);
            // HUD 不画背景、不拦截射线
            Image bg = root.GetComponent<Image>();
            bg.enabled = false;

            // 左上角：当前分数（锚点/轴心左上）
            Text score = CreateText(root.transform, "ScoreText", "0", 72);
            score.rectTransform.anchorMin = new Vector2(0f, 1f);
            score.rectTransform.anchorMax = new Vector2(0f, 1f);
            score.rectTransform.pivot = new Vector2(0f, 1f);
            // 左上角先放圆形“设置”按钮，分数右移避开
            score.rectTransform.anchoredPosition = new Vector2(200f, -55f);
            score.rectTransform.sizeDelta = new Vector2(300f, 100f);

            // 右上角：最高分（锚点/轴心右上）
            Text highScore = CreateText(root.transform, "HighScoreText", "最高分: 0", 48);
            highScore.rectTransform.anchorMin = new Vector2(1f, 1f);
            highScore.rectTransform.anchorMax = new Vector2(1f, 1f);
            highScore.rectTransform.pivot = new Vector2(1f, 1f);
            highScore.rectTransform.anchoredPosition = new Vector2(-50f, -50f);
            highScore.rectTransform.sizeDelta = new Vector2(400f, 80f);

            // 右上“下一个”标签
            Text previewLabel = CreateText(root.transform, "NextLabel", "下一个", 36);
            previewLabel.rectTransform.anchorMin = new Vector2(1f, 1f);
            previewLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            previewLabel.rectTransform.pivot = new Vector2(1f, 1f);
            previewLabel.rectTransform.anchoredPosition = new Vector2(-50f, -140f);
            previewLabel.rectTransform.sizeDelta = new Vector2(150f, 50f);

            // 下一个水果预览图（锚点右上，由 UIManager.UpdateNextFruitPreview 动态换图）
            GameObject previewObj = new GameObject("NextFruitPreview", typeof(RectTransform), typeof(Image));
            previewObj.transform.SetParent(root.transform, false);
            RectTransform previewRt = previewObj.GetComponent<RectTransform>();
            previewRt.anchorMin = new Vector2(1f, 1f);
            previewRt.anchorMax = new Vector2(1f, 1f);
            previewRt.pivot = new Vector2(1f, 1f);
            previewRt.anchoredPosition = new Vector2(-50f, -200f);
            previewRt.sizeDelta = new Vector2(120f, 120f);
            Image previewImage = previewObj.GetComponent<Image>();
            previewImage.preserveAspect = true;
            previewImage.raycastTarget = false;

            // 左上角圆形“设置”按钮：局内点击打开设置面板并暂停（UIManager 在 HUD 显示时把 timeScale 置 0）
            Button hudSettingsButton = CreateButton(root.transform, "SettingsButton", "设置", 140f, 32);
            RectTransform hudBtnRt = hudSettingsButton.GetComponent<RectTransform>();
            hudBtnRt.anchorMin = new Vector2(0f, 1f);
            hudBtnRt.anchorMax = new Vector2(0f, 1f);
            hudBtnRt.pivot = new Vector2(0f, 1f);
            hudBtnRt.anchoredPosition = new Vector2(40f, -40f);
            hudBtnRt.sizeDelta = new Vector2(140f, 140f);

            SavePrefab(root, GameHudPanelPrefabPath);
        }

        // 兼容旧版 HUD Prefab：缺少设置按钮时补到左上角，并把分数文本右移避开（保留 Prefab GUID）
        private static void EnsureHudSettingsButtonOnExistingPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameHudPanelPrefabPath);
            if (prefab == null)
            {
                return;
            }

            bool hasButton = prefab.transform.Find("SettingsButton") != null;
            Transform scoreTransform = prefab.transform.Find("ScoreText");
            bool scoreNeedsMove = scoreTransform != null && scoreTransform.GetComponent<RectTransform>().anchoredPosition.x < 150f;
            if (hasButton && !scoreNeedsMove)
            {
                return;
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(GameHudPanelPrefabPath);
            if (!hasButton)
            {
                Button hudSettingsButton = CreateButton(contents.transform, "SettingsButton", "设置", 140f, 32);
                RectTransform hudBtnRt = hudSettingsButton.GetComponent<RectTransform>();
                hudBtnRt.anchorMin = new Vector2(0f, 1f);
                hudBtnRt.anchorMax = new Vector2(0f, 1f);
                hudBtnRt.pivot = new Vector2(0f, 1f);
                hudBtnRt.anchoredPosition = new Vector2(40f, -40f);
                hudBtnRt.sizeDelta = new Vector2(140f, 140f);
            }
            else
            {
                // 已有旧版右上按钮：挪到左上并改成圆形
                Transform btn = contents.transform.Find("SettingsButton");
                RectTransform btnRt = btn.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0f, 1f);
                btnRt.anchorMax = new Vector2(0f, 1f);
                btnRt.pivot = new Vector2(0f, 1f);
                btnRt.anchoredPosition = new Vector2(40f, -40f);
                btnRt.sizeDelta = new Vector2(140f, 140f);
                Image img = btn.GetComponent<Image>();
                if (img != null) { img.type = Image.Type.Simple; img.preserveAspect = true; }
            }

            Transform score = contents.transform.Find("ScoreText");
            if (score != null)
            {
                RectTransform scoreRt = score.GetComponent<RectTransform>();
                scoreRt.anchoredPosition = new Vector2(200f, -55f);
                scoreRt.sizeDelta = new Vector2(300f, 100f);
            }

            PrefabUtility.SaveAsPrefabAsset(contents, GameHudPanelPrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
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

            Text newRecord = CreateText(root.transform, "NewRecordText", "新纪录!", 60);
            newRecord.rectTransform.anchoredPosition = new Vector2(0f, -50f);
            newRecord.rectTransform.sizeDelta = new Vector2(400f, 100f);
            newRecord.color = Color.yellow;
            newRecord.gameObject.SetActive(false);

            Button restartButton = CreateButton(root.transform, "RestartButton", "重新开始", 180f, 32);
            restartButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -230f);

            Button settingsButton = CreateButton(root.transform, "SettingsButton", "设置", 180f, 38);
            settingsButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -450f);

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

            Button soundButton = CreateButton(box, "SoundButton", "音效：开", 180f, 30);
            soundButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 300f);

            Button musicButton = CreateButton(box, "MusicButton", "音乐：开", 180f, 30);
            musicButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 105f);

            Button hapticsButton = CreateButton(box, "HapticsButton", "震动：开", 180f, 30);
            hapticsButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -90f);

            Button resetButton = CreateButton(box, "ResetButton", "重置存档", 180f, 30);
            resetButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -300f);
            resetButton.GetComponent<Image>().color = new Color(0.95f, 0.45f, 0.42f, 1f);

            Button closeButton = CreateButton(box, "CloseButton", "关闭", 150f, 34);
            closeButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -520f);

            SettingsPanel panel = root.AddComponent<SettingsPanel>();
            SerializedObject so = new SerializedObject(panel);
            SetObjectRef(so, "soundButton", soundButton);
            SetObjectRef(so, "soundLabel", soundButton.GetComponentInChildren<Text>());
            SetObjectRef(so, "musicButton", musicButton);
            SetObjectRef(so, "musicLabel", musicButton.GetComponentInChildren<Text>());
            SetObjectRef(so, "hapticsButton", hapticsButton);
            SetObjectRef(so, "hapticsLabel", hapticsButton.GetComponentInChildren<Text>());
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
    }
}
#endif
