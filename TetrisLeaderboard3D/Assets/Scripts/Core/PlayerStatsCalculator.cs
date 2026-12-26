using System;
using System.Collections.Generic;

namespace TetrisLeaderboard.Core
{
    /// <summary>
    /// Pure C# ranking, filtering, and player statistics calculations.
    /// All metrics are strictly derived from real PlayerRecord data.
    /// </summary>
    public static class PlayerStatsCalculator
    {
        /// <summary>
        /// Computes competition ranks (1, 1, 3 for a tie at the top) based on highScore,
        /// then orders the list using the requested sort mode.
        /// </summary>
        public static void SortAndRank(List<PlayerRecord> players, LeaderboardSortMode sortMode)
        {
            if (players == null) return;

            // Assign true competition ranks from high score first
            players.Sort(delegate (PlayerRecord a, PlayerRecord b)
            {
                int cmp = b.highScore.CompareTo(a.highScore);
                if (cmp != 0) return cmp;
                return string.Compare(a.username, b.username, StringComparison.OrdinalIgnoreCase);
            });

            int currentRank = 1;
            for (int i = 0; i < players.Count; i++)
            {
                if (i > 0 && players[i].highScore < players[i - 1].highScore)
                {
                    currentRank = i + 1;
                }
                players[i].rank = currentRank;
            }

            if (sortMode == LeaderboardSortMode.HighScoreDesc) return;

            players.Sort(delegate (PlayerRecord a, PlayerRecord b)
            {
                int cmp;
                switch (sortMode)
                {
                    case LeaderboardSortMode.GamesPlayedDesc:
                        cmp = b.gamesPlayed.CompareTo(a.gamesPlayed);
                        break;
                    case LeaderboardSortMode.AverageScoreDesc:
                        cmp = b.averageScore.CompareTo(a.averageScore);
                        break;
                    case LeaderboardSortMode.UsernameAsc:
                        cmp = string.Compare(a.username, b.username, StringComparison.OrdinalIgnoreCase);
                        break;
                    default:
                        cmp = b.highScore.CompareTo(a.highScore);
                        break;
                }
                if (cmp != 0) return cmp;
                cmp = b.highScore.CompareTo(a.highScore);
                if (cmp != 0) return cmp;
                return string.Compare(a.username, b.username, StringComparison.OrdinalIgnoreCase);
            });
        }

        public static List<PlayerRecord> Filter(List<PlayerRecord> players, string query)
        {
            List<PlayerRecord> result = new List<PlayerRecord>();
            if (players == null) return result;
            string q = query == null ? "" : query.Trim().ToLowerInvariant();
            for (int i = 0; i < players.Count; i++)
            {
                PlayerRecord p = players[i];
                if (q.Length == 0
                    || (p.username != null && p.username.ToLowerInvariant().Contains(q))
                    || (p.GetDisplayName().ToLowerInvariant().Contains(q)))
                {
                    result.Add(p);
                }
            }
            return result;
        }

        public static PlayerStatsSummary BuildSummary(PlayerRecord player, int totalPlayers)
        {
            PlayerStatsSummary summary = new PlayerStatsSummary();
            if (player == null) return summary;

            summary.rank = Math.Max(1, player.rank);
            summary.totalPlayers = Math.Max(1, totalPlayers);
            summary.personalBest = Math.Max(0, player.highScore);
            summary.gamesPlayed = player.gamesPlayed;
            summary.averageScore = player.averageScore;
            summary.totalLinesCleared = player.totalLinesCleared;
            summary.bestLevel = player.bestLevel;
            summary.hasMatchHistory = player.hasMatchHistory && player.history != null && player.history.Count > 0;

            // Percentile: share of players ranked at or below this player
            int belowOrEqual = Math.Max(0, summary.totalPlayers - summary.rank + 1);
            summary.percentile = (double)belowOrEqual / summary.totalPlayers * 100.0;

            if (summary.hasMatchHistory)
            {
                int n = player.history.Count;
                summary.latestScore = player.history[n - 1].score;
                if (n >= 2)
                {
                    summary.hasProgressionDelta = true;
                    summary.scoreDeltaFromPrevious = player.history[n - 1].score - player.history[n - 2].score;
                    if (summary.scoreDeltaFromPrevious > 0) summary.trendLabel = "Improving";
                    else if (summary.scoreDeltaFromPrevious < 0) summary.trendLabel = "Dipping";
                    else summary.trendLabel = "Steady";
                }
                else
                {
                    summary.trendLabel = "First Recorded Game";
                }
            }
            else
            {
                summary.trendLabel = "Legacy High Score Only";
            }

            return summary;
        }

        /// <summary>
        /// Computes normalized heights in [minNormalized, 1.0] for the 3D podium pillars.
        /// Handles all-zero leaderboards cleanly without dividing by zero.
        /// </summary>
        public static float[] ComputePodiumHeights(IList<PlayerRecord> topThree, float minNormalized)
        {
            int count = topThree == null ? 0 : Math.Min(3, topThree.Count);
            float[] heights = new float[3];
            float[] defaults = new float[] { 1.0f, 0.72f, 0.52f };

            int maxScore = 0;
            for (int i = 0; i < count; i++)
            {
                if (topThree[i] != null && topThree[i].highScore > maxScore)
                    maxScore = topThree[i].highScore;
            }

            for (int i = 0; i < 3; i++)
            {
                if (i >= count || topThree[i] == null)
                {
                    heights[i] = minNormalized;
                }
                else if (maxScore <= 0)
                {
                    heights[i] = defaults[i] * 0.7f;
                }
                else
                {
                    float ratio = (float)topThree[i].highScore / maxScore;
                    float baseBoost = defaults[i] * 0.35f;
                    heights[i] = Math.Max(minNormalized, Math.Min(1.0f, baseBoost + ratio * 0.65f));
                }
            }
            return heights;
        }
    }
}
