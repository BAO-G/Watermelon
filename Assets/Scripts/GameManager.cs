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
// 接线（P0-2）：管理器、死亡线与对象池根节点全部由场景显式赋值，缺失只报错不自动补建；
// 水果生命周期：生成/合并从对象池取，合并/清场归还池（不 Destroy）；activeFruits 登记表替代全场景扫描。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Watermelon.Data;
using Watermelon.Services;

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

    // 金币经济：每 scorePerCoin 分入账 1 金币（当前合并得分均为 10 的倍数）
    [Header("金币经济")]
    [SerializeField]
    [Tooltip("每多少分获得 1 金币")]
    private int scorePerCoin = 10;

    // 水果拖拽/掉落的水平边界（x 轴）
    [Header("边界设置")]
    [SerializeField] private float leftBound = -3.3f;
    [SerializeField] private float rightBound = 3.3f;

    // 死亡线高度（y）与水果停留容忍时长（秒）
    [Header("死亡线")]
    [SerializeField] private float deathLineY = 2.5f;
    [SerializeField] private float deathLineStayDuration = 2f;

    // UI/按钮引用：场景中显式赋值（Watermelon/Setup Scene 会回填），缺失时 Start 里报错
    [Header("UI 设置")]
    public Button startButton;
    public Button restartButton;
    public UIManager uiManager;

    // 其余管理器与死亡线引用：全部显式接线，不再在运行时动态补建
    [Header("管理器引用（显式接线）")]
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private EffectsManager effectsManager;
    [SerializeField] private ScorePopupManager scorePopupManager;
    [SerializeField] private VibrationManager vibrationManager;
    [SerializeField] private DeathLine deathLine;

    // 对象池根节点：水果池对象收纳在这里（场景对象 Pools/FruitPool）
    [Header("对象池根节点")]
    [SerializeField] private Transform fruitPoolRoot;

    // 对外只读的状态与数据
    public GameState CurrentState { get; private set; } = GameState.Ready;
    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }
    /// <summary>本局获得的金币（结算展示用；重开清零，不影响存档总币）。</summary>
    public int CurrentRunCoins { get; private set; }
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

    // 水果对象池（索引 = FruitType）与活跃水果登记表（替代 FindObjectsOfType 清场）
    private GameObjectPool<Fruit>[] fruitPools;
    private readonly List<Fruit> activeFruits = new List<Fruit>();

    // 供 Fruit 等外部脚本访问音频（显式引用链：Fruit → GameManager.Audio → audioManager）
    public AudioManager Audio => audioManager;

    // 单例赋值；创建并加载存档（必须在读取 HighScore 之前完成）
    private void Awake()
    {
        Instance = this;
        Save = new SaveService(new PlayerPrefsSaveStorage());
        Save.OnProfileChanged += HandleProfileChanged;
        Save.Load();
    }

    // Start：校验配置与显式接线 → 建对象池 → 读最高分 → 准备下一个水果并显示首页 → 绑定按钮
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

        // 显式接线校验：缺失引用只报错、不自动补建对象/组件
        ValidateReferences();
        // 按水果 Prefab 建池（每级预热 1 个），后续生成/合并全部复用，不再 Instantiate/Destroy
        BuildFruitPools();

        // 最高分来自 SaveService（Awake 已加载并完成旧键迁移）；并把三个开关应用到音频/震动
        HighScore = Save.Profile.highScore;
        ApplyProfileSettings(Save.Profile);
        // 注入存档服务给 UIManager（设置面板/教程/首页最高分同步都通过它）
        uiManager?.Bind(Save);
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

    // 把存档中的音效/音乐/震动开关应用到对应管理器（缺失引用时忽略）
    private void ApplyProfileSettings(PlayerProfile profile)
    {
        if (audioManager != null)
        {
            audioManager.SetSoundEnabled(profile.soundOn);
            audioManager.SetMusicEnabled(profile.musicOn);
        }

        if (vibrationManager != null)
        {
            vibrationManager.SetEnabled(profile.hapticsOn);
        }
    }

    // 校验必须的显式接线；缺失时打印错误但不自动创建对象（请运行 Watermelon/Setup Scene）
    private void ValidateReferences()
    {
        if (uiManager == null) Debug.LogError("[GameManager] uiManager 未赋值（请运行 Watermelon/Setup Scene）");
        if (audioManager == null) Debug.LogError("[GameManager] audioManager 未赋值（请运行 Watermelon/Setup Scene）");
        if (effectsManager == null) Debug.LogError("[GameManager] effectsManager 未赋值（请运行 Watermelon/Setup Scene）");
        if (scorePopupManager == null) Debug.LogError("[GameManager] scorePopupManager 未赋值（请运行 Watermelon/Setup Scene）");
        if (vibrationManager == null) Debug.LogError("[GameManager] vibrationManager 未赋值（请运行 Watermelon/Setup Scene）");
        if (deathLine == null) Debug.LogError("[GameManager] deathLine 未赋值（请运行 Watermelon/Setup Scene）");
        if (fruitPoolRoot == null) Debug.LogError("[GameManager] fruitPoolRoot 未赋值（请运行 Watermelon/Setup Scene）");
    }

    // 按 fruits 数组建立每一级水果的对象池（索引与 FruitType 一一对应）
    private void BuildFruitPools()
    {
        fruitPools = new GameObjectPool<Fruit>[fruits.Length];
        for (int i = 0; i < fruits.Length; i++)
        {
            if (fruits[i] == null)
            {
                Debug.LogError($"[GameManager] fruits[{i}] 未赋值，该等级无法生成/合并");
                continue;
            }

            fruitPools[i] = new GameObjectPool<Fruit>(fruits[i], fruitPoolRoot, 1);
        }
    }

    // 从对象池取出指定等级的水果并登记到活跃列表
    private Fruit AcquireFruit(int index, Vector3 position)
    {
        if (fruitPools == null || index < 0 || index >= fruitPools.Length || fruitPools[index] == null)
        {
            Debug.LogError($"[GameManager] 无法取得水果：等级索引 {index} 未配置对象池");
            return null;
        }

        Fruit fruit = fruitPools[index].Get(position, Quaternion.identity);
        fruit.ResetForPool();
        if (!activeFruits.Contains(fruit))
        {
            activeFruits.Add(fruit);
        }
        return fruit;
    }

    // 归还水果到对象池：先复位状态、移出登记表，再停用并回收（不 Destroy）
    public void ReleaseFruit(Fruit fruit)
    {
        if (fruit == null)
        {
            return;
        }

        activeFruits.Remove(fruit);
        if (currentFruit == fruit)
        {
            currentFruit = null;
        }

        fruit.ResetForPool();

        int index = (int)fruit.FruitType;
        if (fruitPools != null && index >= 0 && index < fruitPools.Length && fruitPools[index] != null)
        {
            fruitPools[index].Release(fruit);
        }
        else
        {
            fruit.gameObject.SetActive(false);
        }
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
        CurrentRunCoins = 0;
        currentFruit = null;
        StopSpawnCoroutine();

        // 刷新分数 UI 并切到 GamePanel
        UpdateUI();
        uiManager?.ShowGamePanel();
        // 首次进入对局：显示教程提示（tutorialSeen=false 时；遮罩会挡住拖拽，点“知道了”后记录并关闭）
        uiManager?.ShowTutorialIfNeeded();

        // 立即生成第一个可拖拽水果（教程显示期间水果停在 Standby，不会受重力影响）
        SpawnNextFruit();
    }

    /// <summary>点击“重新开始”：清场 → 回到 Ready → 重新抽取预览 → 显示开始面板（不直接开局）。</summary>
    public void RestartGame()
    {
        // 清空场上所有水果（遍历登记表归还对象池，不再全场景扫描）
        ClearAllFruits();
        // 重置状态、分数、当前水果引用与生成协程，再抽下一个水果并回到首页
        CurrentState = GameState.Ready;
        CurrentScore = 0;
        CurrentRunCoins = 0;
        currentFruit = null;
        StopSpawnCoroutine();
        PrepareNextFruit();
        ShowStartState();
    }

    /// <summary>清空全部活跃水果：逐个复位并归还对象池，随后清空登记表。</summary>
    private void ClearAllFruits()
    {
        for (int i = activeFruits.Count - 1; i >= 0; i--)
        {
            ReleaseFruit(activeFruits[i]);
        }
        activeFruits.Clear();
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

        // 从对象池取出并设为“当前可拖拽水果”
        currentFruit = AcquireFruit(index, ftuirTransform.position);
        if (currentFruit == null)
        {
            return;
        }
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
        // 从池中取高一级水果：先播放入场动画，再按“合并产物”初始化物理与状态
        Fruit newFruit = AcquireFruit(index, centerPos);
        if (newFruit != null)
        {
            newFruit.PlaySpawnAnimation();
            newFruit.SetupAsMerged();
        }

        // 计分：(等级+1)*10（Fruit1 合成 Fruit2 得 10，Fruit2 得 20，… Fruit5 得 50）
        int score = GetMergeScore(fruitType);
        AddScore(score);

        // 表现层反馈：音效、粒子+震屏、震动、飘分（显式引用，判空安全）
        audioManager?.PlayMergeSound();
        effectsManager?.PlayMergeEffect(centerPos, (int)fruitType);
        vibrationManager?.VibrateMerge();
        scorePopupManager?.Show(centerPos, score);

        // 合并完成：被合并的两个水果统一在这里归还对象池（Fruit 不再自行 Destroy）
        ReleaseFruit(destroyedFruit);
        ReleaseFruit(otherDestroyedFruit);

        return newFruit;
    }

    // 合并得分公式：((int)fruitType + 1) * 10（Fruit1=0 → 10 分）
    private int GetMergeScore(FruitType fruitType)
    {
        return ((int)fruitType + 1) * 10;
    }

    // 加分；若刷新历史最高分则由 SaveService 立即持久化（并触发 HandleProfileChanged），随后刷新 UI
    // 同时按 scorePerCoin 产币并累计到本局金币（总币由 SaveService 持久化）
    private void AddScore(int score)
    {
        CurrentScore += score;
        if (Save.SetHighScoreIfGreater(CurrentScore))
        {
            HighScore = Save.Profile.highScore;
        }

        int perCoin = Mathf.Max(1, scorePerCoin);
        int earned = score / perCoin;
        if (earned > 0)
        {
            int added = Save.AddCoins(earned);
            CurrentRunCoins += added;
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
        // 结算面板根据 finalScore >= highScore 判断是否高亮“新纪录”，同时展示本局金币
        uiManager?.ShowGameOverPanel(CurrentScore, HighScore, CurrentRunCoins);
        // 结束音效与震动（显式引用，无资源/未开开关时静默）
        audioManager?.PlayGameOverSound();
        vibrationManager?.VibrateGameOver();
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
