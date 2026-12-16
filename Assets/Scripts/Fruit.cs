// ============================================================
// Fruit.cs —— 单个水果：状态机、拖拽、下落、落地检测、碰撞合并。
// 状态机 FruitState：
//   Ready   ：刚初始化/刚生成，Update 中立刻转 Standby（只停留一帧）
//   Standby ：等待/正在拖拽；只有 isCurrent（玩家当前水果）才响应鼠标
//   Falling ：松手下落，或合并产生的高一级水果开始下落；FixedUpdate 做落地检测
//   Landed  ：判定落地，已通知 GameManager.OnFruitLanded(this)
// 关键约定：
//   - Prefab 需带 Rigidbody2D + CircleCollider2D，Tag 为 "Fruit"；地板 Tag 为 "Floor"；
//   - 同级（fruitType 相同）水果碰撞才合并：碰撞某一方调用 GameManager.CombineNewFruit，由 GameManager 把双方归还对象池；
//   - 不同级水果碰撞不会合并，但若碰撞方是“当前水果”，会通知 GameManager 立即生成下一个；
//   - 拖拽输入使用旧版 Input 接口（Input.GetMouseButton 系列）；
//   - 对象池复用：归还前调用 ResetForPool() 复位；不再 Destroy 自身。
// ============================================================
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

/// <summary>水果等级：Fruit1=0（最小）… Fruit6=5（最大，不再合并）。</summary>
public enum FruitType
{
    Fruit1 = 0,
    Fruit2 = 1,
    Fruit3 = 2,
    Fruit4 = 3,
    Fruit5 = 4,
    Fruit6 = 5,
}

/// <summary>水果状态机的四个状态。</summary>
public enum FruitState
{
    Ready,
    Standby,
    Falling,
    Landed,
}

/// <summary>单个水果的行为组件：状态机、鼠标拖拽、物理下落、落地判定与合并触发。</summary>
public class Fruit : MonoBehaviour
{
    // 水果等级：决定合并目标（同 type 合成 type+1）与合并得分
    [SerializeField] private FruitType fruitType;
    // 当前状态（public 供 DeathLine / GameManager 读取）
    public FruitState fruitState;

    // isCurrent：是否为玩家当前拖拽的水果（只有它能被拖动、受边界限制并报告碰撞）
    private bool isCurrent;
    // isReleased：是否已松手（防止重复 Release）
    private bool isReleased;
    // hasCombined：本次碰撞合并是否已发起（防止碰撞双方同时重复触发）
    private bool hasCombined;
    // hasNotifiedLand：是否已上报落地（保证只上报一次）
    private bool hasNotifiedLand;
    // isCheckingLand：是否正在等待落地复核协程
    private bool isCheckingLand;
    // isDragging：本次按下是否从非 UI 区域开始（点 UI 按钮/面板时不拖动水果）
    private bool isDragging;
    // fallStartTime：开始下落的时刻，用于 5 秒安全超时
    private float fallStartTime;
    // 组件与初始缩放缓存
    private Rigidbody2D rb;
    private CircleCollider2D circleCollider;
    private Vector3 originalScale;
    // 参数常量：下落初速度加成 1.5；判定静止的速度阈值 0.08；落地复核间隔 0.3s；最长下落时间 5s
    private const float FallBoost = 1.5f;
    private const float MinLandVelocity = 0.08f;
    private const float LandCheckInterval = 0.3f;
    private const float MaxFallTime = 5f; // 落地检测安全超时，防止水果长时间无法触发落地

    // 对外只读：水果等级
    public FruitType FruitType => fruitType;

    // Awake：缓存组件，设置渲染排序，记录初始缩放，重置为初始物理状态（无重力、关闭碰撞体）
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        circleCollider = GetComponent<CircleCollider2D>();

        // 设置排序顺序，确保水果渲染在地板(SortingOrder=1)之上
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        // 排序层级 2，确保水果显示在地板（sortingOrder=1）之上
        if (sr != null)
        {
            sr.sortingOrder = 2;
        }

        originalScale = transform.localScale;

        // 默认初始化为 Ready 状态（玩家生成的水果）
        // 合并产生的水果会在 SetupAsMerged() 中覆盖此状态
        fruitState = FruitState.Ready;

        if (rb != null)
        {
        // 初始不受重力、关闭碰撞体；玩家按下鼠标后才开启碰撞体（见 HandleStandby）
            rb.gravityScale = 0f;
        }

