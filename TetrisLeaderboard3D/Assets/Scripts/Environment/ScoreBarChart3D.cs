using System.Collections.Generic;
using TetrisLeaderboard.Core;
using TMPro;
using UnityEngine;

namespace TetrisLeaderboard.Environment
{
    /// <summary>
    /// Dynamically instantiates a 3D bar chart of the selected player's real match history.
    /// Shows an honest empty-state message when a player only has a legacy high score.
    /// </summary>
    public class ScoreBarChart3D : MonoBehaviour
    {
        [SerializeField] private ScoreBarItem barPrefab;
        [SerializeField] private Transform barContainer;
        [SerializeField] private TextMeshPro emptyStateLabel;
        [SerializeField] private int maxBars = 10;
        [SerializeField] private float spacing = 0.65f;
        [SerializeField] private float maxBarHeight = 3.2f;

        private readonly List<ScoreBarItem> activeBars = new List<ScoreBarItem>();

        public void Configure(ScoreBarItem prefab, Transform container, TextMeshPro emptyLabel)
        {
            barPrefab = prefab;
            barContainer = container;
            emptyStateLabel = emptyLabel;
        }

        public void ShowPlayerHistory(PlayerRecord player)
        {
            ClearBars();

            if (player == null || !player.hasMatchHistory || player.history == null || player.history.Count == 0)
            {
                if (emptyStateLabel != null)
                {
                    emptyStateLabel.gameObject.SetActive(true);
                    emptyStateLabel.text = player == null
                        ? "Select a player"
                        : "Legacy high score: " + player.highScore.ToString("N0") + "\nPlay matches to record history";
                }
                return;
            }

            if (emptyStateLabel != null) emptyStateLabel.gameObject.SetActive(false);
            if (barPrefab == null || barContainer == null) return;

            int total = player.history.Count;
            int start = Mathf.Max(0, total - maxBars);
            int count = total - start;

            int maxScore = 1;
            for (int i = start; i < total; i++)
            {
                if (player.history[i].score > maxScore) maxScore = player.history[i].score;
            }

            float halfWidth = (count - 1) * spacing * 0.5f;
            Color lowCol = new Color(0.16f, 0.47f, 1.0f);
            Color midCol = new Color(0.0f, 0.90f, 1.0f);
            Color highCol = new Color(0.20f, 0.83f, 0.35f);

            for (int idx = 0; idx < count; idx++)
            {
                MatchRecord match = player.history[start + idx];
                ScoreBarItem bar = Instantiate(barPrefab, barContainer);
                bar.transform.localPosition = new Vector3(idx * spacing - halfWidth, 0f, 0f);
                bar.transform.localRotation = Quaternion.identity;

                float norm = (float)match.score / maxScore;
                Color col = norm < 0.5f
                    ? Color.Lerp(lowCol, midCol, norm * 2f)
                    : Color.Lerp(midCol, highCol, (norm - 0.5f) * 2f);

                bar.Bind(match.score, Mathf.Lerp(0.25f, maxBarHeight, norm), col, idx * 0.05f);
                activeBars.Add(bar);
            }
        }

        private void ClearBars()
        {
            for (int i = 0; i < activeBars.Count; i++)
            {
                if (activeBars[i] != null) Destroy(activeBars[i].gameObject);
            }
            activeBars.Clear();
        }
    }
}
