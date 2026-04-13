using System.Collections.Generic;
using UnityEngine;

public class LidarTracker : MonoBehaviour
{
    [Header("Prefab")]
    public GameObject trackedPrefab;

    [Header("Debug")]
    public bool debugSpawnObjects = true;

    [Header("Tracking Settings")]
    public float matchDistance = 0.01f;
    public float timeout = 0.1f;

    [Header("Rectangle Limit - Lidar 1")]
    public bool useRectangleLimitLidar1 = true;
    public float lidar1MinX = -5f;
    public float lidar1MaxX = 5f;
    public float lidar1MinZ = -5f;
    public float lidar1MaxZ = 5f;

    [Header("Rectangle Limit - Lidar 2")]
    public bool useRectangleLimitLidar2 = true;
    public float lidar2MinX = -5f;
    public float lidar2MaxX = 5f;
    public float lidar2MinZ = -5f;
    public float lidar2MaxZ = 5f;

    [Header("Cluster Settings")]
    public bool useClustering = true;
    public float clusterDistance = 0.05f;

    [Header("Lidar 1 - Anchor")]
    [Tooltip("GameObject đại diện vị trí/rotation của Lidar 1 trong world.\nNếu null thì dùng transform của object này.")]
    public Transform lidar1Anchor;

    [Header("Lidar 2 - Anchor")]
    [Tooltip("GameObject đại diện vị trí/rotation của Lidar 2 trong world.\nNếu null thì dùng transform của object này.")]
    public Transform lidar2Anchor;

    // ── Internal ─────────────────────────────────────────────────────
    private List<TrackedObject> trackedObjects = new List<TrackedObject>();
    private List<Vector3> framePoints = new List<Vector3>();
    private List<byte> frameLidarIds = new List<byte>();
    private int nextId = 0;

    // ─────────────────────────────────────────────────────────────────

    void Update()
    {
        while (LidarUdpReceiver.pointQueue.TryDequeue(out LidarPoint point))
        {
            Vector3 pos = new Vector3((float)point.x, 0f, (float)point.y);
            pos = ApplyTransformByLidar(pos, point.lidarId);

            if (useClustering)
            {
                framePoints.Add(pos);
                frameLidarIds.Add(point.lidarId);
            }
            else
            {
                MatchOrCreate(pos, point.lidarId);
            }
        }

        if (useClustering)
            ProcessClusteredPoints();

        CleanupObjects();
        RemoveOutsideRectangle();
    }

    // ================= CLUSTER =================

    void ProcessClusteredPoints()
    {
        float clusterDistSqr = clusterDistance * clusterDistance;

        while (framePoints.Count > 0)
        {
            Vector3 basePoint = framePoints[0];
            byte baseLidar = frameLidarIds[0];

            Vector3 sum = basePoint;
            int count = 1;

            framePoints.RemoveAt(0);
            frameLidarIds.RemoveAt(0);

            for (int i = framePoints.Count - 1; i >= 0; i--)
            {
                if ((framePoints[i] - basePoint).sqrMagnitude < clusterDistSqr)
                {
                    sum += framePoints[i];
                    count++;
                    framePoints.RemoveAt(i);
                    frameLidarIds.RemoveAt(i);
                }
            }

            MatchOrCreate(sum / count, baseLidar);
        }
    }

    // ================= TRACKING =================

    void MatchOrCreate(Vector3 newPos, byte lidarId)
    {
        TrackedObject bestMatch = null;
        float bestDistSqr = float.MaxValue;
        float matchDistSqr = matchDistance * matchDistance;

        foreach (var obj in trackedObjects)
        {
            if (obj.lidarId != lidarId) continue;

            float distSqr = (obj.position - newPos).sqrMagnitude;
            if (distSqr < matchDistSqr && distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                bestMatch = obj;
            }
        }

        if (bestMatch != null)
        {
            if (bestMatch.gameObject != null)
                bestMatch.gameObject.transform.position = newPos;

            bestMatch.position = newPos;
            bestMatch.lastSeenTime = Time.time;
        }
        else
        {
            GameObject go = null;
            if (debugSpawnObjects)
                go = SpawnDebugObject(newPos, lidarId);

            trackedObjects.Add(new TrackedObject(go, nextId++, newPos, lidarId));
        }
    }

    // ================= SPAWN DEBUG =================

