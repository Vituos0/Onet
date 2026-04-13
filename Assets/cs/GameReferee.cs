using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;

public class GameReferee : MonoBehaviour
{
    public static GameReferee Instance;

    [Header("Leaderboard Data")]
    public List<ZoneScore> allZones;

    [Header("Leaderboard UI")]
    public GameObject leaderboardPanel;
    public TextMeshProUGUI leaderboardText;

    private int currentRank = 1;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
    }

    public int ClaimRank()
    {
        int awardedRank = currentRank;
        currentRank++;

        if (currentRank > allZones.Count)
        {
            Invoke(nameof(ShowFinalLeaderboard), 1.5f);
        }

        return awardedRank;
    }

    private void ShowFinalLeaderboard()
    {
        if (leaderboardPanel == null) return;

        leaderboardPanel.SetActive(true);

        var sortedZones = allZones.OrderByDescending(z => z.currentScore).ToList();
        string result = "<align=center><b><color=#FF0000>KẾT QUẢ CHUNG CUỘC</color></b>\n\n";

        for (int i = 0; i < sortedZones.Count; i++)
        {
            string rawName = sortedZones[i].gameObject.name;
            string playerName = rawName.Replace("_zone_", " ");

            string nameColor = "#FF3333";
            if (rawName.Contains("2")) nameColor = "#32CD32";
            else if (rawName.Contains("3")) nameColor = "#9932CC";

            string scoreColor = "#FFD700";
            if (i == 1) scoreColor = "#C0C0C0";
            else if (i == 2) scoreColor = "#CD7F32";

            result += $"TOP {i + 1}: <color={nameColor}>{playerName}</color> - <color={scoreColor}>{sortedZones[i].currentScore} Điểm</color>\n";
        }

        result += "</align>";

        if (leaderboardText != null) leaderboardText.text = result;

        leaderboardPanel.transform.DOKill();
        leaderboardPanel.transform.localScale = Vector3.zero;
        leaderboardPanel.transform.DOScale(Vector3.one, 0.6f).SetEase(Ease.OutBack);

        // --- GIAO VIỆC ĐẾM NGƯỢC CHO GAME MANAGER ---
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGameOverCountdown();
        }
    }
}