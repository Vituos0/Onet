using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using DG.Tweening;

public class MatchController : MonoBehaviour
{
    

    [Header("Dependencies")]
    public GridSpawner localGrid;
    public ZoneScore zoneScore;

    [Header("Effects")]
    public LineRenderer lineRenderer;
    public float lineVisibleTime = 0.3f; // Thời gian hiển thị tia laser/đường nối

    private PikachuCell firstSelected;


    void Start()
    {
        if (lineRenderer != null) lineRenderer.positionCount = 0;

        // ✅ Thêm dòng này: kiểm tra ngay khi game bắt đầu
        StartCoroutine(CheckOnStart());
    }

    // Chờ GridSpawner spawn xong mới check
    private IEnumerator CheckOnStart()
    {
        yield return new WaitForSeconds(1f); // chờ 1 frame để grid kịp khởi tạo
        CheckAndShuffleIfNeeded();
    }

    // Hàm nhận tín hiệu khi người chơi click vào Cell
    // Cập nhật hàm ProcessSelection
    public void ProcessSelection(PikachuCell cell)
    {
        if (firstSelected == null)
        {
            firstSelected = cell;
            firstSelected.PlaySelectAnim(); // Chơi anim khi chọn ô đầu tiên
            Debug.Log($"Đã chọn ô 1: {cell.name}");
        }
        else
        {
            if (firstSelected == cell)
            {
                // Click lại chính ô đó -> Bỏ chọn
                firstSelected.PlayDeselectAnim();
                firstSelected = null;
                return;
            }

            cell.PlaySelectAnim(); // Chơi anim cho ô thứ 2 vừa click

            // 1. Kiểm tra có cùng loại không
            if (firstSelected.type == cell.type)
            {
                // 2. Chạy thuật toán tìm đường
                List<Vector3> pathPoints = FindPath(firstSelected, cell);

                if (pathPoints != null)
                {
                    Debug.Log("Match thành công! Đang vẽ đường...");
                    StartCoroutine(DrawLineAndClearCells(pathPoints, firstSelected, cell));

         
                    // 2. GỌI HÀM GHI NHẬN MATCH Ở ĐÂY
                    if (zoneScore != null)
                    {
                        zoneScore.RecordMatch();
                    }
                }
                else
                {
                    StartCoroutine(DeselectDelay(firstSelected, cell));
                }
            }
            else
            {
                // Khác loại -> Bỏ chọn
                StartCoroutine(DeselectDelay(firstSelected, cell));
            }

            firstSelected = null;
        }
    }

    // Helper: Chờ một chút để user kịp nhìn thấy anim chọn ô 2, sau đó mới bỏ chọn cả hai
    private IEnumerator DeselectDelay(PikachuCell c1, PikachuCell c2)
    {
        yield return new WaitForSeconds(0.2f);
        c1.PlayDeselectAnim();
        c2.PlayDeselectAnim();
    }

    // Cập nhật Coroutine vẽ đường
    private IEnumerator DrawLineAndClearCells(List<Vector3> points, PikachuCell c1, PikachuCell c2)
    {
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = points.Count;
            lineRenderer.SetPositions(points.ToArray());
        }

        yield return new WaitForSeconds(lineVisibleTime);

        if (lineRenderer != null) lineRenderer.positionCount = 0;

        // THAY VÌ GỌI SetEmpty(), TA GỌI ANIMATION ĂN ĐIỂM
        c1.PlayMatchAnim();
        c2.PlayMatchAnim();

        // --- BỔ SUNG 2 DÒNG NÀY ĐỂ DIỆT "BÓNG MA" ---
        // Biến ô này thành ô trống hoàn toàn trong não bộ của thuật toán
        c1.type = ItemType.None;
        c2.type = ItemType.None;
        // --------------------------------------------

        // Chờ animation xóa hình chạy xong (tầm 0.3s)
        yield return new WaitForSeconds(0.3f);

