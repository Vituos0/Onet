using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class ZoneScore : MonoBehaviour
{
    [Header("Dependencies")]
    public GridSpawner localGrid; // Link với GridSpawner để tự biết số lượng hình

    [Header("Score & Combo UI")]
    public TextMeshProUGUI scoreText;
    public GameObject comboGroup;
    //public TextMeshProUGUI comboText;
    public Image comboImage;
    public Image comboBarFill;

    [Header("Combo Sprites")]
    public Sprite[] comboSprites;

    [Header("Medal UI (Hiệu ứng Win)")]
    public GameObject medalGroup;     // Chứa ảnh huy chương
    public Image medalImage;          // Hiển thị Vàng/Bạc/Đồng
    public Sprite goldMedal, silverMedal, bronzeMedal; // Kéo 3 ảnh huy chương vào đây

    [Header("Data")]
    public int pointsPerMatch = 100;
    public float comboDuration = 2f;
    public int bonusPointsPerCombo = 50;

    [Header("Animation Settings")]
    public float punchDuration = 0.3f;
    public float scorePunchForce = 0.3f;
    public float comboPunchForce = 0.6f;

    public int currentScore = 0;
    private int currentCombo = 0;
    private float comboTimer = 0f;

    [Header("Combo VFX")]
    public GameObject comboVfxPrefab;

    // --- BIẾN WIN CONDITION ---
    private int totalPairsToWin;
    private int matchedPairs = 0;
    private bool hasFinished = false;

    void Start()
    {
        UpdateScoreUI();
        if (comboGroup != null) comboGroup.SetActive(false);
        if (medalGroup != null) medalGroup.SetActive(false);

        // Tự động tính số cặp cần ăn để thắng
        if (localGrid != null)
        {
            totalPairsToWin = (localGrid.rows * localGrid.cols) / 2;
        }
    }

    void Update()
    {
        if (currentCombo > 0 && !hasFinished)
        {
            comboTimer -= Time.deltaTime;

            if (comboBarFill != null)
            {
                comboBarFill.fillAmount = comboTimer / comboDuration;
            }

            if (comboTimer <= 0)
            {
                ResetCombo();
            }
        }
    }

    public void RecordMatch()
    {
        if (hasFinished) return; // Đã thắng rồi thì không tính nữa

        // 1. Tính điểm & Combo 
        currentCombo++;
        comboTimer = comboDuration;
        int earnedPoints = pointsPerMatch + (currentCombo > 1 ? bonusPointsPerCombo * (currentCombo - 1) : 0);
        currentScore += earnedPoints;

        UpdateScoreUI();
        UpdateComboUI();

        // 2. Kiểm tra điều kiện Thắng (Win Condition)
        matchedPairs++;
        if (matchedPairs >= totalPairsToWin)
        {
            TriggerWinState();
        }
    }

    private void TriggerWinState()
    {
        hasFinished = true;
        ResetCombo(); // Tắt combo đi

        // Xin Trọng tài cấp Rank
        if (GameReferee.Instance != null)
        {
            int myRank = GameReferee.Instance.ClaimRank();

            // --- [MỚI] THÊM LOGIC CỘNG ĐIỂM THƯỞNG KHI VỀ ĐÍCH ---
            int bonus = 0;
            if (myRank == 1) bonus = 400;
            else if (myRank == 2) bonus = 200;
            else if (myRank == 3) bonus = 100;

            if (bonus > 0)
            {
                currentScore += bonus;
                UpdateScoreUI(); // Gọi lại hàm này để điểm nảy lên bần bật
                Debug.Log($"[{gameObject.name}] VỀ ĐÍCH Hạng {myRank} (+{bonus}đ). Tổng: {currentScore}");
            }
            // ----------------------------------------------------

            ShowMedal(myRank);
        }
        else
        {
            Debug.LogError("Chưa có GameReferee trên Scene!");
        }
    }

    private void ShowMedal(int rank)
    {
        if (medalGroup == null || medalImage == null) return;

        // Chọn ảnh theo thứ hạng
        if (rank == 1) medalImage.sprite = goldMedal;
        else if (rank == 2) medalImage.sprite = silverMedal;
        else medalImage.sprite = bronzeMedal;

        medalGroup.SetActive(true);

        // HIỆU ỨNG DOTWEEN CHO HUY CHƯƠNG (Nổ bung ra và lắc lư)
        medalGroup.transform.localScale = Vector3.zero;

        Sequence medalSequence = DOTween.Sequence();
        // 1. Phóng to nảy lên (Overshoot)
        medalSequence.Append(medalGroup.transform.DOScale(Vector3.one, 0.6f).SetEase(Ease.OutBack));
        // 2. Lắc qua lắc lại (Juice)
        medalSequence.Join(medalGroup.transform.DOPunchRotation(new Vector3(0, 0, 30), 1f, 6, 1));
    }

    // ==========================================
    // CÁC HÀM BỊ MẤT ĐÃ ĐƯỢC KHÔI PHỤC
    // ==========================================
    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = $"ĐIỂM: {currentScore}";

            // ANIMATION ĐIỂM
            scoreText.transform.DOKill();
            scoreText.transform.localScale = Vector3.one;
            scoreText.transform.DOPunchScale(new Vector3(scorePunchForce, scorePunchForce, 0), punchDuration, 5, 1);
        }
    }
    private void UpdateComboUI()
    {
        if (currentCombo < 2)
        {
            // Ẩn combo nếu chưa đủ 2
            if (comboGroup != null && comboGroup.activeSelf)
                HideCombo();
            return;
        }

        // ✅ Chọn sprite theo combo count
        Sprite targetSprite = GetComboSprite(currentCombo);
        if (targetSprite == null) return;

        // ✅ Hiện group nếu đang ẩn
        if (comboGroup != null) comboGroup.SetActive(true);

        // ✅ Đổi sprite
        if (comboImage != null) comboImage.sprite = targetSprite;

        // ✅ DOTween: kill tween cũ → reset scale → nảy lên
        comboImage.transform.DOKill();
        comboImage.transform.localScale = Vector3.zero;
        comboImage.transform
            .DOScale(Vector3.one, 0.4f)
            .SetEase(Ease.OutBack);

        // ✅ Thêm punch rotation cho vui
        comboImage.transform
            .DOPunchRotation(new Vector3(0, 0, 15f), 0.4f, 5, 0.5f);

        // ✅ Spawn VFX tại vị trí combo image
        if (comboVfxPrefab != null && comboImage != null)
        {
            Vector3 spawnPos = comboImage.transform.position;
            GameObject vfx = Instantiate(comboVfxPrefab, spawnPos, Quaternion.identity);
            Destroy(vfx, 2f);
        }
    }

    private Sprite GetComboSprite(int combo)
    {
        // combo 2 → index 0, combo 3 → index 1, ... combo 10 → index 8
        int index = Mathf.Clamp(combo - 2, 0, comboSprites.Length - 1);
        return comboSprites[index];
    }

    private void HideCombo()
    {
        if (comboGroup == null) return;

        comboImage.transform.DOKill();
        comboImage.transform
            .DOScale(Vector3.zero, 0.2f)
            .SetEase(Ease.InBack)
            .OnComplete(() => comboGroup.SetActive(false));
    }

    // Sửa ResetCombo() gọi HideCombo thay vì logic cũ:
    private void ResetCombo()
    {
        currentCombo = 0;
        HideCombo();
    }

    public void AddBonusScore(int bonus)
    {
        currentScore += bonus;
        UpdateScoreUI();
    }
    //private void UpdateComboUI()
    //{
    //    if (currentCombo > 1)
    //    {
    //        if (comboGroup != null)
    //        {
    //            comboGroup.SetActive(true);
    //        }

    //        if (comboText != null)
    //        {
    //            comboText.text = $"COMBO x{currentCombo}!";

    //            // ANIMATION COMBO
    //            comboText.transform.DOKill();
    //            comboText.transform.localScale = Vector3.one;
    //            comboText.transform.DOPunchScale(new Vector3(comboPunchForce, comboPunchForce, 0), punchDuration, 8, 1);

    //            comboText.color = Color.red;
    //            comboText.DOColor(Color.yellow, punchDuration);
    //        }
    //    }
    //}

    //private void ResetCombo()
    //{
    //    currentCombo = 0;

    //    // Anim tắt Combo: Thu nhỏ về 0 rồi mới tắt Group
    //    if (comboGroup != null && comboGroup.activeSelf)
    //    {
    //        if (comboText != null)
    //        {
    //            comboText.transform.DOKill();
    //            comboText.transform.DOScale(Vector3.zero, 0.2f).OnComplete(() =>
    //            {
    //                comboGroup.SetActive(false);
    //            });
    //        }
    //        else
    //        {
    //            comboGroup.SetActive(false);
    //        }
    //    }
    //}
}