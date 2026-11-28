using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상단 레벨바. 경험치가 오르면 바가 부드럽게 채워지고,
/// 레벨업 시에는 끝까지 찬 뒤 0부터 다시 이어서 채워진다.
/// </summary>
public class LevelBarUI : MonoBehaviour
{
    [Tooltip("Image Type = Filled, Fill Method = Horizontal 인 이미지")]
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text levelText;

    [Tooltip("클수록 빨리 따라감")]
    [SerializeField] private float fillSharpness = 10f;

    // 레벨 + 진행도 (예: 2.5 = 2레벨 50%)
    private float displayed;

    private void Start()
    {
        if (LevelSystem.Instance != null)
            displayed = LevelSystem.Instance.TotalProgress;
        Refresh();
    }

    private void Update()
    {
        LevelSystem levels = LevelSystem.Instance;
        if (levels == null)
            return;

        float target = levels.TotalProgress;
        if (!Mathf.Approximately(displayed, target))
        {
            // 카드 선택 중 timeScale = 0 이어도 바는 계속 움직이도록 unscaled 사용
            float t = 1f - Mathf.Exp(-fillSharpness * Time.unscaledDeltaTime);
            displayed = Mathf.Lerp(displayed, target, t);
            if (Mathf.Abs(target - displayed) < 0.001f)
                displayed = target;
            Refresh();
        }
    }

    private void Refresh()
    {
        int shownLevel = Mathf.FloorToInt(displayed);
        float fill = displayed - shownLevel;

        if (fillImage != null)
            fillImage.fillAmount = fill;

        if (levelText != null)
            levelText.text = $"Lv.{Mathf.Max(1, shownLevel)}";
    }
}