        // KIỂM TRA ĐẢO LƯỚI Ở ĐÂY
        CheckAndShuffleIfNeeded();
    }
  
    

    // ==========================================
    // THUẬT TOÁN TÌM ĐƯỜNG BFS (MAX 2 KHÚC CUA)
    // ==========================================
    private List<Vector3> FindPath(PikachuCell start, PikachuCell end)
    {
        GridSpawner grid = localGrid;
        int maxRows = grid.rows + 2;
        int maxCols = grid.cols + 2;

        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        Queue<PathNode> queue = new Queue<PathNode>();

        // Mảng lưu số lần cua tối thiểu tại mỗi tọa độ và hướng đi
        int[,,] minTurns = new int[maxRows, maxCols, 4];
        for (int r = 0; r < maxRows; r++)
            for (int c = 0; c < maxCols; c++)
                for (int d = 0; d < 4; d++)
                    minTurns[r, c, d] = int.MaxValue;

        // Bắt đầu quét từ ô start ra 4 hướng
        for (int i = 0; i < 4; i++)
        {
            queue.Enqueue(new PathNode
            {
                x = start.x,
                y = start.y,
                dir = i,
                turns = 0,
                path = new List<Vector3> { start.transform.position }
            });
            minTurns[start.x, start.y, i] = 0;
        }

        List<Vector3> bestPath = null;

        while (queue.Count > 0)
        {
            PathNode curr = queue.Dequeue();
            Vector2Int currentDir = directions[curr.dir];

            int nextX = curr.x + currentDir.x;
            int nextY = curr.y + currentDir.y;

            // Phóng tia thẳng cho đến khi đụng vật cản hoặc tường biên
            while (nextX >= 0 && nextX < maxRows && nextY >= 0 && nextY < maxCols)
            {
                PikachuCell nextCell = grid.GetCell(nextX, nextY);
                if (nextCell == null) break;

                List<Vector3> newPath = new List<Vector3>(curr.path);
                newPath.Add(nextCell.transform.position);

                // Nếu chạm đúng ô đích
                if (nextX == end.x && nextY == end.y)
                {
                    if (bestPath == null || newPath.Count < bestPath.Count)
                    {
                        bestPath = newPath;
                    }
                    break;
                }

                // Nếu đụng phải ô vật cản (có hình) thì tia thẳng này bị chặn lại
                if (nextCell.type != ItemType.None) break;

                // Nếu là ô trống, thử rẽ sang 2 hướng vuông góc (chỉ khi chưa quá 2 khúc cua)
                if (curr.turns < 2)
                {
                    for (int newDir = 0; newDir < 4; newDir++)
                    {
                        if (newDir != curr.dir && newDir != GetOppositeDirection(curr.dir))
                        {
                            if (curr.turns + 1 < minTurns[nextX, nextY, newDir])
                            {
                                minTurns[nextX, nextY, newDir] = curr.turns + 1;
                                queue.Enqueue(new PathNode
                                {
                                    x = nextX,
                                    y = nextY,
                                    dir = newDir,
                                    turns = curr.turns + 1,
                                    path = newPath
                                });
                            }
                        }
                    }
                }

                // Tiếp tục phóng tia thẳng theo hướng hiện tại
                nextX += currentDir.x;
                nextY += currentDir.y;
            }
        }

        return bestPath;
    }

    private int GetOppositeDirection(int dir)
    {
        if (dir == 0) return 1; // Lên -> Xuống
        if (dir == 1) return 0; // Xuống -> Lên
        if (dir == 2) return 3; // Trái -> Phải
        return 2;               // Phải -> Trái
    }

    private struct PathNode
    {
        public int x, y;
        public int dir;
        public int turns;
        public List<Vector3> path;
    }
    // ==========================================
    // HỆ THỐNG ĐẢO LƯỚI (SHUFFLE)
    // ==========================================
    public void CheckAndShuffleIfNeeded()
    {
        // Nếu thuật toán báo không còn đường đi -> Tiến hành đảo
        if (!HasValidMatch())
        {
            Debug.Log($"[{gameObject.name}] DEADLOCK! Không còn đường đi. Đang đảo lưới...");
            StartCoroutine(ShuffleBoardCoroutine());
        }
    }

    private bool HasValidMatch()
    {
        GridSpawner grid = localGrid;
        List<PikachuCell> activeCells = new List<PikachuCell>();

        // 1. Thu thập tất cả các ô còn hình trên bàn cờ
        for (int r = 1; r <= grid.rows; r++)
        {
            for (int c = 1; c <= grid.cols; c++)
            {
                PikachuCell cell = grid.GetCell(r, c);
                if (cell != null && cell.type != ItemType.None)
                {
                    activeCells.Add(cell);
                }
            }
        }

        // Nếu hết hình (đã win) thì coi như không bị kẹt
        if (activeCells.Count == 0) return true;

        // 2. Nhóm các ô theo Type để tối ưu hiệu suất (Chỉ tìm đường giữa các ô giống nhau)
        var groupedCells = activeCells.GroupBy(c => c.type).ToList();

        foreach (var group in groupedCells)
        {
            List<PikachuCell> cells = group.ToList();

            // Duyệt từng cặp trong nhóm xem có nối được không
            for (int i = 0; i < cells.Count - 1; i++)
            {
                for (int j = i + 1; j < cells.Count; j++)
                {
                    if (FindPath(cells[i], cells[j]) != null)
                    {
                        return true; // Chỉ cần tìm thấy 1 cặp ăn được là game vẫn tiếp tục
                    }
                }
            }
        }

        return false; // Quét sạch sành sanh mà không có đường nào -> Chắc chắn kẹt
    }

    //private IEnumerator ShuffleBoardCoroutine()
    //{
    //    GridSpawner grid = localGrid;
    //    List<PikachuCell> activeCells = new List<PikachuCell>();
    //    List<ItemType> types = new List<ItemType>();

    //    // Gom data các ô hiện tại
    //    for (int r = 1; r <= grid.rows; r++)
    //    {
    //        for (int c = 1; c <= grid.cols; c++)
    //        {
    //            PikachuCell cell = grid.GetCell(r, c);
    //            if (cell != null && cell.type != ItemType.None)
    //            {
    //                activeCells.Add(cell);
    //                types.Add(cell.type);
    //            }
    //        }
    //    }

    //    // Thuật toán Fisher-Yates xáo trộn ngẫu nhiên mảng các "Loại" hình
    //    System.Random rng = new System.Random();
    //    int n = types.Count;
    //    while (n > 1)
    //    {
    //        n--;
    //        int k = rng.Next(n + 1);
    //        ItemType value = types[k];
    //        types[k] = types[n];
    //        types[n] = value;
    //    }

    //    // Animation 1: Thu nhỏ (cụp) tất cả thẻ bài xuống
    //    foreach (var cell in activeCells)
    //    {
    //        cell.transform.DOScale(Vector3.zero, 0.2f);
    //    }

    //    yield return new WaitForSeconds(0.25f);

    //    // Gán hình mới và Animation 2: Nảy bóp thẻ bài lên lại
    //    for (int i = 0; i < activeCells.Count; i++)
    //    {
    //        ItemType newType = types[i];
    //        Sprite newIcon = grid.itemDatabase.Find(x => x.type == newType).icon;

    //        // Hàm Setup của bạn sẽ tự thay Type và đổi Sprite
    //        activeCells[i].Setup(activeCells[i].x, activeCells[i].y, newType, newIcon);
    //        activeCells[i].transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
    //    }

    //    yield return new WaitForSeconds(0.35f);

    //    // Đảo xong mà xui xẻo vẫn ra một thế cờ kẹt thì đệ quy đảo tiếp!
    //    CheckAndShuffleIfNeeded();
    //}

    private IEnumerator ShuffleBoardCoroutine()
    {
        GridSpawner grid = localGrid;
        List<PikachuCell> activeCells = new List<PikachuCell>();
        List<ItemType> types = new List<ItemType>();

        for (int r = 1; r <= grid.rows; r++)
        {
            for (int c = 1; c <= grid.cols; c++)
            {
                PikachuCell cell = grid.GetCell(r, c);
                if (cell != null && cell.type != ItemType.None)
                {
                    activeCells.Add(cell);
                    types.Add(cell.type);
                }
            }
        }

        // ✅ Kill TOÀN BỘ tween đang chạy trên cell (kể cả tween spawn)
        foreach (var cell in activeCells)
        {
            cell.transform.DOKill(complete: false); // hủy, không complete
            cell.transform.localScale = Vector3.one; // reset cứng về scale bình thường
        }

        yield return new WaitForEndOfFrame(); // chờ 1 frame cho DOTween dọn sạch

        // Thu nhỏ
        foreach (var cell in activeCells)
            cell.transform.DOScale(Vector3.zero, 0.2f);

        yield return new WaitForSeconds(0.25f);

        // Shuffle + test valid match
        System.Random rng = new System.Random();
        List<ItemType> shuffled = new List<ItemType>(types);
        int maxAttempts = 50;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            int n = shuffled.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                (shuffled[k], shuffled[n]) = (shuffled[n], shuffled[k]);
            }

            for (int i = 0; i < activeCells.Count; i++)
            {
                ItemType newType = shuffled[i];
                Sprite newIcon = grid.itemDatabase.Find(x => x.type == newType).icon;
                activeCells[i].Setup(activeCells[i].x, activeCells[i].y, newType, newIcon);
            }

            if (HasValidMatch()) break;
        }

        // ✅ Kill lại trước khi nảy lên
        foreach (var cell in activeCells)
        {
            cell.transform.DOKill(complete: false);
            cell.transform.localScale = Vector3.zero;
            cell.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
        }

        yield return new WaitForSeconds(0.35f);

        if (!HasValidMatch())
            Debug.LogWarning($"[{gameObject.name}] Không thể tạo board hợp lệ sau 50 lần shuffle!");
    }

}