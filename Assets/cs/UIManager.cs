using UnityEngine;
using UnityEngine.UI;
using DG.Tweening; // Sử dụng DOTween cho hiệu ứng mờ ảo

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("UI References")]
    public Image backgroundImage;

    [Header("Settings")]
    public float fadeDuration = 0.5f; // Thời gian chuyển cảnh

    void Awake() => Instance = this;

    // Hàm gọi để đổi background với hiệu ứng Crossfade
    public void ChangeBackground(Sprite newBg)
    {
        // Bỏ qua nếu không có ảnh mới hoặc ảnh đang giống hệt ảnh cũ
        if (newBg == null || backgroundImage.sprite == newBg) return;

        // Dùng DOTween để làm mờ ảnh cũ -> đổi Sprite -> hiện rõ ảnh mới
        backgroundImage.DOKill(); // Dừng các hiệu ứng đang chạy (nếu spam click)

        backgroundImage.DOFade(0.5f, fadeDuration / 2f).OnComplete(() =>
        {
            backgroundImage.sprite = newBg;
            backgroundImage.DOFade(1f, fadeDuration / 2f);
        });
    }
}