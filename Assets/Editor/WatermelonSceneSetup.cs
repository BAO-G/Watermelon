// ============================================================
// WatermelonSceneSetup.cs —— 编辑器一键搭场景工具（仅编辑器）
// 入口：菜单 Watermelon/Setup Scene；整个过程包在 Undo 组内，可一次撤销。
// 流程：EnsureCanvas（含背景图）→ EnsureEventSystem → ConfigureCamera → EnsureManagers（挂 6 个管理器组件）
//       → EnsurePanel ×3 → SetupStartPanel / SetupGamePanel / SetupGameOverPanel（重建子物体并回填引用）
//       → WireManagers（管理器引用/死亡线组件/对象池根节点/飘分与粒子 Prefab 引用）
//       → DisableOldButton → SetDirty + 标记场景待保存。
// 说明：会先调用 WatermelonPrefabSetup.EnsureAllAssets() 补齐 MergeParticle/ScorePopup Prefab。
// 注意：本工具不会赋值 GameManager.fruits、ftuirTransform、音频 clips（这些需在 Inspector 手工配置）。
// ============================================================
#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace WatermelonEditor
{
    /// <summary>编辑器一键搭建/修复 SampleScene 的 UI 层级与引用绑定。</summary>
    public static class WatermelonSceneSetup
    {
        // 三个主面板在 Canvas 下的固定命名，用于查找与复用
        private const string StartPanelName = "StartPanel";
        private const string GamePanelName = "GamePanel";
        private const string GameOverPanelName = "GameOverPanel";

        // 菜单入口：整个流程在一个 Undo 组内完成
        [MenuItem("Watermelon/Setup Scene", false, 0)]
        public static void SetupScene()
        {
            Undo.SetCurrentGroupName("Setup Watermelon Scene");
            int group = Undo.GetCurrentGroup();

            // 1) 确保 Canvas（ScreenSpaceOverlay + 1080x1920 缩放）与全屏背景
            Canvas canvas = EnsureCanvas();
            // 2) 确保 EventSystem（UI 点击必需）
            EnsureEventSystem();
            // 3) 相机 orthographicSize 固定为 6.5
            ConfigureCamera();
            // 确保 P0-2 所需素材 Prefab（粒子/飘分）存在
            WatermelonPrefabSetup.EnsureAllAssets();

            // 4) 取/建 Managers 对象并补齐全部管理器组件
            GameObject managersObj = EnsureManagers();
            // 取同一对象上的 GameManager 与 UIManager
            GameManager gameManager = managersObj.GetComponent<GameManager>();
            UIManager uiManager = managersObj.GetComponent<UIManager>();

            // 5) 确保三个面板存在
            GameObject startPanel = EnsurePanel(canvas.transform, StartPanelName);
            GameObject gamePanel = EnsurePanel(canvas.transform, GamePanelName);
            GameObject gameOverPanel = EnsurePanel(canvas.transform, GameOverPanelName);

            // 6) 重建每个面板的子物体并回填按钮/文本引用
            SetupStartPanel(startPanel, gameManager, uiManager);
            SetupGamePanel(gamePanel, uiManager);
            SetupGameOverPanel(gameOverPanel, gameManager, uiManager);

            // 7) 回填 UIManager 的面板引用
            uiManager.startPanel = startPanel;
            uiManager.gamePanel = gamePanel;
            uiManager.gameOverPanel = gameOverPanel;

            // 8) 显式接线：管理器引用、死亡线组件、对象池根节点、粒子/飘分 Prefab
            WireManagers(gameManager, uiManager, canvas);

            // 隐藏旧版遗留的 Canvas/Button 物体
            DisableOldButton(canvas.transform);

            // 标记对象数据脏并标记场景待保存（不自动保存场景文件）
            EditorUtility.SetDirty(gameManager);
            EditorUtility.SetDirty(uiManager);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Undo.CollapseUndoOperations(group);
            Debug.Log("[WatermelonSceneSetup] 场景设置完成。请在 Inspector 中检查 GameManager 的 fruits 与音频 clips 引用。");
        }

        // 项目自带贴图所在目录（按文件名 GUID 通过 AssetDatabase 加载）
        private const string TextureFolder = "Assets/Texture/";

        /// <summary>确保存在 Canvas：ScreenSpaceOverlay、CanvasScaler 缩放模式 1080x1920 宽度适配；没有则新建。</summary>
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
            // 竖屏基准分辨率与缩放模式：ScaleWithScreenSize + 按宽度匹配
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0f;
            }

            // 添加游戏背景（黄色背景图）
            EnsureCanvasBackground(canvas);

            return canvas;
        }

        /// <summary>确保 Canvas 下有一张铺满全屏的背景图（优先使用项目贴图，找不到则用纯色）。</summary>
        private static void EnsureCanvasBackground(Canvas canvas)
        {
            // 已有 CanvasBackground 则复用
            Transform bgTransform = canvas.transform.Find("CanvasBackground");
            GameObject bgObj;

            if (bgTransform != null)
            {
                // 没有则新建并放到第一个子节点（最底层）
                bgObj = bgTransform.gameObject;
            }
            else
            {
                bgObj = new GameObject("CanvasBackground", typeof(RectTransform), typeof(Image));
                bgObj.transform.SetParent(canvas.transform, false);
                bgObj.transform.SetAsFirstSibling();
            }

            // 四边铺满（锚点拉伸到全屏）
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            // 背景贴图 856267d0-....png；缺失时颜色退回暖黄色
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
                // orthographicSize 设为 6.5，确保完整显示游戏区域
                // 可视范围: 垂直 y=-6.5 到 y=6.5，水平宽度随屏幕比例自适应
                // 配合 GameManager 的 leftBound(-3.3) / rightBound(3.3) 和墙壁碰撞体使用
                camera.orthographicSize = 6.5f;
                EditorUtility.SetDirty(camera);
            }
        }

        /// <summary>取/建 Managers 对象，并确保 GameManager 与 5 个辅助管理器组件都挂在上面。</summary>
        private static GameObject EnsureManagers()
        {
            // 优先复用已有 GameManager 所在物体
            GameManager existingGameManager = Object.FindObjectOfType<GameManager>();
            GameObject managersObj;

            if (existingGameManager != null)
            {
                managersObj = existingGameManager.gameObject;
            }
            else
            // 否则查找名为 Managers 的物体，不存在则新建并挂 GameManager
            {
                managersObj = GameObject.Find("Managers");
                if (managersObj == null)
                {
                    managersObj = new GameObject("Managers");
                    Undo.RegisterCreatedObjectUndo(managersObj, "Create Managers");
                }
                managersObj.AddComponent<GameManager>();
            }

            // 补齐其余管理器组件（运行时 EnsureManagers 不会补 UIManager，所以这里必须加）
            EnsureComponent<UIManager>(managersObj);
            EnsureComponent<AudioManager>(managersObj);
            EnsureComponent<EffectsManager>(managersObj);
            EnsureComponent<ScorePopupManager>(managersObj);
            EnsureComponent<VibrationManager>(managersObj);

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

        /// <summary>
        /// 为 P0-2 的显式接线回填全部引用：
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

            // 死亡线：场景 DeathLine 物体必须真正挂上 DeathLine 组件（此前靠运行时 AddComponent）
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

        // 确保 DeathLine 物体存在并真正挂载 DeathLine 组件（不再依赖运行时 AddComponent）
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

        /// <summary>确保 Canvas 下有指定名称的全屏面板（三面板共用）：RectTransform 拉伸 + 半透明黑色 Image。</summary>
        private static GameObject EnsurePanel(Transform parent, string name)
        {
            // 已存在同名子物体则直接复用
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing.gameObject;
            }

            // 新建全屏 RectTransform + 半透明黑遮罩 Image
            GameObject panel = new GameObject(name, typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // 默认半透明黑底（SetupGamePanel 会把 GamePanel 的背景改成全透明）
            Image image = panel.AddComponent<Image>();
            image.color = new Color(0, 0, 0, 0.75f);

            Undo.RegisterCreatedObjectUndo(panel, "Create Panel " + name);
            return panel;
        }

        /// <summary>重建开始面板：西瓜图标、标题、最高分文本、开始按钮，并绑定 StartGame。</summary>
        private static void SetupStartPanel(GameObject panel, GameManager gameManager, UIManager uiManager)
        {
            // 先清空旧子物体再重建（菜单可重复执行）
            ClearChildren(panel.transform);

            // 完整西瓜图标（装饰）
            Sprite watermelonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                TextureFolder + "5035266c-8df3-4236-8d82-a375e97a0d9c.png");
            if (watermelonSprite != null)
            {
                GameObject iconObj = new GameObject("WatermelonIcon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(panel.transform, false);
                Image iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = watermelonSprite;
                iconImage.preserveAspect = true;
                RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchoredPosition = new Vector2(0, 520);
                iconRt.sizeDelta = new Vector2(180, 180);
            }

            // 标题 / 最高分 / 开始按钮
            Text title = CreateText(panel.transform, "TitleText", "合成大西瓜", 96);
            title.rectTransform.anchoredPosition = new Vector2(0, 380);
            title.rectTransform.sizeDelta = new Vector2(600, 140);

            Text highScore = CreateText(panel.transform, "HighScoreText", "最高分: 0", 48);
            highScore.rectTransform.anchoredPosition = new Vector2(0, 200);
            highScore.rectTransform.sizeDelta = new Vector2(500, 80);

            Button startButton = CreateButton(panel.transform, "StartButton", "开始游戏");
            startButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);

            // ★ 修复：不再使用 preserveAspect 的圆形 sprite 作为按钮背景
            // preserveAspect 会导致正方形/圆形图在矩形按钮中缩小时遮挡文字
            // 改为纯色填充背景，文字清晰可见
            // 按钮背景使用九宫格贴图（Sliced、不保持比例，避免圆形图裁切文字）
            Sprite buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                TextureFolder + "a7de1099-ffab-450b-8db5-54b51514fd54.png");
            if (buttonSprite != null)
            {
                Image btnImage = startButton.GetComponent<Image>();
                btnImage.sprite = buttonSprite;
                btnImage.type = Image.Type.Sliced;
                btnImage.preserveAspect = false;  // 拉伸填充，不保留原始比例
            }

            // 绑定开始按钮 → GameManager.StartGame
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(gameManager.StartGame);

            // 回填引用：GameManager.startButton 与 UIManager 的首页文本（标题 + 最高分）
            gameManager.startButton = startButton;
            uiManager.startTitleText = title;
            uiManager.startHighScoreText = highScore;
        }

        /// <summary>重建对局面板：左上当前分数、右上最高分、“下一个”标签与预览图；GamePanel 背景透明。</summary>
        private static void SetupGamePanel(GameObject panel, UIManager uiManager)
        {
            // 清空重建，并把背景改为全透明，避免遮挡游戏区
            ClearChildren(panel.transform);

            Image bg = panel.GetComponent<Image>();
            bg.color = new Color(0, 0, 0, 0);

            // 左上角：当前分数（锚点/轴心左上）
            Text score = CreateText(panel.transform, "ScoreText", "0", 72);
            score.rectTransform.anchorMin = new Vector2(0, 1);
            score.rectTransform.anchorMax = new Vector2(0, 1);
            score.rectTransform.pivot = new Vector2(0, 1);
            score.rectTransform.anchoredPosition = new Vector2(50, -50);
            score.rectTransform.sizeDelta = new Vector2(400, 100);

            // 右上角：最高分（锚点/轴心右上）
            Text highScore = CreateText(panel.transform, "HighScoreText", "最高分: 0", 48);
            highScore.rectTransform.anchorMin = new Vector2(1, 1);
            highScore.rectTransform.anchorMax = new Vector2(1, 1);
            highScore.rectTransform.pivot = new Vector2(1, 1);
            highScore.rectTransform.anchoredPosition = new Vector2(-50, -50);
            highScore.rectTransform.sizeDelta = new Vector2(400, 80);

            // 右上“下一个”标签
            Text previewLabel = CreateText(panel.transform, "NextLabel", "下一个", 36);
            previewLabel.rectTransform.anchorMin = new Vector2(1, 1);
            previewLabel.rectTransform.anchorMax = new Vector2(1, 1);
            previewLabel.rectTransform.pivot = new Vector2(1, 1);
            previewLabel.rectTransform.anchoredPosition = new Vector2(-50, -140);
            previewLabel.rectTransform.sizeDelta = new Vector2(150, 50);

            // 下一个水果预览图（锚点右上，由 UIManager.UpdateNextFruitPreview 动态换图）
            GameObject previewObj = new GameObject("NextFruitPreview", typeof(RectTransform), typeof(Image));
            previewObj.transform.SetParent(panel.transform, false);
            RectTransform previewRt = previewObj.GetComponent<RectTransform>();
            previewRt.anchorMin = new Vector2(1, 1);
            previewRt.anchorMax = new Vector2(1, 1);
            previewRt.pivot = new Vector2(1, 1);
            previewRt.anchoredPosition = new Vector2(-50, -200);
            previewRt.sizeDelta = new Vector2(120, 120);
            Image previewImage = previewObj.GetComponent<Image>();
            previewImage.preserveAspect = true;

            // 回填 UIManager 引用
            uiManager.scoreText = score;
            uiManager.highScoreText = highScore;
            uiManager.nextFruitImage = previewImage;
        }

        /// <summary>重建结算面板：标题、最终分数、“新纪录!”提示、重新开始按钮，并绑定 RestartGame。</summary>
        private static void SetupGameOverPanel(GameObject panel, GameManager gameManager, UIManager uiManager)
        {
            ClearChildren(panel.transform);

            // 标题“游戏结束”
            Text title = CreateText(panel.transform, "TitleText", "游戏结束", 84);
            title.rectTransform.anchoredPosition = new Vector2(0, 300);
            title.rectTransform.sizeDelta = new Vector2(500, 120);

            // 最终分数文本（运行时由 UIManager 填充）
            Text finalScore = CreateText(panel.transform, "FinalScoreText", "最终分数: 0", 60);
            finalScore.rectTransform.anchoredPosition = new Vector2(0, 100);
            finalScore.rectTransform.sizeDelta = new Vector2(600, 100);

            // “新纪录!” 文本：默认隐藏、黄色，由 UIManager 按条件显示
            Text newRecord = CreateText(panel.transform, "NewRecordText", "新纪录!", 60);
            newRecord.rectTransform.anchoredPosition = new Vector2(0, -50);
            newRecord.rectTransform.sizeDelta = new Vector2(400, 100);
            newRecord.color = Color.yellow;
            newRecord.gameObject.SetActive(false);

            // 重新开始按钮 → GameManager.RestartGame
            Button restartButton = CreateButton(panel.transform, "RestartButton", "重新开始");
            restartButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -250);
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(gameManager.RestartGame);

            // 回填 GameManager / UIManager 引用
            gameManager.restartButton = restartButton;
            uiManager.finalScoreText = finalScore;
            uiManager.newRecordText = newRecord;
        }

        /// <summary>创建居中锚点的 UGUI Text（内置 LegacyRuntime 字体、白色、带阴影、允许溢出）。</summary>
        private static Text CreateText(Transform parent, string name, string content, int fontSize)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();

            // 显式设置锚点/轴心为中心，保证 anchoredPosition 语义一致
            // ★ 关键修复：必须显式设置锚点和轴心，否则 anchoredPosition 和 sizeDelta 行为异常
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            // 使用 Unity 内置字体，避免额外字体资源依赖
            Text text = obj.GetComponent<Text>();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 防止文字在不同分辨率和容器尺寸下被截断
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            Shadow shadow = obj.GetComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.5f);
            shadow.effectDistance = new Vector2(2, -2);

            return text;
        }

        /// <summary>创建标准按钮：300x120、粉色底图、居中文字，并附带 UIButtonAnimator 交互动画。</summary>
        private static Button CreateButton(Transform parent, string name, string label)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300, 120);

            // 锚点/轴心居中
            // ★ 关键修复：设置锚点和轴心，确保位置计算正确
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            Image image = obj.GetComponent<Image>();
            image.color = new Color(1, 0.5f, 0.6f);

            // 子文本四边拉伸铺满按钮
            Text text = CreateText(obj.transform, "Text", label, 48);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;

            // 添加按钮交互动画组件
            UIButtonAnimator btnAnim = obj.AddComponent<UIButtonAnimator>();

            return obj.GetComponent<Button>();
        }

        // 逆序销毁全部子物体（Undo 可撤销）
        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(parent.GetChild(i).gameObject);
            }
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
