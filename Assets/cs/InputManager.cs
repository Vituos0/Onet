using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class InputManager : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public LidarViewportRaycaster lidarRaycaster;

    // Lưu cell cuối cùng mỗi trackedId đã trigger
    // Reset khi tay nhấc lên (id biến mất)
    private Dictionary<int, PikachuCell> _lastTriggeredCell = new Dictionary<int, PikachuCell>();
    private HashSet<int> _lastFrameIds = new HashSet<int>();

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
    }

    void Update()
    {
        // Chuột: nhạy hoàn toàn
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            HandleInput(Mouse.current.position.ReadValue());

        if (lidarRaycaster == null) return;

        HashSet<int> currentIds = new HashSet<int>();

        foreach (var hit in lidarRaycaster.CurrentHits)
        {
            int id = hit.trackedId;
            currentIds.Add(id);

            PikachuCell cell = GetCellAtScreen(hit.screenPos);
            if (cell == null) continue;

            // Chỉ trigger nếu cell khác với lần trước của id này
            // (tay đang giữ 1 chỗ sẽ không trigger lại)
            if (_lastTriggeredCell.TryGetValue(id, out PikachuCell lastCell))
            {
                if (lastCell == cell) continue; // Cùng cell → bỏ qua
            }

            // ✅ Cell mới → trigger
            _lastTriggeredCell[id] = cell;
            ProcessCell(cell);
        }

        // Dọn id đã biến mất (tay nhấc lên) → reset để tap tiếp theo hoạt động
        foreach (var id in _lastFrameIds)
            if (!currentIds.Contains(id))
                _lastTriggeredCell.Remove(id);

        _lastFrameIds = currentIds;
    }

    private PikachuCell GetCellAtScreen(Vector2 screenPosition)
    {
        Vector2 worldPoint = mainCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, mainCamera.nearClipPlane));
        RaycastHit2D hit = Physics2D.Raycast(worldPoint, Vector2.zero);

        if (hit.collider == null) return null;
        PikachuCell cell = hit.collider.GetComponent<PikachuCell>();
        if (cell == null || cell.type == ItemType.None) return null;
        return cell;
    }

    private void ProcessCell(PikachuCell cell)
    {
        MatchController zone = cell.GetComponentInParent<MatchController>();
        if (zone != null) zone.ProcessSelection(cell);
    }

    public void HandleInput(Vector2 screenPosition)
    {
        PikachuCell cell = GetCellAtScreen(screenPosition);
        if (cell != null) ProcessCell(cell);
    }
}