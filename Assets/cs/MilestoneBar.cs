using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;

[System.Serializable]
public class MilestoneData
{
    public int requiredScore;      // Điểm cần đạt
    public int bonusPoints;        // Điểm thưởng khi đạt mốc
    public Sprite milestoneSprite; // Icon trên thanh
    public GameObject rewardVfxPrefab; // VFX popup khi đạt
}

public class MilestoneBar : MonoBehaviour
{
    [Header("Milestones")]
    public MilestoneData[] milestones; // 3 mốc

    [Header("UI References")]
    public Image barFill;                    // Thanh fill
    public RectTransform[] milestoneIcons;   // 3 icon pin trên thanh
    public Image[] milestoneIconImages;      // Image của từng icon

    [Header("Popup")]
    public GameObject popupPanel;            // Panel popup khi đạt mốc
    public Image popupIcon;                  // Icon trong popup
    public TextMeshProUGUI popupScoreText;   // "+400 điểm!"
    public float popupDuration = 2f;

    [Header("Settings")]
    public int maxScore = 1200; // Điểm tương ứng full thanh

    [Header("Dependencies")]
    public ZoneScore zoneScore; // Link tới ZoneScore

    private bool[] _milestoneReached;
    private int _lastScore = 0;

    void Start()
    {
        _milestoneReached = new bool[milestones.Length];
        if (popupPanel != null) popupPanel.SetActive(false);
        if (barFill != null) barFill.fillAmount = 0f;

        // ✅ Chờ Canvas layout xong mới tính vị trí
        StartCoroutine(SetupMilestonePositions());
    }

    private IEnumerator SetupMilestonePositions()
    {
        yield return new WaitForEndOfFrame();

        // ✅ Đọc từ RectTransform của chính BarBackground (parent của các pin)
        // thay vì BarFill
        RectTransform barRect = milestoneIcons[0].parent.GetComponent<RectTransform>();
        float barWidth = barRect.rect.width;

        Debug.Log($"[MilestoneBar] barWidth = {barWidth}");

        for (int i = 0; i < milestones.Length; i++)
        {
            if (i >= milestoneIcons.Length || milestoneIcons[i] == null) continue;

            float pct = (float)milestones[i].requiredScore / maxScore;

            // ✅ Tính từ left edge: offset = -barWidth/2 + pct * barWidth
            float posX = -barWidth / 2f + pct * barWidth;

            milestoneIcons[i].anchoredPosition = new Vector2(posX, milestoneIcons[i].anchoredPosition.y);

            Debug.Log($"[MilestoneBar] Icon {i} → pct={pct:F2} posX={posX:F1}");
        }
    }

    void Update()
    {
        if (zoneScore == null) return;
        int currentScore = zoneScore.currentScore;
        if (currentScore == _lastScore) return;
        _lastScore = currentScore;

        // ✅ Update fill thanh
        float fillPct = Mathf.Clamp01((float)currentScore / maxScore);
        barFill.DOFillAmount(fillPct, 0.3f).SetEase(Ease.OutQuad);

        // ✅ Kiểm tra từng mốc
        for (int i = 0; i < milestones.Length; i++)
        {
            if (_milestoneReached[i]) continue;
            if (currentScore >= milestones[i].requiredScore)
            {
                _milestoneReached[i] = true;
                OnMilestoneReached(i);
            }
        }
    }

    private void OnMilestoneReached(int index)
    {
        MilestoneData milestone = milestones[index];

        // ✅ Cộng điểm thưởng
        zoneScore.AddBonusScore(milestone.bonusPoints);

        // ✅ Animation icon đạt mốc
        if (milestoneIcons[index] != null)
        {
            milestoneIcons[index].DOKill();
            milestoneIcons[index]
                .DOPunchScale(Vector3.one * 0.5f, 0.5f, 5, 0.5f);

            // Đổi màu icon thành vàng sáng
            if (milestoneIconImages[index] != null)
                milestoneIconImages[index]
                    .DOColor(Color.yellow, 0.3f);
        }

        // ✅ Spawn VFX
        if (milestone.rewardVfxPrefab != null)
        {
            Vector3 spawnPos = milestoneIcons[index].position;
            GameObject vfx = Instantiate(milestone.rewardVfxPrefab, spawnPos, Quaternion.identity);
            Destroy(vfx, 2f);
        }

        // ✅ Hiện popup
        StartCoroutine(ShowPopup(milestone));
    }

    private IEnumerator ShowPopup(MilestoneData milestone)
    {
        if (popupPanel == null) yield break;

        // Setup popup
        if (popupIcon != null && milestone.milestoneSprite != null)
            popupIcon.sprite = milestone.milestoneSprite;
        if (popupScoreText != null)
            popupScoreText.text = $"+{milestone.bonusPoints} ĐIỂM!";

        // Hiện popup với anim nảy lên
        popupPanel.SetActive(true);
        popupPanel.transform.localScale = Vector3.zero;
        popupPanel.transform
            .DOScale(Vector3.one, 0.4f)
            .SetEase(Ease.OutBack);

        yield return new WaitForSeconds(popupDuration);

        // Ẩn popup
        popupPanel.transform
            .DOScale(Vector3.zero, 0.3f)
            .SetEase(Ease.InBack)
            .OnComplete(() => popupPanel.SetActive(false));
    }
}