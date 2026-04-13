using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class GridSpawner : MonoBehaviour
{
    

    [Header("Grid Config")]
    public int rows = 8;
    public int cols = 12;
    [Tooltip("Kích thước sẽ tự động tính dựa trên Prefab")]
    public Vector2 cellSize;
    public Vector2 spacing = new Vector2(0f, 0f);
    public bool autoCalculateCellSize = false;

    [Header("Assets")]
    public GameObject cellPrefab;
    public List<ItemData> itemDatabase;

    [SerializeField] private MatchController matchController;



    private PikachuCell[,] board;

    

    void Start()
    {
        // Bỏ các dòng check Mirror Network
        AutoCalculateCellSize();
        GenerateGrid();
    }

    //void OnEnable()
    //{
    //    // Chỉ chạy nếu Role hiện tại đã được xác nhận là Host
    //    if (RoleManager.Instance != null && RoleManager.Instance.currentRole == MachineRole.Host)
    //    {
    //        // Thêm check if board == null để tránh việc lỡ tay tắt/bật lại HostSystem làm sinh ra bàn cờ lần 2
    //        if (board == null)
    //        {
    //            AutoCalculateCellSize();
    //            GenerateGrid();
    //            Debug.Log("[GridManager] Bàn cờ đã được sinh thành công!");
    //        }
    //    }
    //}

    // Tự động đo lường kích thước
    private void AutoCalculateCellSize()
    {
        //  Chỉ auto calculate nếu bật toggle
        if (!autoCalculateCellSize) return;

        if (itemDatabase != null && itemDatabase.Count > 0 && itemDatabase[0].icon != null)
            cellSize = itemDatabase[0].icon.bounds.size;
        else
            cellSize = new Vector2(1f, 1f);
    }

    private Vector3 CalculateStartPosition()
    {
        float totalWidth = (cols + 2) * cellSize.x + (cols + 1) * spacing.x;
        float totalHeight = (rows + 2) * cellSize.y + (rows + 1) * spacing.y;
        return new Vector3(-totalWidth / 2f + cellSize.x / 2f, totalHeight / 2f - cellSize.y / 2f, 0);
    }

    void GenerateGrid()
    {
        List<ItemType> typeList = new List<ItemType>();
        int totalPairs = (rows * cols) / 2;
        for (int i = 0; i < totalPairs; i++)
        {
            ItemType randomType = itemDatabase[Random.Range(0, itemDatabase.Count)].type;
            typeList.Add(randomType); typeList.Add(randomType);
        }
        typeList = typeList.OrderBy(x => System.Guid.NewGuid()).ToList();

        board = new PikachuCell[rows + 2, cols + 2];
        Vector3 startPos = CalculateStartPosition();
        int typeIndex = 0;

        for (int r = 0; r < rows + 2; r++)
        {
            for (int c = 0; c < cols + 2; c++)
            {
                // THÊM transform.position VÀO ĐỂ BÀN CỜ ĐI THEO OBJECT CHA
                Vector3 pos = transform.position + new Vector3(
                    startPos.x + (c * (cellSize.x + spacing.x)),
                    startPos.y - (r * (cellSize.y + spacing.y)),
                    0);

               

                PikachuCell cell = Instantiate(cellPrefab, pos, Quaternion.identity, transform).GetComponent<PikachuCell>();

                if (r == 0 || r == rows + 1 || c == 0 || c == cols + 1)
                {
                    cell.Setup(r, c, ItemType.None, null);
                    cell.SetEmpty();
                }
                else
                {
                    ItemType currentType = typeList[typeIndex++];
                    Sprite icon = itemDatabase.Find(x => x.type == currentType).icon;
                    cell.Setup(r, c, currentType, icon);
                }
                //SpriteRenderer iconRenderer = cell.transform.GetChild(1).GetComponent<SpriteRenderer>();
                //if (iconRenderer != null)
                //{
                //    iconRenderer.sortingOrder = c;
                //    iconRenderer.sortingOrder += r * (cols + 2);
                //}
                board[r, c] = cell;
            }
        }
    }

    // --- CÁC PHẦN ĐƯỢC THÊM/SỬA ---

    // Expose board ra để MatchController có thể đọc được dữ liệu
    public PikachuCell GetCell(int x, int y)
    {
        if (x >= 0 && x < rows + 2 && y >= 0 && y < cols + 2)
            return board[x, y];
        return null;
    }

    public void SelectCell(PikachuCell cell)
    {
        // Chuyển việc xử lý logic sang cho MatchController
        if (matchController != null)
        {
            matchController.ProcessSelection(cell);
        }
    }
}