        if (circleCollider != null)
        {
            circleCollider.enabled = false;
        }
    }

    // Start 为空：状态初始化全部放在 Awake，避免覆盖 SetupAsMerged 设置的 Falling
    private void Start()
    {
        // 状态初始化已移至 Awake()，此处不再重置状态
        // 以避免覆盖 SetupAsMerged() 设置的 Falling 状态
    }

    // 每帧驱动状态机
    private void Update()
    {
        UpdateState();
    }

    // 下落状态下的落地检测：速度与角速度足够小则进入 0.3 秒复核；超时则强制落地
    private void FixedUpdate()
    {
        if (fruitState == FruitState.Falling && !hasNotifiedLand && !isCheckingLand && rb != null)
        {
            // 安全超时：如果水果下落时间过长，强制触发落地
            if (Time.time - fallStartTime > MaxFallTime)
            {
                ForceLand();
                return;
            }

            // 线速度接近静止且角速度 < 5 → 进入落地复核
            if (rb.velocity.sqrMagnitude < MinLandVelocity * MinLandVelocity && rb.angularVelocity < 5f)
            {
                isCheckingLand = true;
                StartCoroutine(LandCheckCoroutine());
            }
        }
    }

    /// <summary>落地复核协程：等待 0.3 秒后若仍接近静止，则判定落地并通知 GameManager.OnFruitLanded。</summary>
    private IEnumerator LandCheckCoroutine()
    {
        yield return new WaitForSeconds(LandCheckInterval);

        // 等待期间对象可能已被销毁（合并/清场）
        if (this == null || rb == null)
        {
            yield break;
        }

        // 复核：仍处于 Falling 且速度足够小才确认落地
        if (fruitState == FruitState.Falling && rb.velocity.sqrMagnitude < MinLandVelocity * MinLandVelocity)
        {
            fruitState = FruitState.Landed;
            hasNotifiedLand = true;
            GameManager.Instance?.OnFruitLanded(this);
        }
        isCheckingLand = false;
    }

    /// <summary>
    /// 强制触发落地，作为安全超时的兜底机制
    /// </summary>
    private void ForceLand()
    {
        if (hasNotifiedLand || fruitState != FruitState.Falling)
        {
            return;
        }

        fruitState = FruitState.Landed;
        hasNotifiedLand = true;
        GameManager.Instance?.OnFruitLanded(this);
    }

    // 状态机推进：Ready 只停留一帧，立即转入 Standby
    private void UpdateState()
    {
        switch (fruitState)
        {
            case FruitState.Ready:
                fruitState = FruitState.Standby;
                break;

    // 只有玩家当前水果（isCurrent）才处理鼠标拖拽/释放
            case FruitState.Standby:
                HandleStandby();
                break;

            case FruitState.Falling:
                break;

            case FruitState.Landed:
                break;
        }
    }

    /// <summary>归还对象池前复位：停协程、清 Tween、恢复缩放/旋转与物理/状态标记（不 Destroy）。</summary>
    public void ResetForPool()
    {
        StopAllCoroutines();
        transform.DOKill();
        transform.localScale = originalScale;
        transform.rotation = Quaternion.identity;

        isCurrent = false;
        isReleased = false;
        hasCombined = false;
        hasNotifiedLand = false;
        isCheckingLand = false;
        isDragging = false;
        fruitState = FruitState.Ready;

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.gravityScale = 0f;
        }

        if (circleCollider != null)
        {
            circleCollider.enabled = false;
        }
    }

    /// <summary>设为“玩家当前水果”：允许拖拽，关闭重力与碰撞体，重置所有标记。</summary>
    public void SetupAsCurrent()
    {
        isCurrent = true;
        isReleased = false;
        hasCombined = false;
        hasNotifiedLand = false;
        isCheckingLand = false;
        isDragging = false;
        fruitState = FruitState.Ready;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (circleCollider != null)
        {
            circleCollider.enabled = false;
        }
    }

    /// <summary>待机（拖拽）处理：按下开启碰撞体；按住时 X 轴跟随鼠标并限位；松开触发 Release。</summary>
    private void HandleStandby()
    {
        if (!isCurrent)
        {
            return;
        }

        // 鼠标按下：只有没点在 UI 上才开始拖拽（否则点设置/按钮时水果会跟着鼠标走）
        if (Input.GetMouseButtonDown(0) && !IsPointerOverUi())
        {
            isDragging = true;
            if (circleCollider != null)
            {
                circleCollider.enabled = true;
            }
        }

        // 按住且本次拖拽从非 UI 区域开始：X 方向跟随鼠标，并夹在 [LeftBound, RightBound] 内
        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 worldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            float clampedX = Mathf.Clamp(worldPos.x, GameManager.Instance.LeftBound, GameManager.Instance.RightBound);
            transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);
        }

        // 松开：仅当真正处于拖拽状态时才释放；点 UI 不触发 Release
        if (Input.GetMouseButtonUp(0))
        {
            if (isDragging && !isReleased)
            {
                Release();
            }
            isDragging = false;
        }
    }

    // 指针是否落在可接收射线的 UI 上（同时覆盖鼠标与触屏 fingerId）
    private static bool IsPointerOverUi()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            return false;
        }

        if (eventSystem.IsPointerOverGameObject())
        {
            return true;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            if (eventSystem.IsPointerOverGameObject(Input.GetTouch(i).fingerId))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>松手释放：进入 Falling，开启重力与碰撞体，给一个向下初速度并上报下落。</summary>
    private void Release()
    {
        isReleased = true;
        isCurrent = false;
        fruitState = FruitState.Falling;
        fallStartTime = Time.time;

        if (circleCollider != null)
        {
            circleCollider.enabled = true;
        }

        if (rb != null)
        {
            rb.gravityScale = 1f;
            rb.velocity = new Vector2(0, -FallBoost);
        }

        // 通知 GameManager（当前为空实现，仅保留回调点）
        GameManager.Instance?.OnCurrentFruitReleased();
        // 播放下落音效（无 clip 时静默）
        GameManager.Instance?.Audio?.PlayDropSound();
    }

    /// <summary>碰撞处理：不同级水果碰撞只触发下一次生成；同级水果碰撞触发合并；碰地板触发下一次生成。</summary>
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // 已被合并回收（对象池停用）后，Unity 可能仍派发同一物理步内的第二次碰撞回调：
        // 此时 hasCombined 已在 ResetForPool 复位，必须直接忽略，否则一次碰撞会合成两次（生成两个水果）
        if (!isActiveAndEnabled)
        {
            return;
        }

        // 无 GameManager 或已结束时不处理
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
        {
            return;
        }

        // 情况 A：撞到另一个水果（Tag "Fruit"）
        if (collision.transform.CompareTag("Fruit"))
        {
            if (!collision.transform.TryGetComponent(out Fruit otherFruit))
                return;

            // 非同类型水果碰撞 → 如果是当前水果，立即生成下一个
            if (otherFruit.fruitType != fruitType)
            {
                if (IsCurrentFruit())
                    GameManager.Instance.OnCurrentFruitCollided();
                return;
            }

            // 最高级水果不再合并
            if (fruitType == FruitType.Fruit6)
                return;

            // Standby 状态的水果不参与合并（玩家正在拖拽）
            if (fruitState == FruitState.Standby || otherFruit.fruitState == FruitState.Standby)
                return;

            // 只有双方都未合并过，才执行一次合并；合并后由 GameManager 统一把双方归还对象池
            if (hasCombined || otherFruit.hasCombined)
            {
                return;
            }

            hasCombined = true;
            otherFruit.hasCombined = true;

            // 由本水果发起合并：传入双方位置与实例引用（GameManager 据此判断 currentFruit 是否参与并回收双方）
            GameManager.Instance.CombineNewFruit(fruitType, transform.position, collision.transform.position, this, otherFruit);
        }
        // 情况 B：撞到地板（Tag "Floor"）
        else if (collision.transform.CompareTag("Floor"))
        {
            // 下落中碰到地板：播放落地音效
            if (fruitState == FruitState.Falling)
            {
                GameManager.Instance?.Audio?.PlayDropSound();
            }
            // 当前水果碰撞地板 → 立即生成下一个水果
            if (IsCurrentFruit())
                GameManager.Instance.OnCurrentFruitCollided();
        }
    }

    /// <summary>生成入场动画：从 0 弹性放大到原始尺寸，同时从 15° 旋转回正。</summary>
    public void PlaySpawnAnimation()
    {
        // 当前水果生成：从 0 弹入 + 轻微旋转回正
        transform.localScale = Vector3.zero;
        transform.DOScale(originalScale, 0.35f)
            .SetEase(Ease.OutBack, 0.7f);

        transform.rotation = Quaternion.Euler(0, 0, 15f);
        transform.DORotate(Vector3.zero, 0.3f)
            .SetEase(Ease.OutCubic);
    }

    /// <summary>初始化为“合并产物”：以下落状态运行物理与落地检测，并播放升级弹入动画。</summary>
    public void SetupAsMerged()
    {
        // 合并产生的水果需要设置为下落状态，以便触发落地检测
        fruitState = FruitState.Falling;
        hasNotifiedLand = false;
        isCurrent = false;
        isReleased = true;
        hasCombined = false;
        isDragging = false;
        fallStartTime = Time.time;

        // 恢复重力、打开碰撞体
        if (rb != null)
        {
            rb.gravityScale = 1f;
        }

        if (circleCollider != null)
        {
            circleCollider.enabled = true;
        }

        // 合并动画：从 0 弹入，带更大的 overshoot 和短暂的旋转，表现"升级"感
        transform.localScale = Vector3.zero;
        Sequence mergeSeq = DOTween.Sequence();
        mergeSeq.Append(transform.DOScale(originalScale * 1.15f, 0.15f).SetEase(Ease.OutQuad));
        mergeSeq.Append(transform.DOScale(originalScale, 0.3f).SetEase(Ease.OutBack, 1.2f));

        transform.rotation = Quaternion.Euler(0, 0, Random.Range(-20f, 20f));
        transform.DORotate(Vector3.zero, 0.35f)
            .SetEase(Ease.OutCubic);
    }

    /// <summary>返回世界空间下的碰撞半径（当前未被其他脚本调用）。</summary>
    public float GetRadius()
    {
        return circleCollider != null ? circleCollider.radius * transform.localScale.x : 0.5f;
    }

    /// <summary>
    /// 判断此水果是否为 GameManager 中记录的当前玩家控制水果。
    /// 使用实例引用比较，确保只有玩家刚释放的水果才触发碰撞生成，
    /// 已落地的水果之间的碰撞不会触发重复生成。
    /// </summary>
    private bool IsCurrentFruit()
    {
        return GameManager.Instance != null && this == GameManager.Instance.CurrentFruit;
    }
}
