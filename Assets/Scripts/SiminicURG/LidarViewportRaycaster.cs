using System.Collections.Generic;
using UnityEngine;

public class LidarViewportRaycaster : MonoBehaviour
{
    [Header("References")]
    public LidarTracker lidarTracker;

    [Header("Camera")]
    public Camera lidar1Camera;
    public Camera lidar2Camera;

    [Header("Filter")]
    public bool useLidar1 = true;
    public bool useLidar2 = true;

    [Header("Debug Visual (Game Tab)")]
    public bool showDebugDots = true;
    public float dotRadius = 14f;
    public Color lidar1Tint = new Color(1f, 0.6f, 0.6f, 1f);
    public Color lidar2Tint = new Color(0.6f, 0.8f, 1f, 1f);

    [Header("Debug Log")]
    public bool showDebugLog = false;

    public struct TouchHit
    {
        public int trackedId;
        public byte lidarId;
        public Vector2 screenPos;
        public Vector3 lidarWorldPos;
    }

    public List<TouchHit> CurrentHits { get; private set; } = new List<TouchHit>();

    private List<(Vector2 screenPos, Color color, int id)> _drawList
        = new List<(Vector2, Color, int)>();
    private Texture2D _dotTex;

    void Awake()
    {
        if (lidar1Camera == null) lidar1Camera = Camera.main;
        if (lidar2Camera == null) lidar2Camera = Camera.main;
    }

    void Update()
    {
        CurrentHits.Clear();
        _drawList.Clear();

        if (lidarTracker == null) return;

        foreach (var obj in lidarTracker.GetTrackedObjects())
        {
            if (obj.lidarId == 1 && !useLidar1) continue;
            if (obj.lidarId == 2 && !useLidar2) continue;

            Camera cam = obj.lidarId == 1 ? lidar1Camera : lidar2Camera;
            if (cam == null) continue;

            // Chuyển world point → screen point, đây là tất cả những gì cần
            Vector3 screenPos3 = cam.WorldToScreenPoint(obj.position);
            if (screenPos3.z <= 0f) continue; // Điểm nằm sau camera, bỏ qua

            Vector2 screenPos = new Vector2(screenPos3.x, screenPos3.y);

            CurrentHits.Add(new TouchHit
            {
                trackedId = obj.id,
                lidarId = obj.lidarId,
                screenPos = screenPos,
                lidarWorldPos = obj.position,
            });

            if (showDebugLog)
                Debug.Log($"[LidarVP] id={obj.id} L{obj.lidarId} screenPos={screenPos}");

            if (showDebugDots)
            {
                Color tint = obj.lidarId == 1 ? lidar1Tint : lidar2Tint;
                _drawList.Add((screenPos, tint, obj.id));
            }
        }
    }

    void OnGUI()
    {
        if (!showDebugDots) return;

        foreach (var dot in _drawList)
        {
            float guiY = Screen.height - dot.screenPos.y;
            float r = dotRadius;

            GUI.color = dot.color;
            GUI.DrawTexture(new Rect(dot.screenPos.x - r, guiY - r, r * 2, r * 2), GetDotTex());

            GUI.color = Color.white;
            GUI.Label(new Rect(dot.screenPos.x + r + 4, guiY - 8, 60, 20), $"L{dot.id}");
        }

        GUI.color = Color.white;
    }

    Texture2D GetDotTex()
    {
        if (_dotTex != null) return _dotTex;
        int size = 32;
        _dotTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - d / c) * 2f);
                _dotTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        _dotTex.Apply();
        return _dotTex;
    }
}