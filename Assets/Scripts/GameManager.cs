// ============================================================
// GameManager.cs —— 游戏总控（单例）
// 职责：状态机（Ready/InProgress/GameOver）、水果生成调度、合并结算、分数与最高分、死亡判定入口。
// 场景：挂在场景对象 "GameManager" 上（同一对象还挂着 UIManager、AudioManager、EffectsManager、
//       ScorePopupManager、VibrationManager）。
// 核心循环：
//   Start() → Ready，显示开始面板
//   点击开始 → StartGame() → InProgress，DoSpawn() 在 ftuirTransform 处生成可拖拽水果
//   Fruit 松手 → Release() 下落；碰地板或任意水果 → OnCurrentFruitCollided() → 立即生成下一个
//   两个同级水果碰撞 → Fruit.OnCollisionEnter2D → CombineNewFruit() 在中点生成高一级水果、加分、播特效
//   水果停留在死亡线超过 deathLineStayDuration 秒 → DeathLine → GameOver() → 结算面板
//   点击重新开始 → RestartGame() → 清空全部水果回到 Ready（回开始面板，不会直接开局）
// 存档：由 SaveService 统一管理（PlayerPrefs 键 Watermelon.Profile.v1；旧键 WatermelonHighScore 仅首次迁移时读取）。
// 现状（P0 进行中，后续 P0-2 处理）：EnsureDeathLine()/EnsureManagers() 仍在运行期补建；
//   生成/清除水果仍用 Instantiate/Destroy；场景里 uiManager 仍为空、走 FindObjectOfType 兜底。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Watermelon.Data;

/// <summary>游戏主状态：Ready=首页待机，InProgress=对局中，GameOver=结算。</summary>
public enum GameState
{
    Ready,
    InProgress,
    GameOver
}

/// <summary>游戏总控：状态机、生成调度、合并结算、分数与最高分；全局单例。</summary>
public class GameManager : MonoBehaviour
{
    // 全局单例（Fruit / DeathLine 等通过它回调）
    public static GameManager Instance { get; private set; }

    // 6 个等级的水果 Prefab（数组索引 = FruitType 枚举值），Inspector 赋值
    [Header("水果 Prefab")]
    [SerializeField] private Fruit[] fruits;

    // 当前待释放水果的出生点（场景对象 FtuirTransform）
    [Header("生成参数")]
    [Tooltip("水果生成位置")]
    public Transform ftuirTransform;
    // 释放后到自动生成下一个水果的延迟（秒）
    [SerializeField] private float spawnDelay = 0.6f;
    // 随机生成的水果索引上限：Random.Range(0, min(maxSpawnableIndex, fruits.Length))
    [SerializeField] private int maxSpawnableIndex = 3;

    // 水果拖拽/掉落的水平边界（x 轴）
    [Header("边界设置")]
    [SerializeField] private float leftBound = -3.3f;
    [SerializeField] private float rightBound = 3.3f;

    // 死亡线高度（y）与水果停留容忍时长（秒）
    [Header("死亡线")]
    [SerializeField] private float deathLineY = 2.5f;
    [SerializeField] private float deathLineStayDuration = 2f;

    // UI 引用：uiManager 在场景中为 null，Start 中用 FindObjectOfType 兜底；按钮事件在 Start 中绑定
    [Header("UI 设置（可选，未赋值则自动查找）")]
    public Button startButton;
    public Button restartButton;
    public UIManager uiManager;

