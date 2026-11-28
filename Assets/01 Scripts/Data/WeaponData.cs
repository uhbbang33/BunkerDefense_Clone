using UnityEngine;

/// <summary>
/// 무기(플레이어 총, 제우스, 테슬라 ...) 정보. 슬롯 UI 와 "유닛 획득" 카드에 표시된다.
/// Create > Bunker Defense > Weapon Data
/// </summary>
[CreateAssetMenu(menuName = "Bunker Defense/Weapon Data", fileName = "Weapon_")]
public class WeaponData : ScriptableObject
{
    public string displayName = "무기";
    [Tooltip("예: 고대타입, 기계타입, 인간타입, 자연타입")]
    public string typeName;
    [TextArea(2, 4)]
    [Tooltip("획득 카드에 표시할 설명. 줄바꿈은 / 대신 엔터")]
    public string description;
    public Sprite icon;

    [Tooltip("획득 시 생성할 유닛 프리팹 (WeaponBase 컴포넌트 포함). 플레이어 무기는 비워둠")]
    public WeaponBase unitPrefab;
}
