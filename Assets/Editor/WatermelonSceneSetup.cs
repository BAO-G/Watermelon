// ============================================================
// WatermelonSceneSetup.cs —— 编辑器一键搭场景工具（仅编辑器）
// 入口：菜单 Watermelon/Setup Scene；整个过程包在 Undo 组内，可一次撤销。
// P0-3 后流程：
//   1) EnsureCanvas（CanvasBackground 全屏底图 + 1080x1920 宽度适配）
//   2) EnsureEventSystem、ConfigureCamera（orthographicSize=6.5）
//   3) WatermelonPrefabSetup.EnsureAllAssets()：补齐素材与面板 Prefab
//   4) EnsureManagers：GameManager 所在物体补齐 UIManager/Audio/Effects/ScorePopup/Vibration 组件
//   5) EnsureSafeAreaRoot：Canvas 下建 SafeAreaRoot（挂 SafeAreaFitter），所有面板挂其下；移除旧内联面板
//   6) 实例化/复用 HomePanel / GameHudPanel / GameOverPanel / SettingsPanel / TutorialPanel Prefab
//   7) SetupUiReferences：回填 UIManager 文本/面板/设置按钮/教程引用与 GameManager 的开始/重开按钮
//   8) WireManagers：显式接线管理器引用、DeathLine 组件、对象池根节点、粒子/飘分 Prefab 引用
//   9) DisableOldButton、SetDirty、标记场景待保存
// 注意：本工具不会赋值 GameManager.fruits、ftuirTransform、音频 clips（需在 Inspector 手工配置）。
// ============================================================
#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Watermelon.Services;

namespace WatermelonEditor
{
    /// <summary>编辑器一键搭建/修复 SampleScene 的 UI 层级、Prefab 实例与引用绑定。</summary>
    public static class WatermelonSceneSetup
    {
        // 旧版内联面板命名（P0-3 起改为 Prefab 实例，保留常量用于清理）
        private static readonly string[] LegacyPanelNames = { "StartPanel", "GamePanel", "GameOverPanel" };

