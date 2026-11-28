using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>강화 카드가 수정할 수 있는 스탯 종류</summary>
public enum StatType
{
    Damage,             // 피해
    FireRate,           // 초당 공격 횟수 ("쿨타임 가속 +N%" 는 이 스탯의 Percent)
    ProjectileCount,    // 탄환/광선 수
    Pierce,             // 관통
    Duration,           // 지속시간
    Area,               // 범위/너비/폭발범위
    Bounce,             // 반사 횟수
    Chain,              // 전이 횟수
    Knockback,          // 넉백
    ExplosionChance,    // 폭발 확률 (0~1)
    SubProjectileCount, // 보조탄환 수
    TickInterval,       // 지속피해 간격 ("피해간격 -30%" 는 Percent -0.3)
}

/// <summary>숫자만으로 표현할 수 없는 특수 효과. 각 무기 스크립트가 직접 처리.</summary>
public enum SpecialEffect
{
    None,
    Steampack,      // 플레이어: N회 공격마다 일정 횟수 동안 피해/공속 증가
    BulletSplit,    // 플레이어: 명중 시 보조탄환 분열
    WiperBeam,      // 제우스: 좌우로 쓸고 지나가는 와이퍼광선 추가
    // 이후 유닛용 (테슬라 마비, 눈사람 서리폭발 ...) 은 맨 뒤에 추가 (숫자로 저장되므로 순서 변경 금지)
}

public enum ModifierMode
{
    Flat,       // 기본값에 더함 (탄환 수 +1, 관통 +1)
    Percent,    // 배율에 더함 (피해 +50% => 0.5, 피해 -15% => -0.15)
}

[Serializable]
public struct StatModifier
{
    public StatType stat;
    public ModifierMode mode;
    public float value;
}

/// <summary>
/// 무기 스탯 = (기본값 + Flat 합) x (1 + Percent 합)
/// 같은 Percent 끼리는 더한다 (피해+50% 두 장 = +100%).
/// </summary>
[Serializable]
public class WeaponStats
{
    [Serializable]
    public struct BaseStat
    {
        public StatType stat;
        public float value;
    }

    [Tooltip("무기의 기본 스탯. 여기 없는 스탯은 0 으로 취급")]
    [SerializeField] private List<BaseStat> baseStats = new();

    private readonly Dictionary<StatType, float> flat = new();
    private readonly Dictionary<StatType, float> percent = new();

    public float Get(StatType stat)
    {
        float b = 0f;
        for (int i = 0; i < baseStats.Count; i++)
        {
            if (baseStats[i].stat == stat)
            {
                b = baseStats[i].value;
                break;
            }
        }

        flat.TryGetValue(stat, out float f);
        percent.TryGetValue(stat, out float p);
        return (b + f) * Mathf.Max(0f, 1f + p);
    }

    public int GetInt(StatType stat) => Mathf.RoundToInt(Get(stat));

    public void AddModifier(StatModifier mod)
    {
        Dictionary<StatType, float> dict = mod.mode == ModifierMode.Flat ? flat : percent;
        dict.TryGetValue(mod.stat, out float current);
        dict[mod.stat] = current + mod.value;
    }

    /// <summary>코드에서 기본값을 넣을 때 (인스펙터에서 비워둔 경우의 기본값)</summary>
    public void EnsureBase(StatType stat, float value)
    {
        for (int i = 0; i < baseStats.Count; i++)
            if (baseStats[i].stat == stat)
                return;
        baseStats.Add(new BaseStat { stat = stat, value = value });
    }
}
