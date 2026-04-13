using UnityEngine;
using System.Collections;

public class GameRootScaler : MonoBehaviour
{
    [Header("Target")]
    public Vector3 targetPosition = Vector3.zero;
    public float targetScale = 0.3f;

    void Start()
    {
        StartCoroutine(ScaleAfterSpawn());
    }

    private IEnumerator ScaleAfterSpawn()
    {
        // Chờ 5 frame để GridSpawner spawn xong
        for (int i = 0; i < 5; i++)
            yield return null;

        transform.localScale = Vector3.one * targetScale;
        transform.position = targetPosition;
    }
}