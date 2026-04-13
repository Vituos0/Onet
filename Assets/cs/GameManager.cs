using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement; // Bắt buộc để Load Scene
using DG.Tweening; // Để dọn rác DOTween

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Restart Settings")]
    public TextMeshProUGUI countdownText; // Chữ hiển thị đếm ngược 30s
    public float autoRestartDelay = 30f;  // Thời gian chờ

    void Awake()
    {
        // Singleton cơ bản để các class khác dễ dàng gọi
        Instance = this;
    }

    // Hàm này sẽ được Trọng tài gọi khi đã trao giải xong
    public void StartGameOverCountdown()
    {
        if (countdownText != null) countdownText.gameObject.SetActive(true);
        StartCoroutine(AutoRestartCoroutine());
    }

    private IEnumerator AutoRestartCoroutine()
    {
        float timeLeft = autoRestartDelay;
        while (timeLeft > 0)
        {
            if (countdownText != null)
            {
                countdownText.text = $"Tự động chơi lại sau {timeLeft}s";
            }
            yield return new WaitForSeconds(1f);
            timeLeft--;
        }

        // Hết giờ thì tự động gọi hàm Restart
        RestartGame();
    }

    // Hàm này dùng cho cả Auto (hết giờ) và Manual (người chơi bấm nút)
    public void RestartGame()
    {
        Debug.Log("[GameManager] Đang dọn dẹp và Restart lại game...");

        // CỰC KỲ QUAN TRỌNG: Dọn sạch hiệu ứng DOTween để tránh lỗi Memory Leak
        DOTween.KillAll();

        // Load lại Scene hiện tại bằng tên của nó
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}