        [MenuItem("Watermelon/Setup Scene", false, 0)]
        public static void SetupScene()
        {
            Undo.SetCurrentGroupName("Setup Watermelon Scene");
            int group = Undo.GetCurrentGroup();

            // 1) 画布 + 2) EventSystem / 相机
            Canvas canvas = EnsureCanvas();
            EnsureEventSystem();
            ConfigureCamera();

            // 3) 确保素材与面板 Prefab 存在
            WatermelonPrefabSetup.EnsureAllAssets();

            // 4) Managers 对象与组件
            GameObject managersObj = EnsureManagers();
            GameManager gameManager = managersObj.GetComponent<GameManager>();
            UIManager uiManager = managersObj.GetComponent<UIManager>();

            // 5) 安全区根节点 + 清理旧内联面板
            RectTransform safeAreaRoot = EnsureSafeAreaRoot(canvas.transform);
            RemoveLegacyPanels(canvas.transform);

            // 6) 面板 Prefab 实例（已存在则复用）
            GameObject homePanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.HomePanelPrefabPath, "HomePanel");
            GameObject gameHudPanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.GameHudPanelPrefabPath, "GameHudPanel");
            GameObject gameOverPanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.GameOverPanelPrefabPath, "GameOverPanel");
            GameObject settingsPanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.SettingsPanelPrefabPath, "SettingsPanel");
            GameObject tutorialPanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.TutorialPanelPrefabPath, "TutorialPanel");
            GameObject revivePanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.RevivePanelPrefabPath, "RevivePanel");
            GameObject dailyRewardPanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.DailyRewardPanelPrefabPath, "DailyRewardPanel");
            GameObject leaderboardPanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.LeaderboardPanelPrefabPath, "LeaderboardPanel");
            GameObject adTestPanel = EnsurePanelInstance(safeAreaRoot, WatermelonPrefabSetup.AdTestPanelPrefabPath, "AdTestPanel");

            // 固定渲染顺序：主面板 → 设置 → 教程 → 复活/每日/排行 → 广告测试
            SetOrder(homePanel, 0);
            SetOrder(gameHudPanel, 1);
            SetOrder(gameOverPanel, 2);
            SetOrder(settingsPanel, 3);
            SetOrder(tutorialPanel, 4);
            SetOrder(revivePanel, 5);
            SetOrder(dailyRewardPanel, 6);
            SetOrder(leaderboardPanel, 7);
            SetOrder(adTestPanel, 8);

            // 初始显示状态：只显示开始面板；其余面板、设置、教程默认隐藏，由 UIManager 在运行时切换
            if (homePanel != null) homePanel.SetActive(true);
            if (gameHudPanel != null) gameHudPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (tutorialPanel != null) tutorialPanel.SetActive(false);
            if (revivePanel != null) revivePanel.SetActive(false);
            if (dailyRewardPanel != null) dailyRewardPanel.SetActive(false);
            if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
            if (adTestPanel != null) adTestPanel.SetActive(false);

            // 7) 回填 UIManager / GameManager 引用
            SetupUiReferences(gameManager, uiManager, homePanel, gameHudPanel, gameOverPanel, settingsPanel, tutorialPanel,
                revivePanel, dailyRewardPanel, leaderboardPanel, adTestPanel);

            // 8) 显式接线：管理器引用、死亡线组件、对象池根节点、粒子/飘分 Prefab
            WireManagers(gameManager, uiManager, canvas);

            // 9) 背景三件套按相机可视范围拟合（修复不同宽高比下边缘露出清屏色）
            EnsureSceneBackgroundFitter(managersObj);

            // 隐藏旧版遗留的 Button 物体
            DisableOldButton(canvas.transform);

            // 标记数据脏并标记场景待保存（不自动保存场景文件）
            EditorUtility.SetDirty(gameManager);
            EditorUtility.SetDirty(uiManager);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Undo.CollapseUndoOperations(group);
            Debug.Log("[WatermelonSceneSetup] 场景设置完成。请在 Inspector 中检查 GameManager 的 fruits 与音频 clips 引用。");
        }

        // 项目自带贴图所在目录（背景图按文件名 GUID 通过 AssetDatabase 加载）
        private const string TextureFolder = "Assets/Texture/";

        // 背景三件套的物体名（BackGround/Botton 为美术命名；死亡线横条沿用了贴图 GUID 命名）
        private const string BackgroundObjectName = "BackGround";
        private const string BottomGroundObjectName = "Botton";
        private const string DeathLineBarObjectName = "ebdc0e91-9eb2-40b6-8211-5061a73bb542";

        /// <summary>确保存在 Canvas：ScreenSpaceOverlay、CanvasScaler 1080x1920 宽度适配、全屏背景；没有则新建。</summary>
        private static Canvas EnsureCanvas()
        {
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("Canvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvasObj.AddComponent<CanvasScaler>();
                canvasObj.AddComponent<GraphicRaycaster>();
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0f;
            }

            EnsureCanvasBackground(canvas);
            return canvas;
        }

        /// <summary>确保 Canvas 最底层有一张铺满全屏的背景图（优先使用项目贴图，找不到则用纯色）。</summary>
        private static void EnsureCanvasBackground(Canvas canvas)
        {
            Transform bgTransform = canvas.transform.Find("CanvasBackground");
            GameObject bgObj;
            if (bgTransform != null)
            {
                bgObj = bgTransform.gameObject;
            }
            else
            {
                bgObj = new GameObject("CanvasBackground", typeof(RectTransform), typeof(Image));
                bgObj.transform.SetParent(canvas.transform, false);
                Undo.RegisterCreatedObjectUndo(bgObj, "Create CanvasBackground");
            }
            bgObj.transform.SetAsFirstSibling();

            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                TextureFolder + "856267d0-6891-4660-a28a-3eb110bf6395.png");
            Image bgImage = bgObj.GetComponent<Image>();
            if (bgSprite != null)
            {
                bgImage.sprite = bgSprite;
                bgImage.color = Color.white;
            }
            else
            {
                bgImage.color = new Color(0.95f, 0.85f, 0.6f);
            }
            bgImage.raycastTarget = false;
        }

        // 场景里没有 EventSystem 时新建（EventSystem + StandaloneInputModule）
        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
            }
        }

        /// <summary>设置主相机正交尺寸 6.5：垂直视野 y∈[-6.5, 6.5]，需与左右边界、死亡线配合。</summary>
        private static void ConfigureCamera()
        {
            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.orthographicSize = 6.5f;
                EditorUtility.SetDirty(camera);
            }
        }

        /// <summary>取/建 Managers 对象，并确保 GameManager 与 5 个辅助管理器组件都挂在上面。</summary>
        private static GameObject EnsureManagers()
        {
            GameManager existingGameManager = Object.FindObjectOfType<GameManager>();
            GameObject managersObj;
            if (existingGameManager != null)
            {
                managersObj = existingGameManager.gameObject;
            }
            else
            {
                managersObj = GameObject.Find("Managers");
                if (managersObj == null)
                {
                    managersObj = new GameObject("Managers");
                    Undo.RegisterCreatedObjectUndo(managersObj, "Create Managers");
                }
                managersObj.AddComponent<GameManager>();
            }

            EnsureComponent<UIManager>(managersObj);
            EnsureComponent<AudioManager>(managersObj);
            EnsureComponent<EffectsManager>(managersObj);
            EnsureComponent<ScorePopupManager>(managersObj);
            EnsureComponent<VibrationManager>(managersObj);
            EnsureComponent<MockAdService>(managersObj);
            EnsureComponent<UnityAdsService>(managersObj);
            return managersObj;
        }

        // 组件不存在则 AddComponent
        private static void EnsureComponent<T>(GameObject obj) where T : MonoBehaviour
        {
            if (obj.GetComponent<T>() == null)
            {
                obj.AddComponent<T>();
            }
        }

        /// <summary>确保 Canvas 下存在 SafeAreaRoot：全屏锚点 + SafeAreaFitter，作为全部面板的父节点。</summary>
        private static RectTransform EnsureSafeAreaRoot(Transform canvasTransform)
        {
            Transform existing = canvasTransform.Find("SafeAreaRoot");
            if (existing == null)
            {
                GameObject obj = new GameObject("SafeAreaRoot", typeof(RectTransform));
                obj.transform.SetParent(canvasTransform, false);
                Undo.RegisterCreatedObjectUndo(obj, "Create SafeAreaRoot");
                existing = obj.transform;
            }

            RectTransform rt = existing.GetComponent<RectTransform>();
            if (rt == null)
            {
                rt = existing.gameObject.AddComponent<RectTransform>();
            }
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;

            if (existing.GetComponent<SafeAreaFitter>() == null)
            {
                existing.gameObject.AddComponent<SafeAreaFitter>();
            }

            // 位于背景图之上、其余 Canvas 直属节点之前
            existing.SetSiblingIndex(1);
            return rt;
        }

        // 清理旧版由脚本内联生成的三块面板（不触碰其它对象）
        private static void RemoveLegacyPanels(Transform canvasTransform)
        {
            for (int i = 0; i < LegacyPanelNames.Length; i++)
            {
                Transform legacy = canvasTransform.Find(LegacyPanelNames[i]);
                if (legacy != null)
                {
                    Undo.DestroyObjectImmediate(legacy.gameObject);
                }
            }
        }

        /// <summary>确保指定面板 Prefab 的实例存在于 parent 下：已是对应 Prefab 实例则复用，否则替换。</summary>
        private static GameObject EnsurePanelInstance(Transform parent, string prefabPath, string instanceName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[WatermelonSceneSetup] 找不到面板 Prefab：{prefabPath}");
                return null;
            }

            Transform existing = parent.Find(instanceName);
            if (existing != null)
            {
                Object source = PrefabUtility.GetCorrespondingObjectFromSource(existing.gameObject);
                if (source == prefab)
                {
                    return existing.gameObject;
                }
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = instanceName;
            Undo.RegisterCreatedObjectUndo(instance, "Create " + instanceName);
            return instance;
        }

        private static void SetOrder(GameObject obj, int index)
        {
            if (obj != null)
            {
                obj.transform.SetSiblingIndex(index);
            }
        }

        /// <summary>回填 UIManager 与 GameManager 的 UI 引用（面板实例内的文本/按钮）。</summary>
        private static void SetupUiReferences(GameManager gameManager, UIManager uiManager,
            GameObject homePanel, GameObject gameHudPanel, GameObject gameOverPanel,
            GameObject settingsPanel, GameObject tutorialPanel,
            GameObject revivePanel, GameObject dailyRewardPanel, GameObject leaderboardPanel,
            GameObject adTestPanel)
        {
            uiManager.startPanel = homePanel;
            uiManager.gamePanel = gameHudPanel;
            uiManager.gameOverPanel = gameOverPanel;

            uiManager.startTitleText = FindComponent<Text>(homePanel, "TitleText");
            uiManager.startHighScoreText = FindComponent<Text>(homePanel, "HighScoreText");
            uiManager.scoreText = FindComponent<Text>(gameHudPanel, "ScoreText");
            uiManager.highScoreText = FindComponent<Text>(gameHudPanel, "HighScoreText");
            uiManager.coinsText = FindComponent<Text>(gameHudPanel, "CoinsText");
            uiManager.nextFruitImage = FindComponent<Image>(gameHudPanel, "NextFruitPreview");
            uiManager.finalScoreText = FindComponent<Text>(gameOverPanel, "FinalScoreText");
            uiManager.runCoinsText = FindComponent<Text>(gameOverPanel, "RunCoinsText");
            uiManager.newRecordText = FindComponent<Text>(gameOverPanel, "NewRecordText");

            uiManager.homeSettingsButton = FindComponent<Button>(homePanel, "SettingsButton");
            uiManager.gameOverSettingsButton = FindComponent<Button>(gameOverPanel, "SettingsButton");
            uiManager.hudSettingsButton = FindComponent<Button>(gameHudPanel, "SettingsButton");
            uiManager.settingsPanel = settingsPanel != null ? settingsPanel.GetComponent<SettingsPanel>() : null;
            uiManager.tutorialPanel = tutorialPanel;
            uiManager.tutorialDismissButton = FindComponent<Button>(tutorialPanel, "DismissButton");
            uiManager.revivePanel = revivePanel != null ? revivePanel.GetComponent<RevivePanel>() : null;
            uiManager.dailyRewardPanel = dailyRewardPanel != null ? dailyRewardPanel.GetComponent<DailyRewardPanel>() : null;
            uiManager.leaderboardPanel = leaderboardPanel != null ? leaderboardPanel.GetComponent<LeaderboardPanel>() : null;
            uiManager.leaderboardRankText = FindComponent<Text>(gameOverPanel, "LeaderboardRankText");

            uiManager.homeDailyRewardButton = FindComponent<Button>(homePanel, "DailyRewardButton");
            uiManager.homeLeaderboardButton = FindComponent<Button>(homePanel, "LeaderboardButton");
            uiManager.homeRateButton = FindComponent<Button>(homePanel, "RateButton");
            uiManager.gameOverShareButton = FindComponent<Button>(gameOverPanel, "ShareButton");
            uiManager.gameOverLeaderboardButton = FindComponent<Button>(gameOverPanel, "GameOverLeaderboardButton");

            gameManager.startButton = FindComponent<Button>(homePanel, "StartButton");
            gameManager.restartButton = FindComponent<Button>(gameOverPanel, "RestartButton");

            if (uiManager.settingsPanel == null)
            {
                Debug.LogError("[WatermelonSceneSetup] SettingsPanel 组件缺失");
            }
            if (uiManager.startHighScoreText == null || uiManager.scoreText == null ||
                uiManager.startTitleText == null || uiManager.finalScoreText == null ||
                uiManager.newRecordText == null || uiManager.nextFruitImage == null ||
                uiManager.highScoreText == null || uiManager.coinsText == null ||
                uiManager.runCoinsText == null)
            {
                Debug.LogError("[WatermelonSceneSetup] 有面板文本/图片引用未找到，请检查面板 Prefab 内的子物体命名");
            }
            if (uiManager.homeSettingsButton == null || uiManager.gameOverSettingsButton == null ||
                uiManager.hudSettingsButton == null || uiManager.tutorialDismissButton == null)
            {
                Debug.LogError("[WatermelonSceneSetup] 设置/教程按钮引用未找到，请检查面板 Prefab 内的子物体命名");
            }
            if (uiManager.revivePanel == null || uiManager.dailyRewardPanel == null || uiManager.leaderboardPanel == null ||
                uiManager.homeDailyRewardButton == null || uiManager.homeLeaderboardButton == null ||
                uiManager.gameOverShareButton == null || uiManager.gameOverLeaderboardButton == null)
            {
                Debug.LogError("[WatermelonSceneSetup] P1 新面板/入口按钮引用未找到，请执行 Watermelon/Setup Assets 后重试");
            }
            if (gameManager.startButton == null || gameManager.restartButton == null)
            {
                Debug.LogError("[WatermelonSceneSetup] 开始/重新开始按钮引用未找到，请检查面板 Prefab 内的子物体命名");
            }

            // —— SettingsPanel ↔ AdTestPanel 跨面板引用（面板是不同 Prefab 实例，只能在场景层接线） ——
            SettingsPanel settings = uiManager.settingsPanel;
            AdTestPanel adTest = adTestPanel != null ? adTestPanel.GetComponent<AdTestPanel>() : null;
            if (settings != null)
            {
                SerializedObject settingsSo = new SerializedObject(settings);
                SetObjectReference(settingsSo, "adTestPanel", adTest);
                settingsSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(settings);
            }
            if (adTest != null)
            {
                SerializedObject adTestSo = new SerializedObject(adTest);
                SetObjectReference(adTestSo, "mockAdService", gameManager.GetComponent<MockAdService>());
                adTestSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(adTest);
            }
            else
            {
                Debug.LogError("[WatermelonSceneSetup] AdTestPanel 组件缺失，请先执行 Watermelon/Setup Assets 生成 AdTestPanel.prefab");
            }
        }

        // 在层级中递归按名字查找组件
        private static T FindComponent<T>(GameObject root, string childName) where T : Component
        {
            if (root == null)
            {
                return null;
            }
            Transform target = FindDeep(root.transform, childName);
            return target != null ? target.GetComponent<T>() : null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        /// <summary>
        /// 为显式接线回填全部引用：
        /// GameManager（管理器/死亡线/水果池根）、EffectsManager（主相机/粒子 Prefab/粒子池根）、
        /// ScorePopupManager（Canvas/飘分 Prefab/飘分池根），并确保 DeathLine 物体真正挂上 DeathLine 组件。
        /// </summary>
        private static void WireManagers(GameManager gameManager, UIManager uiManager, Canvas canvas)
        {
            AudioManager audioManager = gameManager.GetComponent<AudioManager>();
            EffectsManager effectsManager = gameManager.GetComponent<EffectsManager>();
            ScorePopupManager scorePopupManager = gameManager.GetComponent<ScorePopupManager>();
            VibrationManager vibrationManager = gameManager.GetComponent<VibrationManager>();

            // 世界对象池根节点：Pools/FruitPool、Pools/ParticlePool（保持原点/单位变换）
            Transform fruitPoolRoot = EnsurePoolsChild("Pools", "FruitPool");
            Transform particlePoolRoot = EnsurePoolsChild("Pools", "ParticlePool");
            // UI 飘分池根节点：Canvas/PopupPool
            RectTransform popupPoolRoot = EnsureUiPoolRoot(canvas.transform, "PopupPool");
            // 死亡线：DeathLine 物体真正挂上 DeathLine 组件（不再靠运行时 AddComponent）
            DeathLine deathLine = EnsureDeathLineComponent();

            // —— GameManager 序列化引用 ——
            SerializedObject gmSo = new SerializedObject(gameManager);
            SetObjectReference(gmSo, "uiManager", uiManager);
            SetObjectReference(gmSo, "audioManager", audioManager);
            SetObjectReference(gmSo, "effectsManager", effectsManager);
            SetObjectReference(gmSo, "scorePopupManager", scorePopupManager);
            SetObjectReference(gmSo, "vibrationManager", vibrationManager);
            SetObjectReference(gmSo, "deathLine", deathLine);
            SetObjectReference(gmSo, "fruitPoolRoot", fruitPoolRoot);
            SetObjectReference(gmSo, "mockAdService", gameManager.GetComponent<MockAdService>());
            SetObjectReference(gmSo, "unityAdsService", gameManager.GetComponent<UnityAdsService>());
            gmSo.ApplyModifiedProperties();

            // —— EffectsManager：主相机、粒子 Prefab、粒子池根 ——
            GameObject particlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WatermelonPrefabSetup.MergeParticlePrefabPath);
            ParticleSystem particleSystemPrefab = particlePrefab != null ? particlePrefab.GetComponent<ParticleSystem>() : null;
            if (particleSystemPrefab == null)
            {
                Debug.LogError("[WatermelonSceneSetup] 未能加载 MergeParticle.prefab 上的 ParticleSystem，请检查 Watermelon/Setup Assets");
            }

            SerializedObject fxSo = new SerializedObject(effectsManager);
            SetObjectReference(fxSo, "mainCamera", Camera.main);
            SetObjectReference(fxSo, "mergeParticlePrefab", particleSystemPrefab);
            SetObjectReference(fxSo, "particlePoolRoot", particlePoolRoot);
            fxSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(effectsManager);

            // —— ScorePopupManager：飘分 Prefab 的 Text、Canvas、飘分池根 ——
            GameObject popupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WatermelonPrefabSetup.ScorePopupPrefabPath);
            Text popupTextPrefab = popupPrefab != null ? popupPrefab.GetComponent<Text>() : null;
            if (popupTextPrefab == null)
            {
                Debug.LogError("[WatermelonSceneSetup] 未能加载 ScorePopup.prefab 上的 Text，请检查 Watermelon/Setup Assets");
            }

            SerializedObject popupSo = new SerializedObject(scorePopupManager);
            SetObjectReference(popupSo, "scoreTextPrefab", popupTextPrefab);
            SetObjectReference(popupSo, "parentCanvas", canvas);
            SetObjectReference(popupSo, "popupPoolRoot", popupPoolRoot);
            popupSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(scorePopupManager);
        }

        // 通过 SerializedObject 设置私有 [SerializeField] 引用字段
        private static void SetObjectReference(SerializedObject so, string propertyName, Object value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"[WatermelonSceneSetup] 找不到序列化字段：{so.targetObject.GetType().Name}.{propertyName}");
                return;
            }
            property.objectReferenceValue = value;
        }

        // 确保根对象下存在名为 childName 的变换子节点（Pools 根固定在原点、单位缩放）
        private static Transform EnsurePoolsChild(string rootName, string childName)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
            {
                root = new GameObject(rootName);
                Undo.RegisterCreatedObjectUndo(root, "Create " + rootName);
            }
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            Transform child = root.transform.Find(childName);
            if (child == null)
            {
                GameObject childObj = new GameObject(childName);
                childObj.transform.SetParent(root.transform, false);
                Undo.RegisterCreatedObjectUndo(childObj, "Create " + childName);
                child = childObj.transform;
            }
            return child;
        }

        // 确保 Canvas 下存在飘分对象池收纳节点（RectTransform，不参与布局显示）
        private static RectTransform EnsureUiPoolRoot(Transform canvasTransform, string name)
        {
            Transform existing = canvasTransform.Find(name);
            if (existing != null)
            {
                RectTransform existingRt = existing.GetComponent<RectTransform>();
                return existingRt != null ? existingRt : existing.gameObject.AddComponent<RectTransform>();
            }

            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(canvasTransform, false);
            Undo.RegisterCreatedObjectUndo(obj, "Create " + name);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        // 确保 DeathLine 物体存在并真正挂载 DeathLine 组件
        private static DeathLine EnsureDeathLineComponent()
        {
            GameObject deathLineObj = GameObject.Find("DeathLine");
            if (deathLineObj == null)
            {
                deathLineObj = new GameObject("DeathLine");
                deathLineObj.transform.position = new Vector3(0f, 3.5f, 0f);

                BoxCollider2D col = deathLineObj.AddComponent<BoxCollider2D>();
                col.size = new Vector2(7f, 0.2f);
                col.isTrigger = true;

                LineRenderer lr = deathLineObj.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.SetPositions(new[]
                {
                    new Vector3(-3.3f, 0f, 0f),
                    new Vector3(3.3f, 0f, 0f),
                });
                lr.startWidth = 0.05f;
                lr.endWidth = 0.05f;
                lr.startColor = Color.red;
                lr.endColor = Color.red;
                lr.useWorldSpace = false;
                Undo.RegisterCreatedObjectUndo(deathLineObj, "Create DeathLine");
            }

            DeathLine deathLine = deathLineObj.GetComponent<DeathLine>();
            if (deathLine == null)
            {
                deathLine = deathLineObj.AddComponent<DeathLine>();
            }
            EditorUtility.SetDirty(deathLineObj);
            return deathLine;
        }

        /// <summary>
        /// 确保背景三件套挂上 SceneBackgroundFitter 并接好引用。
        /// 相机可视高度恒为 13 世界单位、宽度随屏幕宽高比变化，而 BackGround/Botton/死亡线横条
        /// 原始尺寸均为 7.2×12.8，部分宽高比下四周会露出相机清屏色（深蓝色边）。
        /// </summary>
        private static void EnsureSceneBackgroundFitter(GameObject managersObj)
        {
            SceneBackgroundFitter fitter = managersObj.GetComponent<SceneBackgroundFitter>();
            if (fitter == null)
            {
                fitter = managersObj.AddComponent<SceneBackgroundFitter>();
                Undo.RegisterCreatedObjectUndo(managersObj, "Add SceneBackgroundFitter");
            }

            SpriteRenderer background = FindRootSpriteRenderer(BackgroundObjectName);
            SpriteRenderer bottomGround = FindRootSpriteRenderer(BottomGroundObjectName);
            SpriteRenderer deathLineBar = FindRootSpriteRenderer(DeathLineBarObjectName);
            if (background == null || bottomGround == null || deathLineBar == null)
            {
                Debug.LogWarning("[WatermelonSceneSetup] 背景三件套存在缺失：BackGround=" + (background != null)
                    + ", Botton=" + (bottomGround != null) + ", 死亡线横条=" + (deathLineBar != null)
                    + "，SceneBackgroundFitter 将只拟合存在的部分。");
            }

            SerializedObject so = new SerializedObject(fitter);
            SetObjectReference(so, "background", background);
            SetObjectReference(so, "bottomGround", bottomGround);
            SetObjectReference(so, "deathLineBar", deathLineBar);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fitter);
        }

        // 按名字在场景根层查找 SpriteRenderer（背景三件套都是根物体）
        private static SpriteRenderer FindRootSpriteRenderer(string objectName)
        {
            GameObject obj = GameObject.Find(objectName);
            return obj != null ? obj.GetComponent<SpriteRenderer>() : null;
        }

        // 若场景中残留旧按钮“Button”，将其隐藏（不删除）
        private static void DisableOldButton(Transform canvas)
        {
            Transform oldButton = canvas.Find("Button");
            if (oldButton != null)
            {
                GameObject buttonObj = oldButton.gameObject;
                buttonObj.SetActive(false);
                EditorUtility.SetDirty(buttonObj);
            }
        }
    }
}
#endif
