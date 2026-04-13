using DG.Tweening; 
using UnityEngine;

public class PikachuCell : MonoBehaviour
{
    public int x, y;
    public ItemType type;

    [Header("Renderers")]
    [SerializeField] private SpriteRenderer iconRenderer;
   // [SerializeField] private SpriteRenderer backgroundRenderer;
    [SerializeField] private GameObject matchVfxPrefab;

    [Header("VFX Settings")]
    [SerializeField] private float vfxScaleMultiplier = 1f; // Chỉnh to/nhỏ
    [SerializeField] private Color vfxColor = Color.white;  // Chỉnh màu

    private Vector3 originalScale; // Lưu kích thước gốc để scale cho chuẩn
    private bool isBeingReused = false;
    //public void Setup(int x, int y, ItemType type, Sprite sprite)
    //{
    //    this.x = x;
    //    this.y = y;
    //    this.type = type;

    //    isBeingReused = true;
    //    transform.DOKill(complete: false);
    //    if (sprite != null)
    //    {
    //        this.iconRenderer.sprite = sprite;
    //        BoxCollider2D col = GetComponent<BoxCollider2D>();
    //        if (col != null) col.size = this.iconRenderer.sprite.bounds.size;
    //    }

    //    if (iconRenderer != null) iconRenderer.enabled = true;
    //    if (backgroundRenderer != null) backgroundRenderer.enabled = true;
    //    Collider2D col2 = GetComponent<Collider2D>();
    //    if (col2 != null) col2.enabled = true;

    //    // Lưu lại scale ban đầu của Prefab
    //    originalScale = transform.localScale;
    //    gameObject.name = $"Cell_{x}_{y}_{type}";
    //}
    public void Setup(int x, int y, ItemType type, Sprite sprite)
    {
        this.x = x;
        this.y = y;
        this.type = type;

        isBeingReused = true;
        transform.DOKill(complete: false);

        if (sprite != null)
        {
            this.iconRenderer.sprite = sprite;
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.size = this.iconRenderer.sprite.bounds.size;
        }

        if (iconRenderer != null) iconRenderer.enabled = true;
      //  if (backgroundRenderer != null) backgroundRenderer.enabled = true;
        Collider2D col2 = GetComponent<Collider2D>();
        if (col2 != null) col2.enabled = true;

        // ✅ Reset scale cứng trước khi lưu originalScale
        transform.localScale = Vector3.one;
        originalScale = Vector3.one; // ✅ Lưu cứng, không đọc từ transform

        gameObject.name = $"Cell_{x}_{y}_{type}";

        // ✅ Reset flag sau khi setup xong
        isBeingReused = false;
    }

    // --- CÁC HÀM ANIMATION BẰNG DOTWEEN ---

    public void PlaySelectAnim()
    {
        transform.DOKill(); // Ngắt các anim cũ nếu đang chạy dở để tránh giật lag
        // Phóng to lên 1.15 lần trong 0.2s với gia tốc giảm dần (OutQuad)
        transform.DOScale(originalScale * 1.15f, 0.2f).SetEase(Ease.OutQuad);
    }

    public void PlayDeselectAnim()
    {
        transform.DOKill();
        // Trả về kích thước gốc
        transform.DOScale(originalScale, 0.2f).SetEase(Ease.OutQuad);
    }

    public void PlayMatchAnim()
    {
        transform.DOKill();
        isBeingReused = false;

        Vector3 worldScale = transform.lossyScale;

        transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack).OnComplete(() =>
        {
            if (isBeingReused) return;
            if (matchVfxPrefab != null)
            {
                GameObject vfx = Instantiate(matchVfxPrefab, transform.position, Quaternion.identity);
                vfx.transform.localScale = worldScale * vfxScaleMultiplier; // ✅ Nhân thêm multiplier

                // ✅ Đổi màu particle nếu có
                ParticleSystem ps = vfx.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    var main = ps.main;
                    main.startColor = vfxColor;
                }

                Destroy(vfx, 2f);
            }
            SetEmpty();
            transform.localScale = originalScale;
        });
    }

    public void SetEmpty()
    {
        this.type = ItemType.None;
        if (iconRenderer != null) iconRenderer.enabled = false;
      //  if (backgroundRenderer != null) backgroundRenderer.enabled = false;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
    }
}