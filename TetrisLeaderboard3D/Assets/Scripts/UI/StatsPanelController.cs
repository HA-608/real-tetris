using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using TetrisLeaderboard.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TetrisLeaderboard.UI
{
    /// <summary>
    /// Interactive player statistics overlay displaying strictly real player data:
    /// personal best, ranking, percentile bar, games played, average score, lines,
    /// level, score progression chart, and historical match list.
    /// </summary>
    public class StatsPanelController : MonoBehaviour
    {
        [Header("Player Header")]
        [SerializeField] private TextMeshProUGUI usernameText;
        [SerializeField] private TextMeshProUGUI fullNameText;
        [SerializeField] private TextMeshProUGUI rankBadgeText;

        [Header("Stat Readouts")]
        [SerializeField] private AnimatedCounterText bestScoreCounter;
        [SerializeField] private TextMeshProUGUI gamesPlayedText;
        [SerializeField] private TextMeshProUGUI averageScoreText;
        [SerializeField] private TextMeshProUGUI totalLinesText;
        [SerializeField] private TextMeshProUGUI bestLevelText;
        [SerializeField] private TextMeshProUGUI trendText;

        [Header("Visualizations")]
        [SerializeField] private Image percentileFill;
        [SerializeField] private TextMeshProUGUI percentileLabel;
        [SerializeField] private ScoreLineChartUI lineChart;
        [SerializeField] private TextMeshProUGUI chartEmptyNotice;
        [SerializeField] private TextMeshProUGUI historyListText;

        private Coroutine barRoutine;

        public void Configure(
            TextMeshProUGUI userLbl,
            TextMeshProUGUI nameLbl,
            TextMeshProUGUI rankLbl,
            AnimatedCounterText bestCounter,
            TextMeshProUGUI gamesLbl,
            TextMeshProUGUI avgLbl,
            TextMeshProUGUI linesLbl,
            TextMeshProUGUI levelLbl,
            TextMeshProUGUI trendLbl,
            Image pctFill,
            TextMeshProUGUI pctLbl,
            ScoreLineChartUI chart,
            TextMeshProUGUI emptyChartLbl,
            TextMeshProUGUI historyLbl)
        {
            usernameText = userLbl;
            fullNameText = nameLbl;
            rankBadgeText = rankLbl;
            bestScoreCounter = bestCounter;
            gamesPlayedText = gamesLbl;
            averageScoreText = avgLbl;
            totalLinesText = linesLbl;
            bestLevelText = levelLbl;
            trendText = trendLbl;
            percentileFill = pctFill;
            percentileLabel = pctLbl;
            lineChart = chart;
            chartEmptyNotice = emptyChartLbl;
            historyListText = historyLbl;
        }

        public void ShowPlayer(PlayerRecord player, int totalPlayers)
        {
            if (player == null)
            {
                if (usernameText != null) usernameText.text = "No Player Selected";
                if (fullNameText != null) fullNameText.text = "Select a player from the podium or list";
                return;
            }

            PlayerStatsSummary summary = PlayerStatsCalculator.BuildSummary(player, totalPlayers);

            if (usernameText != null) usernameText.text = player.username;
            if (fullNameText != null) fullNameText.text = player.GetDisplayName();
            if (rankBadgeText != null) rankBadgeText.text = "RANK #" + summary.rank + " / " + summary.totalPlayers;

            if (bestScoreCounter != null) bestScoreCounter.AnimateTo(summary.personalBest, 0.7f);

            if (gamesPlayedText != null)
                gamesPlayedText.text = summary.hasMatchHistory ? summary.gamesPlayed.ToString() : "—";
            if (averageScoreText != null)
                averageScoreText.text = summary.hasMatchHistory ? summary.averageScore.ToString("N0") : "—";
            if (totalLinesText != null)
                totalLinesText.text = summary.hasMatchHistory ? summary.totalLinesCleared.ToString("N0") : "—";
            if (bestLevelText != null)
                bestLevelText.text = summary.hasMatchHistory ? summary.bestLevel.ToString() : "—";

            if (trendText != null)
            {
                if (summary.hasProgressionDelta)
                {
                    string sign = summary.scoreDeltaFromPrevious >= 0 ? "+" : "";
                    trendText.text = summary.trendLabel + " (" + sign + summary.scoreDeltaFromPrevious.ToString("N0") + " vs prev)";
                    trendText.color = summary.scoreDeltaFromPrevious >= 0
                        ? new Color(0.20f, 0.83f, 0.35f)
                        : new Color(1.0f, 0.38f, 0.42f);
                }
                else
                {
                    trendText.text = summary.trendLabel;
                    trendText.color = new Color(0.65f, 0.74f, 0.88f);
                }
            }

            if (percentileLabel != null)
            {
                percentileLabel.text = "Top " + Mathf.Max(1f, (float)(100.0 - summary.percentile + (100.0 / summary.totalPlayers))).ToString("0") + "%";
            }

            if (barRoutine != null) StopCoroutine(barRoutine);
            if (percentileFill != null && gameObject.activeInHierarchy)
            {
                barRoutine = StartCoroutine(AnimateFillRoutine((float)(summary.percentile / 100.0)));
            }
            else if (percentileFill != null)
            {
                percentileFill.fillAmount = Mathf.Clamp01((float)(summary.percentile / 100.0));
            }

            // Progression chart & historical match log
            if (summary.hasMatchHistory)
            {
                List<int> scores = new List<int>(player.history.Count);
                for (int i = 0; i < player.history.Count; i++)
                {
                    scores.Add(player.history[i].score);
                }
                if (lineChart != null)
                {
                    lineChart.gameObject.SetActive(true);
                    lineChart.SetValues(scores);
                }
                if (chartEmptyNotice != null) chartEmptyNotice.gameObject.SetActive(false);

                if (historyListText != null)
                {
                    StringBuilder sb = new StringBuilder();
                    int start = Mathf.Max(0, player.history.Count - 12);
                    for (int i = player.history.Count - 1; i >= start; i--)
                    {
                        MatchRecord m = player.history[i];
                        sb.Append("Game #").Append(i + 1)
                          .Append("   <b>").Append(m.score.ToString("N0")).Append("</b> pts")
                          .Append("   •   ").Append(m.lines).Append(" lines")
                          .Append("   •   Lv ").Append(m.level)
                          .Append("\n");
                    }
                    historyListText.text = sb.ToString();
                }
            }
            else
            {
                if (lineChart != null)
                {
                    lineChart.SetValues(null);
                    lineChart.gameObject.SetActive(false);
                }
                if (chartEmptyNotice != null)
                {
                    chartEmptyNotice.gameObject.SetActive(true);
                    chartEmptyNotice.text = "Only a legacy high score (" + player.highScore.ToString("N0")
                        + ") exists in scores.txt.\nComplete matches in the updated Java Tetris app to record full history.";
                }
                if (historyListText != null)
                {
                    historyListText.text = "No individual match entries recorded yet.";
                }
            }
        }

        private IEnumerator AnimateFillRoutine(float target)
        {
            target = Mathf.Clamp01(target);
            float start = percentileFill.fillAmount;
            float elapsed = 0f;
            float duration = 0.55f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                percentileFill.fillAmount = Mathf.Lerp(start, target, eased);
                yield return null;
            }
            percentileFill.fillAmount = target;
            barRoutine = null;
        }
    }
}
