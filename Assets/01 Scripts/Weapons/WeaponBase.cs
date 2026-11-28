using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모든 무기(플레이어 총, 유닛)의 공통 부모. 스탯과 선택한 카드를 관리한다.
/// 상단 5칸 슬롯 하나 = WeaponBase 하나.
/// </summary>
public abstract class WeaponBase : MonoBehaviour
{
    [SerializeField] protected WeaponData data;
    [SerializeField] protected WeaponStats stats = new();

    private readonly Dictionary<UpgradeCard, int> picks = new();
    private readonly HashSet<SpecialEffect> specials = new();

    public WeaponData Data => data;
    public WeaponStats Stats => stats;

    /// <summary>지금까지 선택한 카드 수 (슬롯 UI 에 표시)</summary>
    public int UpgradeLevel { get; private set; }

    /// <summary>슬롯에 표시할 레벨 (획득 시 1, 카드 1장마다 +1)</summary>
    public int Level => 1 + UpgradeLevel;

    /// <summary>선택한 진급카드 수 (슬롯의 별 표시)</summary>
    public int PromotionCount { get; private set; }

    public event Action<WeaponBase> OnUpgraded;

    protected virtual void Awake()
    {
        SetupDefaultStats();
    }

    /// <summary>인스펙터에서 기본 스탯을 비워둔 경우 사용할 기본값 (stats.EnsureBase)</summary>
    protected virtual void SetupDefaultStats() { }

    public int GetPickCount(UpgradeCard card) => picks.TryGetValue(card, out int n) ? n : 0;

    public bool HasSpecial(SpecialEffect effect) => specials.Contains(effect);

    public void ApplyCard(UpgradeCard card)
    {
        picks[card] = GetPickCount(card) + 1;
        UpgradeLevel++;
        if (card.isPromotion)
            PromotionCount++;

        foreach (StatModifier mod in card.modifiers)
            stats.AddModifier(mod);

        foreach (SpecialEffect effect in card.specials)
            if (effect != SpecialEffect.None)
                specials.Add(effect);

        OnCardApplied(card);
        OnUpgraded?.Invoke(this);
    }

    /// <summary>특수 처리가 필요한 무기는 오버라이드</summary>
    protected virtual void OnCardApplied(UpgradeCard card) { }
}
