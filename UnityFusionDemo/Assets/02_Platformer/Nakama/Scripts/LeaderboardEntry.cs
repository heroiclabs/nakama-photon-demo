using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardEntry : MonoBehaviour
{
    [SerializeField] private TMP_Text rankText;
    [SerializeField] private TMP_Text playerText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private Image background;
    [SerializeField] private Color localPlayerColor = new Color(1f, 0.92f, 0.5f, 1f);

    public void Init(long rank, string username, long timeMs, bool isLocalPlayer)
    {
        rankText.text = rank.ToString();
        playerText.text = username;
        timeText.text = FormatTime(timeMs);

        if (isLocalPlayer)
            background.color = localPlayerColor;
    }

    // Same mm:ss.cc format as the HUD timer.
    private static string FormatTime(long ms)
    {
        var centis = ms / 10;
        return $"{centis / 6000:00}:{centis / 100 % 60:00}.{centis % 100:00}";
    }
}