using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 레벨업 카드 선택 화면.
///  - 카드: 마우스 클릭 또는 키보드 1/2/3
///  - 새로고침: 버튼 또는 키보드 R
///  - 카드를 고르면 카드들을 숨기고, 같은 패널 안의 5칸 슬롯(SlotBarUI)이 갱신되는 걸 잠깐 보여준 뒤 닫힌다.
/// 이 스크립트는 항상 켜져 있는 오브젝트에 붙이고, panel 만 켜고 끈다.
/// </summary>
public class CardSelectUI : MonoBehaviour
{
    [SerializeField] private UpgradeManager upgradeManager;
    [Tooltip("카드 선택 화면 전체 (어두운 배경, Level Up 헤더, 슬롯, 카드, 새로고침)")]
    [SerializeField] private GameObject panel;
    [SerializeField] private CardView[] cards = new CardView[3];

    [Header("Reroll")]
    [SerializeField] private Button rerollButton;
    [Tooltip("\"잔여 새로고침 횟수: 1/1\"")]
    [SerializeField] private TMP_Text rerollCountText;
    [SerializeField] private string rerollCountFormat = "잔여 새로고침 횟수: {0}/{1}";

    [Header("Hint")]
    [Tooltip("\"카드를 눌러서 뽑으세요\" (카드를 고른 뒤에는 숨김)")]
    [SerializeField] private GameObject hintObject;

    [Tooltip("창이 열린 직후 이 시간(실제 초) 동안은 입력 무시 - 연타로 잘못 고르는 것 방지")]
    [SerializeField] private float inputDelay = 0.25f;

    private float openedAt;
    private bool picked;

    private void Awake()
    {
        if (panel != null)
            panel.SetActive(false);
        if (rerollButton != null)
            rerollButton.onClick.AddListener(OnRerollClicked);
    }

    private void OnEnable()
    {
        if (upgradeManager == null)
            return;
        upgradeManager.OnShowChoices += Show;
        upgradeManager.OnCardSelected += HandleCardSelected;
        upgradeManager.OnHideChoices += Hide;
    }

    private void OnDisable()
    {
        if (upgradeManager == null)
            return;
        upgradeManager.OnShowChoices -= Show;
        upgradeManager.OnCardSelected -= HandleCardSelected;
        upgradeManager.OnHideChoices -= Hide;
    }

    private void Show(List<UpgradeManager.CardOption> options)
    {
        if (panel != null)
            panel.SetActive(true);

        picked = false;
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null)
                continue;
            if (i < options.Count)
                cards[i].Show(options[i], i + 1, OnCardClicked);
            else
                cards[i].Hide();
        }

        SetBottomVisible(true);
        RefreshReroll();
        openedAt = Time.unscaledTime;
    }

    private void HandleCardSelected(UpgradeManager.CardOption option)
    {
        // 카드는 숨기고 슬롯 갱신 연출만 보이게
        picked = true;
        foreach (CardView card in cards)
            if (card != null)
                card.Hide();
        SetBottomVisible(false);
    }

    private void Hide()
    {
        if (panel != null)
            panel.SetActive(false);
    }

    private void OnCardClicked(UpgradeManager.CardOption option)
    {
        if (picked || Time.unscaledTime - openedAt < inputDelay)
            return;
        upgradeManager.Select(option);
    }

    private void OnRerollClicked()
    {
        if (picked || Time.unscaledTime - openedAt < inputDelay)
            return;
        upgradeManager.Reroll(); // 성공하면 OnShowChoices -> Show 로 다시 그려짐
    }

    private void RefreshReroll()
    {
        int left = upgradeManager.RerollsLeft;
        if (rerollButton != null)
            rerollButton.interactable = left > 0;
        if (rerollCountText != null)
            rerollCountText.text = string.Format(rerollCountFormat, left, upgradeManager.MaxRerolls);
    }

    private void SetBottomVisible(bool visible)
    {
        if (rerollButton != null)
            rerollButton.gameObject.SetActive(visible);
        if (rerollCountText != null)
            rerollCountText.gameObject.SetActive(visible);
        if (hintObject != null)
            hintObject.SetActive(visible);
    }

    private void Update()
    {
        if (panel == null || !panel.activeSelf || picked)
            return;

        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;

        if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) ClickCard(0);
        else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) ClickCard(1);
        else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) ClickCard(2);
        else if (kb.rKey.wasPressedThisFrame) OnRerollClicked();
    }

    private void ClickCard(int index)
    {
        if (index < cards.Length && cards[index] != null && cards[index].gameObject.activeSelf)
            cards[index].Click();
    }
}
