using Fusion;
using TMPro;
using UnityEngine;

namespace Starter.Platformer
{
    /// <summary>
    /// Main UI script for Platformer sample.
    /// </summary>
    public class UIPlatformer : MonoBehaviour
    {
        public GameManager GameManager;
        public CanvasGroup CanvasGroup;
        public TextMeshProUGUI Instructions;
        public TextMeshProUGUI CoinsCount;
        public TextMeshProUGUI WinnerText;
        public TextMeshProUGUI TimerText;
        private int _lastTimerCentis = -1;
        private int _lastCoins = -1;
        private PlayerRef _winner;

        private void Update()
        {
            var player = GameManager.LocalPlayer;
            if (player == null)
            {
                CanvasGroup.alpha = 0f;
                return;
            }
            UpdateTimer();   // <-- new, must come before the early return below
            if (_winner != GameManager.Winner)
            {
                _winner = GameManager.Winner;

                var winnerObject = GameManager.Runner.GetPlayerObject(_winner);
                WinnerText.text = winnerObject != null ? $"We have a winner!\n{winnerObject.GetComponent<Player>().Nickname}" : string.Empty;
            }

            if (_lastCoins == player.CollectedCoins)
                return;

            CanvasGroup.alpha = 1f;
            _lastCoins = player.CollectedCoins;

            CoinsCount.text = $"\u00d7{_lastCoins}";
            Instructions.text = _lastCoins >= GameManager.MinCoinsToWin ? "Run to the TOP!" : $"Collect {GameManager.MinCoinsToWin} COINS";
        }
        private void UpdateTimer()
        {
            // Clock isn't started yet (e.g. state hasn't arrived for a late joiner).
            if (GameManager.MatchStartTick == 0)
            {
                TimerText.text = "00:00.00";
                return;
            }

            var endTick = GameManager.MatchEndTick != 0 ? GameManager.MatchEndTick : GameManager.Runner.Tick.Raw;
            var ticks = Mathf.Max(0, endTick - GameManager.MatchStartTick);
            var centis = Mathf.FloorToInt(ticks * GameManager.Runner.DeltaTime * 100f);

            // Only rebuild the string when the displayed value changes.
            if (centis == _lastTimerCentis)
                return;
            _lastTimerCentis = centis;

            TimerText.text = $"{centis / 6000:00}:{centis / 100 % 60:00}.{centis % 100:00}";
        }
    }
}