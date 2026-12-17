using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>单个水果等级的数据条目：生成权重与合并得分。</summary>
[Serializable]
public class FruitConfigEntry
{
    public FruitType type;
    [Tooltip("随机生成权重；0 表示不参与随机（仍可作为合并产物）")]
    public int spawnWeight = 1;
    [Tooltip("该等级参与合并时获得的分数")]
    public int mergeScore = 10;
}

/// <summary>水果配置资产：生成权重与计分数据化，当前仍保持原 6 级玩法不变。</summary>
[CreateAssetMenu(menuName = "Watermelon/Config/Fruits", fileName = "Fruits")]
public class FruitConfig : ScriptableObject
{
    public List<FruitConfigEntry> entries = new List<FruitConfigEntry>();

    public static FruitConfig Load()
    {
        return Resources.Load<FruitConfig>("Config/Fruits");
    }

    public FruitConfigEntry GetEntry(FruitType type)
    {
        if (entries == null) return null;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null && entries[i].type == type) return entries[i];
        }
        return null;
    }

    public int GetMergeScore(FruitType type)
    {
        FruitConfigEntry entry = GetEntry(type);
        return entry != null ? Mathf.Max(0, entry.mergeScore) : (((int)type + 1) * 10);
    }

    public int GetSpawnWeight(FruitType type)
    {
        FruitConfigEntry entry = GetEntry(type);
        return entry != null ? Mathf.Max(0, entry.spawnWeight) : 0;
    }
}
