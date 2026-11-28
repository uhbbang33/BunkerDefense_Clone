using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 카드 1장의 표시. CardSelectUI 가 내용을 채운다.
///
/// 레이아웃 (위에서 아래로):
///   [레벨 뱃지]        [신규 라벨]
///          [아이콘]
///           이름          (강화: "피해 강화" / 신규: "제우스")
///           설명
/// </summary>
[RequireComponent(typeof(Button))]
public class CardView : MonoBehaviour
{
    [Tooltip("좌상단 레벨 뱃지 숫자")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;

    [Tooltip("유닛 획득 카드일 때만 켜질 오브젝트 (상단 '신규' 라벨)")]
    [SerializeField] private GameObject newTag;
    [Tooltip("진급카드일 때만 켜질 오브젝트 (테두리 강조 등, 선택)")]
    [SerializeField] private GameObject promotionMark;
    [Tooltip("키보드 단축키 표시 (선택, PC용)")]
    [SerializeField] private TMP_Text hotkeyText;

    private Button button;
    private UpgradeManager.CardOption option;
    private Action<UpgradeManager.CardOption> onClick;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(Click);
    }

    public void Show(UpgradeManager.CardOption cardOption, int hotkey, Action<UpgradeManager.CardOption> clickHandler)
    {
        option = cardOption;
        onClick = clickHandler;
        gameObject.SetActive(true);

        if (levelText != null)
            levelText.text = cardOption.Level.ToString();
        if (nameText != null)
            nameText.text = cardOption.Name;
        if (descriptionText != null)
            descriptionText.text = cardOption.Description;

        if (iconImage != null)
        {
            Sprite icon = cardOption.Icon;
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }

        if (newTag != null)
            newTag.SetActive(cardOption.IsNewWeapon);
        if (promotionMark != null)
            promotionMark.SetActive(cardOption.IsPromotion);
        if (hotkeyText != null)
            hotkeyText.text = hotkey.ToString();
    }

    public void Hide()
    {
        option = null;
        gameObject.SetActive(false);
    }

    public void Click()
    {
        if (option != null)
            onClick?.Invoke(option);
    }
}