    // 对外只读的状态与数据
    public GameState CurrentState { get; private set; } = GameState.Ready;
    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }
    public int NextFruitIndex { get; private set; }

    public float LeftBound => leftBound;
    public float RightBound => rightBound;
    public float DeathLineY => deathLineY;
    public float DeathLineStayDuration => deathLineStayDuration;
    public bool IsGameOver => CurrentState == GameState.GameOver;
    public bool IsPlaying => CurrentState == GameState.InProgress;

    // 玩家当前正在拖拽/等待释放的水果；为 null 表示“没有待释放水果”，是生成调度的核心条件
    private Fruit currentFruit;
    public Fruit CurrentFruit => currentFruit;  // 只读属性，供外部判断当前水果引用
    // 延迟生成协程句柄：保证同一时间只有一个生成计时
    private Coroutine spawnCoroutine;
    // 存档服务：负责最高分与设置项的持久化（旧 PlayerPrefs["WatermelonHighScore"] 由 SaveService 首次迁移）
    public SaveService Save { get; private set; }

    // 单例赋值；创建并加载存档（必须在读取 HighScore 之前完成）
    private void Awake()
    {
        Instance = this;
        Save = new SaveService(new PlayerPrefsSaveStorage());
        Save.OnProfileChanged += HandleProfileChanged;
        Save.Load();
    }

    // Start：校验配置 → 补建 DeathLine/管理器 → 读最高分 → 准备下一个水果并显示首页 → 绑定按钮
    private void Start()
    {
        if (fruits == null || fruits.Length == 0)
        {
            Debug.LogError("[GameManager] fruits 数组为空，请在 Inspector 中赋值水果 Prefab");
            return;
        }

        if (ftuirTransform == null)
        {
            Debug.LogError("[GameManager] ftuirTransform 未赋值，请在 Inspector 中赋值生成位置");
            return;
        }

        // 兜底查找场景中的 UIManager
        if (uiManager == null)
        {
            uiManager = FindObjectOfType<UIManager>();
        }

        // 场景没有 DeathLine 时按 deathLineY 自动创建
        EnsureDeathLine();
        // 兜底：为缺失的 AudioManager/EffectsManager/ScorePopupManager/VibrationManager 动态建对象
        EnsureManagers();

        // 最高分来自 SaveService（Awake 已加载并完成旧键迁移）；并把三个开关应用到音频/震动
        HighScore = Save.Profile.highScore;
        ApplyProfileSettings(Save.Profile);
        PrepareNextFruit();
        ShowStartState();

        // 绑定开始/重新开始按钮：先移除旧监听再添加，避免重复绑定
        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(StartGame);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(RestartGame);
        }
    }

    // 销毁时解绑按钮监听
    private void OnDestroy()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartGame);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartGame);
        }

        if (Save != null)
        {
            Save.OnProfileChanged -= HandleProfileChanged;
        }
    }

    // 存档变化统一入口：同步最高分缓存，并把设置开关应用到音频/震动
    private void HandleProfileChanged(PlayerProfile profile)
    {
        HighScore = profile.highScore;
        ApplyProfileSettings(profile);
    }

    // 把存档中的音效/音乐/震动开关应用到对应管理器（管理器缺失时忽略）
    private void ApplyProfileSettings(PlayerProfile profile)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSoundEnabled(profile.soundOn);
            AudioManager.Instance.SetMusicEnabled(profile.musicOn);
        }

        VibrationManager.Instance?.SetEnabled(profile.hapticsOn);
    }

    /// <summary>点击“开始游戏”：Ready → InProgress，重置本局分数并立即生成第一个水果。</summary>
    public void StartGame()
    {
        // 只有 Ready 状态才允许开始
        if (CurrentState != GameState.Ready)
        {
            return;
        }

        // 进入对局并重置本局数据
        CurrentState = GameState.InProgress;
        CurrentScore = 0;
        currentFruit = null;
        StopSpawnCoroutine();

        // 刷新分数 UI 并切到 GamePanel
        UpdateUI();
        uiManager?.ShowGamePanel();

        // 立即生成第一个可拖拽水果
        SpawnNextFruit();
    }

    /// <summary>点击“重新开始”：清场 → 回到 Ready → 重新抽取预览 → 显示开始面板（不直接开局）。</summary>
    public void RestartGame()
    {
        // 清空场上所有水果（当前为全场景 FindObjectsOfType，P0 计划改为登记表/对象池）
        ClearAllFruits();
        // 重置状态、分数、当前水果引用与生成协程，再抽下一个水果并回到首页
        CurrentState = GameState.Ready;
        CurrentScore = 0;
        currentFruit = null;
        StopSpawnCoroutine();
        PrepareNextFruit();
        ShowStartState();
    }

    /// <summary>销毁场景中全部水果（全场景扫描）。</summary>
    private void ClearAllFruits()
    {
        Fruit[] allFruits = FindObjectsOfType<Fruit>();
        foreach (Fruit fruit in allFruits)
        {
            if (fruit != null)
            {
                Destroy(fruit.gameObject);
            }
        }
    }

    /// <summary>抽取“下一个水果”索引（只在前 maxSpawnableIndex 个里随机），并通知 UI 更新预览。</summary>
    private void PrepareNextFruit()
    {
        // 防止 maxSpawnableIndex 超过 fruits 实际长度
        int maxIndex = Mathf.Min(maxSpawnableIndex, fruits.Length);
        if (maxIndex <= 0)
        {
            Debug.LogError("[GameManager] 无可生成水果：fruits 数组为空或 maxSpawnableIndex <= 0");
            return;
        }
        NextFruitIndex = UnityEngine.Random.Range(0, maxIndex);
        uiManager?.UpdateNextFruitPreview(fruits[NextFruitIndex]);
    }

    /// <summary>
    /// 立即生成下一个水果（由 StartGame 或安全网直接调用，不经过延迟）
    /// </summary>
    public void SpawnNextFruit()
    {
        // 只有对局中才允许生成
        if (CurrentState != GameState.InProgress)
            return;

        // 清除任何待处理的调度协程
        StopSpawnCoroutine();

        // 若 currentFruit 引用仍有效（上一个水果尚未释放/落地），直接返回
        // 检查 currentFruit 引用是否有效
        if (currentFruit != null)
        {
            if (currentFruit.gameObject == null)
                currentFruit = null;
            else
                return; // 当前水果仍有效，不能生成
        }

        DoSpawn();
    }

    /// <summary>
    /// 调度延迟生成（由 OnFruitLanded 或 CombineNewFruit 调用）
    /// 使用协程替代 Invoke，失败时自动重试，不会死锁
    /// </summary>
    private void ScheduleSpawn()
    {
    // 非对局中不调度
        if (CurrentState != GameState.InProgress)
            return;

        // 已有调度协程则不重复启动
        // 如果已有协程在等待，不重复创建
        if (spawnCoroutine != null)
            return;

        spawnCoroutine = StartCoroutine(SpawnAfterDelayRoutine());
    }

    /// <summary>
    /// 延迟生成协程：等待 spawnDelay 后持续轮询直到可以生成
    /// 相比 Invoke 的优势：
    ///   - 不会因 GameObject inactive 而静默丢失
    ///   - currentFruit 仍有效时自动重试，不会死锁
    ///   - 不需要 isWaitingToSpawn 标志位
    /// </summary>
    private System.Collections.IEnumerator SpawnAfterDelayRoutine()
    {
        // 先硬等 spawnDelay（给玩家反应时间）
        yield return new WaitForSeconds(spawnDelay);

        // 等待直到可以生成（或游戏结束）
        // 轮询：只要还在对局中，就等到 currentFruit 为空再生成
        while (CurrentState == GameState.InProgress)
        {
            // 对象被销毁但引用未清空时，视作 null
            // 清除已被销毁但引用未清的水果
            if (currentFruit != null && currentFruit.gameObject == null)
                currentFruit = null;

            if (currentFruit == null)
            {
                DoSpawn();
                break;
            }

            // 当前水果仍有效（被拖拽/未落地），0.1 秒后重试
            // 当前水果仍有效，等待后重试
            yield return new WaitForSeconds(0.1f);
        }

        // 协程自然结束，清空句柄
        spawnCoroutine = null;
    }

    /// <summary>
    /// 停止当前的生成协程
    /// </summary>
    private void StopSpawnCoroutine()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    /// <summary>
    /// 实际执行水果实例化（从 SpawnNextFruit 或协程调用）
    /// </summary>
    private void DoSpawn()
    {
        // 先取本轮索引，并立即抽取下一轮（UI 预览随之更新）
        int index = NextFruitIndex;
        PrepareNextFruit();

        // 在出生点实例化并设为“当前可拖拽水果”
        Fruit prefab = fruits[index];
        Vector3 spawnPos = ftuirTransform.position;
        currentFruit = Instantiate(prefab, spawnPos, Quaternion.identity);
        currentFruit.SetupAsCurrent();
    }

    // 空实现：生成调度已改由碰撞/落地事件驱动，保留此回调仅为兼容调用点
    public void OnCurrentFruitReleased()
    {
        // 不再承担生成调度职责；生成由 OnFruitLanded / OnCurrentFruitCollided / CombineNewFruit 统一触发
    }

    /// <summary>
    /// 当前水果发生碰撞时立即触发（无论碰撞对象是水果还是地板）。
    /// 直接生成下一个水果，无需等待落地检测或延迟。
    /// 使用实例引用比较确保只有玩家刚释放的水果才触发，防止重复调用。
    /// </summary>
    public void OnCurrentFruitCollided()
    {
        // 非对局中忽略
        if (CurrentState != GameState.InProgress) return;

        // 清空引用、停掉延迟调度，然后立即生成
        currentFruit = null;
        StopSpawnCoroutine();
        SpawnNextFruit();
    }

    // 水果落地回调：若落地的是当前水果则清引用，然后延迟生成下一个（合并产生的水果落地也走这里）
    public void OnFruitLanded(Fruit fruit)
    {
        // 非对局中忽略
        if (CurrentState != GameState.InProgress)
            return;

        // 防御空引用
        if (fruit == null || fruit.gameObject == null)
            return;

        // 落地的是当前水果 → 清空当前水果引用
        if (fruit == currentFruit)
            currentFruit = null;

        // 按 spawnDelay 延迟生成下一个
        ScheduleSpawn();
    }

    /// <summary>合并核心：在中点生成高一级水果，结算分数并触发音效/粒子/震动/飘分，同时维护生成调度。</summary>
    public Fruit CombineNewFruit(FruitType fruitType, Vector2 currentPos, Vector2 collisionPos, Fruit destroyedFruit = null, Fruit otherDestroyedFruit = null)
    {
        // 结算状态不再合成
        if (CurrentState == GameState.GameOver)
        {
            return null;
        }

        // 目标等级 = 当前类型 + 1；已是最高级则返回 null（注意：调用方 Fruit 已销毁双方自身）
        int index = (int)fruitType + 1;
        if (index >= fruits.Length)
        {
            return null;
        }

        // 若被销毁的两个水果中包含 currentFruit → 立即生成下一个；否则走延迟调度
        // 两个被销毁的水果中任意一个是当前玩家控制的水果，则清除引用并立即生成
        bool currentFruitDestroyed = (destroyedFruit != null && destroyedFruit == currentFruit) ||
                                     (otherDestroyedFruit != null && otherDestroyedFruit == currentFruit);

        if (currentFruitDestroyed)
        {
            // 当前水果合并销毁 → 立即生成下一个，不用等待
            OnCurrentFruitCollided();
        }
        else
        {
            // 非当前水果合并 → 仍使用延迟调度，确保生成队列不中断
            ScheduleSpawn();
        }

        // 新水果放在两个水果连线的中点
        Vector2 centerPos = (currentPos + collisionPos) * 0.5f;
        // 生成高一级水果：先播放入场动画，再按“合并产物”初始化物理与状态
        Fruit newFruit = Instantiate(fruits[index], centerPos, Quaternion.identity);
        newFruit.PlaySpawnAnimation();
        newFruit.SetupAsMerged();

        // 计分：(等级+1)*10（Fruit1 合并得 20，Fruit2 得 30，依此类推）
        int score = GetMergeScore(fruitType);
        AddScore(score);

        // 表现层反馈：音效、粒子+震屏、震动、飘分（各管理器判空安全）
        AudioManager.Instance?.PlayMergeSound();
        EffectsManager.Instance?.PlayMergeEffect(centerPos, (int)fruitType);
        VibrationManager.Instance?.VibrateMerge();
        ScorePopupManager.Instance?.Show(centerPos, score);

        return newFruit;
    }

    // 合并得分公式：((int)fruitType + 1) * 10
    private int GetMergeScore(FruitType fruitType)
    {
        return ((int)fruitType + 1) * 10;
    }

    // 加分；若刷新历史最高分则由 SaveService 立即持久化（并触发 HandleProfileChanged），随后刷新 UI
    private void AddScore(int score)
    {
        CurrentScore += score;
        if (Save.SetHighScoreIfGreater(CurrentScore))
        {
            HighScore = Save.Profile.highScore;
        }
        UpdateUI();
    }

    // 把当前分数与最高分同步给 UIManager
    private void UpdateUI()
    {
        uiManager?.UpdateScore(CurrentScore, HighScore);
    }

    /// <summary>结束对局：置 GameOver、停止生成协程、弹出结算面板并播放结束反馈。</summary>
    public void GameOver()
    {
        if (CurrentState == GameState.GameOver)
        // 防止重复触发（死亡线每帧都会调用 GameOver，这里拦截）
        {
            return;
        }

        // 先切到结算状态，停止生成调度
        CurrentState = GameState.GameOver;
        StopSpawnCoroutine();
        // 结算面板根据 finalScore >= highScore 判断是否高亮“新纪录”
        uiManager?.ShowGameOverPanel(CurrentScore, HighScore);
        // 结束音效与震动（无资源/未开开关时静默）
        AudioManager.Instance?.PlayGameOverSound();
        VibrationManager.Instance?.VibrateGameOver();
    }

    // 显示开始面板并刷新首页最高分
    private void ShowStartState()
    {
        uiManager?.ShowStartPanel(HighScore);
    }

    // 安全网：若对局中既没有当前水果也没有待执行的生成协程（事件链疑似断开），重新调度生成
    private void Update()
    {
        // 安全网：如果游戏进行中但既没有当前水果也没有待运行的协程，
        // 说明事件链可能断开了，由轮询兜底（防御性编程）
        if (CurrentState == GameState.InProgress && currentFruit == null && spawnCoroutine == null)
        {
            ScheduleSpawn();
        }
    }

    /// <summary>确保存在死亡线：优先复用已有 DeathLine；否则创建带触发器+LineRenderer 的物体并挂上 DeathLine。</summary>
    private void EnsureDeathLine()
    {
        // 场景中已有 DeathLine 组件则直接返回
        DeathLine existing = FindObjectOfType<DeathLine>();
        if (existing != null)
        {
            return;
        }

        // 尝试复用名为 DeathLine 的物体；不存在则新建并放到 (0, deathLineY, 0)
        GameObject deathLineObj = GameObject.Find("DeathLine");
        if (deathLineObj == null)
        {
            deathLineObj = new GameObject("DeathLine");
            deathLineObj.transform.position = new Vector3(0, deathLineY, 0);

            // 触发器宽度覆盖左右边界，高 0.2
            BoxCollider2D col = deathLineObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(rightBound - leftBound + 1f, 0.2f);
            col.isTrigger = true;

            LineRenderer lr = deathLineObj.AddComponent<LineRenderer>();
            // 红色 2 点线段，本地空间从 leftBound 画到 rightBound
            lr.positionCount = 2;
            lr.SetPositions(new Vector3[]
            {
                new Vector3(leftBound, 0, 0),
                new Vector3(rightBound, 0, 0)
            });
            lr.startWidth = 0.05f;
            lr.endWidth = 0.05f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = Color.red;
            lr.endColor = Color.red;
            lr.useWorldSpace = false;
        }

        // 挂上判定脚本（每帧触发 OnTriggerStay2D 累计停留时间）
        deathLineObj.AddComponent<DeathLine>();
    }

    // 兜底补建：缺失哪个管理器就新建同名 GameObject 并挂上组件（P0 计划改为显式接线）
    private void EnsureManagers()
    {
        EnsureManager<AudioManager>();
        EnsureManager<EffectsManager>();
        EnsureManager<ScorePopupManager>();
        EnsureManager<VibrationManager>();
    }

    // 泛型补建：场景中找不到 T 类型组件时新建对象挂载
    private void EnsureManager<T>() where T : MonoBehaviour
    {
        T existing = FindObjectOfType<T>();
        if (existing != null)
        {
            return;
        }

        GameObject managerObj = new GameObject(typeof(T).Name);
        managerObj.AddComponent<T>();
    }

    // 编辑器选中时绘制死亡线（红）与顶部边界（绿，取出生点高度）
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 left = new Vector3(leftBound, deathLineY, 0);
        Vector3 right = new Vector3(rightBound, deathLineY, 0);
        Gizmos.DrawLine(left, right);

        Gizmos.color = Color.green;
        Vector3 topLeft = new Vector3(leftBound, ftuirTransform != null ? ftuirTransform.position.y : 5.4f, 0);
        Vector3 topRight = new Vector3(rightBound, topLeft.y, 0);
        Gizmos.DrawLine(topLeft, topRight);
    }
}
