using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상단 5칸 슬롯. 무기 아이콘과 강화 횟수를 보여주고,
/// 카드 선택으로 바뀐 칸은 살짝 커졌다 돌아오는 연출을 한다.
/// </summary>
public class SlotBarUI : MonoBehaviour
{
    [System.Serializable]
    public class SlotView
    {
        public RectTransform root;
        public Image icon;
        [Tooltip("좌하단 레벨 뱃지 숫자")]
        public TMP_Text levelText;
        [Tooltip("레벨 뱃지 + 별을 묶은 오브젝트 (빈 칸이면 숨김, 선택)")]
        public GameObject infoGroup;
        [Tooltip("진급 별 (진급카드 수만큼 채워짐)")]
        public Image[] stars;
        [Tooltip("비어있을 때 보일 오브젝트 (선택)")]
        public GameObject emptyMark;

        [HideInInspector] public float pulse;
    }

    [SerializeField] private UpgradeManager upgradeManager;
    [SerializeField] private SlotView[] slots = new SlotView[UpgradeManager.MaxSlots];

    [Header("Stars")]
    [SerializeField] private Color starFilledColor = new(1f, 0.82f, 0.2f);
    [SerializeField] private Color starEmptyColor = new(0.2f, 0.2f, 0.25f);

    [Header("Pulse")]
    [SerializeField] private float pulseScale = 1.25f;
    [SerializeField] private float pulseDuration = 0.35f;

    private void OnEnable()
    {
        if (upgradeManager != null)
            upgradeManager.OnSlotChanged += HandleSlotChanged;
        RefreshAll();
    }

    private void OnDisable()
    {
        if (upgradeManager != null)
            upgradeManager.OnSlotChanged -= HandleSlotChanged;
    }

    private void HandleSlotChanged(int index)
    {
        RefreshAll();
        if (index >= 0 && index < slots.Length)
            slots[index].pulse = pulseDuration;
    }

    private void RefreshAll()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            SlotView view = slots[i];
            if (view == null)
                continue;

            WeaponBase weapon = upgradeManager != null && i < upgradeManager.Slots.Count
                ? upgradeManager.Slots[i]
                : null;

            bool filled = weapon != null;
            Sprite icon = filled && weapon.Data != null ? weapon.Data.icon : null;

            if (view.icon != null)
            {
                view.icon.sprite = icon;
                view.icon.enabled = icon != null;
            }
            if (view.levelText != null)
                view.levelText.text = filled ? weapon.Level.ToString() : "";
            if (view.infoGroup != null)
                view.infoGroup.SetActive(filled);
            if (view.stars != null)
            {
                int promo = filled ? weapon.PromotionCount : 0;
                for (int s = 0; s < view.stars.Length; s++)
                    if (view.stars[s] != null)
                        view.stars[s].color = s < promo ? starFilledColor : starEmptyColor;
            }
            if (view.emptyMark != null)
                view.emptyMark.SetActive(!filled);
        }
    }

    private void Update()
    {
        // 카드 선택 중(timeScale 0)에도 연출되도록 unscaled 시간 사용
        float dt = Time.unscaledDeltaTime;
        foreach (SlotView view in slots)
        {
            if (view == null || view.root == null)
                continue;

            if (view.pulse > 0f)
            {
                view.pulse = Mathf.Max(0f, view.pulse - dt);
                float t = 1f - view.pulse / pulseDuration;          // 0 -> 1
                float s = Mathf.Lerp(pulseScale, 1f, t * t);
                view.root.localScale = Vector3.one * s;
            }
            else if (view.root.localScale != Vector3.one)
            {
                view.root.localScale = Vector3.one;
            }
        }
    }
}
