using System;
using System.Threading.Tasks;
using NakamaFriends;
using TMPro;
using UnityEngine;

public class LeaderboardPanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;              // the "Leaderboards" object
    [SerializeField] private LeaderboardEntry entryPrefab;
    [SerializeField] private Transform entriesParent;       // Scroll View/Viewport/Content
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private int limit = 20;

    private int _refreshId; // Ignores results of a refresh that was superseded.

    public async void Toggle()
    {
        panel.SetActive(!panel.activeSelf);
        if (panel.activeSelf)
            await Refresh();
    }

    public void Close() => panel.SetActive(false);

    public async Task Refresh()
    {
        var id = ++_refreshId;
        Clear();

        var nakama = NakamaSingleton.Instance;
        if (nakama == null || nakama.Session == null)
        {
            statusText.text = "Not connected";
            return;
        }

        statusText.text = "Loading...";
        try
        {
            var result = await nakama.Client.ListLeaderboardRecordsAsync(
                nakama.Session, NakamaSingleton.PlatformerLeaderboardId, null, null, limit, null);

            if (id != _refreshId) return; // A newer refresh is running.

            var any = false;
            foreach (var record in result.Records)
            {
                long.TryParse(record.Rank.ToString(), out var rank);
                long.TryParse(record.Score.ToString(), out var timeMs);

                var entry = Instantiate(entryPrefab, entriesParent);
                entry.Init(rank, record.Username, timeMs, record.OwnerId == nakama.Session.UserId);
                any = true;
            }

            statusText.text = any ? string.Empty : "No records yet";
        }
        catch (Exception e)
        {
            if (id != _refreshId) return;
            statusText.text = "Could not load leaderboard";
            Debug.LogException(e);
        }
    }

    private void Clear()
    {
        foreach (Transform child in entriesParent)
            Destroy(child.gameObject);
    }
}