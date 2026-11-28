using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 강화 카드 1장. 숫자 강화는 modifiers 로, 특수 동작은 specials 로 표현한다.
/// Create > Bunker Defense > Upgrade Card
/// </summary>
[CreateAssetMenu(menuName = "Bunker Defense/Upgrade Card", fileName = "Card_")]
public class UpgradeCard : ScriptableObject
{
    [Tooltip("이 카드가 강화하는 무기")]
    public WeaponData weapon;

    public string title = "피해 강화";
    [TextArea(2, 4)]
    public string description = "피해+50%";
    public Sprite icon;

    [Tooltip("진급카드 (선행 카드를 모두 가져야 등장, 카드 테두리 강조)")]
    public bool isPromotion;

    [Tooltip("최대 몇 번까지 선택 가능한지")]
    [Min(1)] public int maxPicks = 1;

    [Tooltip("이 카드들을 모두 1번 이상 선택해야 등장")]
    public List<UpgradeCard> prerequisites = new();

    [Tooltip("등장 가중치 (클수록 자주 나옴)")]
    [Min(0.01f)] public float weight = 1f;

    public List<StatModifier> modifiers = new();
    public List<SpecialEffect> specials = new();
}