    GameObject SpawnDebugObject(Vector3 position, byte lidarId)
    {
        GameObject go = Instantiate(trackedPrefab, position, Quaternion.identity);
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
        {
            if (lidarId == 1) renderer.material.color = Color.red;
            else if (lidarId == 2) renderer.material.color = Color.blue;
        }
        return go;
    }

    // ================= CLEANUP =================

    void CleanupObjects()
    {
        for (int i = trackedObjects.Count - 1; i >= 0; i--)
        {
            if (Time.time - trackedObjects[i].lastSeenTime > timeout)
            {
                if (trackedObjects[i].gameObject != null)
                    Destroy(trackedObjects[i].gameObject);
                trackedObjects.RemoveAt(i);
            }
        }
    }

    void RemoveOutsideRectangle()
    {
        for (int i = trackedObjects.Count - 1; i >= 0; i--)
        {
            byte lidarId = trackedObjects[i].lidarId;

            bool limitEnabled = lidarId == 1 ? useRectangleLimitLidar1 : useRectangleLimitLidar2;
            if (!limitEnabled) continue;

            Transform anchor = GetAnchor(lidarId);
            GetBoundsForLidar(lidarId, out float bMinX, out float bMaxX, out float bMinZ, out float bMaxZ);

            // Convert world pos → local space của anchor để so sánh với bounds
            // (bounds được định nghĩa trong local space của anchor)
            Vector3 localPos = anchor.InverseTransformPoint(trackedObjects[i].position);

            if (localPos.x < bMinX || localPos.x > bMaxX ||
                localPos.z < bMinZ || localPos.z > bMaxZ)
            {
                if (trackedObjects[i].gameObject != null)
                    Destroy(trackedObjects[i].gameObject);
                trackedObjects.RemoveAt(i);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (useRectangleLimitLidar1) DrawBoundsGizmo(GetAnchor(1), Color.red, 1);
        if (useRectangleLimitLidar2) DrawBoundsGizmo(GetAnchor(2), Color.blue, 2);
    }

    void DrawBoundsGizmo(Transform anchor, Color color, byte lidarId)
    {
        GetBoundsForLidar(lidarId, out float bMinX, out float bMaxX, out float bMinZ, out float bMaxZ);
        Gizmos.color = color;
        Gizmos.matrix = anchor.localToWorldMatrix;
        Gizmos.DrawWireCube(
            new Vector3((bMinX + bMaxX) * 0.5f, 0f, (bMinZ + bMaxZ) * 0.5f),
            new Vector3(Mathf.Abs(bMaxX - bMinX), 0.1f, Mathf.Abs(bMaxZ - bMinZ))
        );
        Gizmos.matrix = Matrix4x4.identity;
    }

    void GetBoundsForLidar(byte lidarId, out float bMinX, out float bMaxX, out float bMinZ, out float bMaxZ)
    {
        if (lidarId == 1) { bMinX = lidar1MinX; bMaxX = lidar1MaxX; bMinZ = lidar1MinZ; bMaxZ = lidar1MaxZ; }
        else { bMinX = lidar2MinX; bMaxX = lidar2MaxX; bMinZ = lidar2MinZ; bMaxZ = lidar2MaxZ; }
    }

    // ================= TRANSFORM =================

    Vector3 ApplyTransformByLidar(Vector3 original, byte lidarId)
    {
        return GetAnchor(lidarId).TransformPoint(original);
    }

    Transform GetAnchor(byte lidarId)
    {
        if (lidarId == 1) return lidar1Anchor != null ? lidar1Anchor : transform;
        if (lidarId == 2) return lidar2Anchor != null ? lidar2Anchor : transform;
        return transform;
    }

    // ================= PUBLIC =================

    public List<TrackedObject> GetTrackedObjects()
    {
        return trackedObjects;
    }

    public Transform GetAnchorPublic(byte lidarId) => GetAnchor(lidarId);
}


// ================= DATA CLASS =================

public class TrackedObject
{
    public GameObject gameObject;
    public int id;
    public byte lidarId;
    public Vector3 position;
    public float lastSeenTime;

    public TrackedObject(GameObject go, int objectId, Vector3 startPos, byte lidar)
    {
        gameObject = go;
        id = objectId;
        position = startPos;
        lidarId = lidar;
        lastSeenTime = Time.time;
    }
}