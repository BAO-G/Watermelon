// ============================================================
// DeathLine.cs —— 死亡线判定器
// 场景：挂在 "DeathLine" 对象上（通常对应 y = deathLineY 的触发器），
//       该对象带 BoxCollider2D（isTrigger=true）和红色 LineRenderer。
// 规则：水果进入触发区后开始累计停留时间，累计 >= GameManager.DeathLineStayDuration（秒）→ GameOver()。
// 细节：
//   - 按 Fruit 实例在字典中分别计时，离开触发器（OnTriggerExit2D）时移除计时；
//   - FruitState.Standby（玩家正在拖拽的当前水果）不参与计时；
//   - GameOver 后不再处理；GameManager.GameOver() 自身有防重复保护。
// ============================================================
using System.Collections.Generic;
using UnityEngine;

/// <summary>死亡线判定器：水果在死亡线触发区停留超过阈值即判定游戏结束。</summary>
public class DeathLine : MonoBehaviour
{
    // 每个水果在触发区内的累计停留时间（秒），按 Fruit 实例分别统计
    private readonly Dictionary<Fruit, float> fruitStayTimes = new Dictionary<Fruit, float>();

    // 水果持续停留在触发区时逐帧累加（Physics2D 触发器回调）
    private void OnTriggerStay2D(Collider2D other)
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver ||
            GameManager.Instance.IsProtected || GameManager.Instance.CurrentState != GameState.InProgress)
        {
            return;
        }

        if (!other.TryGetComponent(out Fruit fruit))
        {
            return;
        }

        if (fruit.fruitState == FruitState.Standby)
        {
            return;
        }

        // 首次进入触发区：初始化计时
        if (!fruitStayTimes.ContainsKey(fruit))
        {
            fruitStayTimes[fruit] = 0f;
        }

        fruitStayTimes[fruit] += Time.deltaTime;

        // 停留时间达到阈值 → 通知 GameManager 结束游戏（重复调用由 GameManager 内部拦截）
        if (fruitStayTimes[fruit] >= GameManager.Instance.DeathLineStayDuration)
        {
            GameManager.Instance.GameOver();
        }
    }

    // 水果离开触发区：清除计时，再次进入时从 0 开始
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out Fruit fruit))
        {
            fruitStayTimes.Remove(fruit);
        }
    }

    /// <summary>复活或重开后清空所有停留计时，避免旧计时直接再次触发死亡。</summary>
    public void ResetTimers()
    {
        fruitStayTimes.Clear();
    }

    // 组件销毁时清空计时表
    private void OnDestroy()
    {
        fruitStayTimes.Clear();
    }
}
