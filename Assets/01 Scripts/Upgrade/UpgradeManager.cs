using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 레벨업 -> 게임 일시정지 -> 카드 3장 제시 -> 선택 -> 슬롯(최대 5칸) 갱신 연출 -> 재개.
/// 레벨이 한 번에 여러 번 오르면 대기열에 쌓아서 연속으로 보여준다.
/// 스테이지당 정해진 횟수만큼 새로고침(다시 뽑기) 가능.
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    /// <summary>카드 선택지 1개: 유닛 획득 카드 또는 강화 카드</summary>
    public class CardOption
    {
        public UpgradeCard card;        // 강화 카드 (유닛 획득이면 null)
        public WeaponData newWeapon;    // 유닛 획득 카드 (강화면 null)
        public WeaponBase target;       // 강화 대상 슬롯

        public bool IsNewWeapon => newWeapon != null;
        public WeaponData Weapon => IsNewWeapon ? newWeapon : card.weapon;

        /// <summary>카드에 크게 표시되는 이름 (강화: 카드 이름, 신규: 유닛 이름)</summary>
        public string Name => IsNewWeapon ? newWeapon.displayName : card.title;

        public string Description => IsNewWeapon
            ? (string.IsNullOrEmpty(newWeapon.typeName) ? "" : newWeapon.typeName + "\n") + newWeapon.description
            : card.description;

        /// <summary>카드 아이콘. 강화 카드에 따로 아이콘이 없으면 무기 아이콘 사용</summary>
        public Sprite Icon
        {
            get
            {
                if (IsNewWeapon) return newWeapon.icon;
                if (card.icon != null) return card.icon;
                return card.weapon != null ? card.weapon.icon : null;
            }
        }

        /// <summary>카드 좌상단 레벨 뱃지: 이 카드를 고르면 몇 번째가 되는지 (신규 = 1)</summary>
        public int Level => IsNewWeapon ? 1 : target.GetPickCount(card) + 1;

        public bool IsPromotion => !IsNewWeapon && card.isPromotion;
    }

    public const int MaxSlots = 5;

    [Header("Slots")]
    [Tooltip("슬롯 0번 = 플레이어 무기")]
    [SerializeField] private WeaponBase playerWeapon;
    [Tooltip("유닛이 배치될 위치들 (슬롯 1~4 순서)")]
    [SerializeField] private Transform[] unitSpawnPoints = new Transform[MaxSlots - 1];

    [Header("Card Pool")]
    [Tooltip("획득 가능한 유닛들 (WeaponData.unitPrefab 이 있어야 등장)")]
    [SerializeField] private List<WeaponData> unitWeapons = new();
    [Tooltip("모든 강화 카드 (플레이어 + 유닛)")]
    [SerializeField] private List<UpgradeCard> allCards = new();
    [SerializeField] private int choicesPerLevel = 3;
    [Tooltip("유닛 획득 카드 등장 가중치")]
    [SerializeField] private float newWeaponWeight = 1.5f;

    [Header("Selection")]
    [Tooltip("스테이지당 새로고침 가능 횟수")]
    [SerializeField] private int maxRerolls = 1;
    [Tooltip("카드를 고른 뒤 슬롯 갱신 연출을 보여주는 시간 (실제 초)")]
    [SerializeField] private float revealDuration = 0.5f;

    private readonly List<WeaponBase> slots = new();
    private int pendingLevelUps;
    private float savedTimeScale = 1f;
    private bool isRevealing;

    public IReadOnlyList<WeaponBase> Slots => slots;
    public bool IsSelecting { get; private set; }
    public int RerollsLeft { get; private set; }
    public int MaxRerolls => maxRerolls;

    /// <summary>카드 선택지를 보여줄 때 (처음 열 때 + 새로고침할 때)</summary>
    public event Action<List<CardOption>> OnShowChoices;
    /// <summary>카드를 고른 직후 (슬롯 갱신 연출 시작)</summary>
    public event Action<CardOption> OnCardSelected;
    /// <summary>카드 선택 화면을 닫을 때</summary>
    public event Action OnHideChoices;
    /// <summary>슬롯 구성이나 슬롯 레벨이 바뀔 때 (바뀐 슬롯 번호)</summary>
    public event Action<int> OnSlotChanged;

    private void Awake()
    {
        RerollsLeft = maxRerolls;
    }

    private void Start()
    {
        if (playerWeapon != null)
            AddSlot(playerWeapon);

        if (LevelSystem.Instance != null)
            LevelSystem.Instance.OnLevelUp += HandleLevelUp;
    }

    private void OnDestroy()
    {
        if (LevelSystem.Instance != null)
            LevelSystem.Instance.OnLevelUp -= HandleLevelUp;
        if (IsSelecting)
            Time.timeScale = savedTimeScale;
    }

    private void HandleLevelUp(int level)
    {
        pendingLevelUps++;
        if (!IsSelecting)
            ShowNext();
    }

    private void ShowNext()
    {
        while (pendingLevelUps > 0)
        {
            pendingLevelUps--;
            List<CardOption> options = BuildOptions();
            if (options.Count == 0)
                continue; // 더 이상 고를 카드가 없으면 건너뜀

            if (!IsSelecting)
            {
                savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                IsSelecting = true;
            }
            OnShowChoices?.Invoke(options);
            return;
        }

        if (IsSelecting)
        {
            IsSelecting = false;
            Time.timeScale = savedTimeScale;
            OnHideChoices?.Invoke();
        }
    }

    /// <summary>UI 에서 카드를 눌렀을 때 호출</summary>
    public void Select(CardOption option)
    {
        if (!IsSelecting || isRevealing || option == null)
            return;

        if (option.IsNewWeapon)
        {
            WeaponBase unit = SpawnUnit(option.newWeapon);
            if (unit != null)
                AddSlot(unit);
        }
        else if (option.target != null)
        {
            option.target.ApplyCard(option.card); // OnUpgraded -> OnSlotChanged
        }

        OnCardSelected?.Invoke(option);
        StartCoroutine(RevealThenContinue());
    }

    /// <summary>새로고침 버튼. 남은 횟수가 있으면 선택지를 다시 뽑는다.</summary>
    public bool Reroll()
    {
        if (!IsSelecting || isRevealing || RerollsLeft <= 0)
            return false;

        List<CardOption> options = BuildOptions();
        if (options.Count == 0)
            return false;

        RerollsLeft--;
        OnShowChoices?.Invoke(options);
        return true;
    }

    private IEnumerator RevealThenContinue()
    {
        isRevealing = true;
        yield return new WaitForSecondsRealtime(revealDuration);
        isRevealing = false;
        ShowNext();
    }

    private void AddSlot(WeaponBase weapon)
    {
        slots.Add(weapon);
        weapon.OnUpgraded += w => OnSlotChanged?.Invoke(slots.IndexOf(w));
        OnSlotChanged?.Invoke(slots.Count - 1);
    }

    private WeaponBase SpawnUnit(WeaponData data)
    {
        int unitIndex = slots.Count - 1; // 슬롯 0 은 플레이어
        Transform point = unitIndex >= 0 && unitIndex < unitSpawnPoints.Length ? unitSpawnPoints[unitIndex] : null;
        Vector3 pos = point != null ? point.position : Vector3.zero;
        return Instantiate(data.unitPrefab, pos, Quaternion.identity, point);
    }

    // ---------------- 선택지 생성 ----------------

    private readonly List<(CardOption option, float weight)> candidates = new();

    private List<CardOption> BuildOptions()
    {
        candidates.Clear();

        // 1) 유닛 획득 카드 (빈 슬롯이 있고, 아직 없는 유닛만)
        if (slots.Count < MaxSlots)
        {
            foreach (WeaponData data in unitWeapons)
            {
                if (data != null && data.unitPrefab != null && FindSlot(data) == null)
                    candidates.Add((new CardOption { newWeapon = data }, newWeaponWeight));
            }
        }

        // 2) 보유 중인 무기의 강화 카드
        foreach (UpgradeCard card in allCards)
        {
            if (card == null)
                continue;

            WeaponBase target = FindSlot(card.weapon);
            if (target == null || target.GetPickCount(card) >= card.maxPicks)
                continue;

            if (!PrerequisitesMet(target, card))
                continue;

            candidates.Add((new CardOption { card = card, target = target }, card.weight));
        }

        // 3) 가중치 랜덤으로 중복 없이 N 장 뽑기
        var result = new List<CardOption>();
        while (result.Count < choicesPerLevel && candidates.Count > 0)
        {
            float total = 0f;
            foreach (var c in candidates)
                total += c.weight;

            float roll = UnityEngine.Random.value * total;
            int picked = candidates.Count - 1;
            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= candidates[i].weight;
                if (roll <= 0f)
                {
                    picked = i;
                    break;
                }
            }

            result.Add(candidates[picked].option);
            candidates.RemoveAt(picked);
        }
        return result;
    }

    private static bool PrerequisitesMet(WeaponBase target, UpgradeCard card)
    {
        foreach (UpgradeCard pre in card.prerequisites)
        {
            if (pre != null && target.GetPickCount(pre) == 0)
                return false;
        }
        return true;
    }

    private WeaponBase FindSlot(WeaponData data)
    {
        if (data == null)
            return null;
        foreach (WeaponBase w in slots)
            if (w.Data == data)
                return w;
        return null;
    }
}
