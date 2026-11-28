using System;
using UnityEngine;

/// <summary>
/// 경험치/레벨 관리. 적이 죽을 때마다 경험치를 얻고, 다 차면 레벨업 이벤트를 보낸다.
/// 한 번에 여러 레벨이 오르면 OnLevelUp 이 그 횟수만큼 호출된다 (카드 선택 대기열에 사용 예정).
/// </summary>
public class LevelSystem : MonoBehaviour
{
    public static LevelSystem Instance { get; private set; }

    [Tooltip("1레벨 -> 2레벨에 필요한 경험치")]
    [SerializeField] private int baseExp = 5;
    [Tooltip("레벨이 오를 때마다 필요 경험치에 더해지는 값")]
    [SerializeField] private int expGrowthPerLevel = 3;

    public int Level { get; private set; } = 1;
    public int CurrentExp { get; private set; }
    public int RequiredExp => baseExp + expGrowthPerLevel * (Level - 1);

    /// <summary>0~1 진행도</summary>
    public float Progress => (float)CurrentExp / RequiredExp;

    /// <summary>레벨 + 진행도 (예: 3.4 = 3레벨 40%). 레벨바가 레벨업을 넘어가며 부드럽게 채우는 데 사용.</summary>
    public float TotalProgress => Level + Progress;

    /// <summary>(새 레벨)</summary>
    public event Action<int> OnLevelUp;
    public event Action OnExpChanged;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        Enemy.OnAnyDied += HandleEnemyDied;
    }

    private void OnDisable()
    {
        Enemy.OnAnyDied -= HandleEnemyDied;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void HandleEnemyDied(Enemy enemy)
    {
        AddExp(enemy.ExpReward);
    }

    public void AddExp(int amount)
    {
        if (amount <= 0)
            return;

        CurrentExp += amount;
        while (CurrentExp >= RequiredExp)
        {
            CurrentExp -= RequiredExp;
            Level++;
            OnLevelUp?.Invoke(Level);
        }
        OnExpChanged?.Invoke();
    }
}
