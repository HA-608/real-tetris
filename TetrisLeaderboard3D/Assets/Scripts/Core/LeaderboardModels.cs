using System;
using System.Collections.Generic;

namespace TetrisLeaderboard.Core
{
    /// <summary>
    /// Root snapshot matching leaderboard_data.json exported by the Java Tetris app.
    /// </summary>
    [Serializable]
    public class LeaderboardSnapshot
    {
        public int schemaVersion = 1;
        public string lastUpdatedUtc = "";
        public string source = "unknown";
        public List<PlayerRecord> players = new List<PlayerRecord>();
    }

    /// <summary>
    /// Player profile, aggregate statistics, and historical match records.
    /// Derived strictly from real persisted game data (no fabricated values).
    /// </summary>
    [Serializable]
    public class PlayerRecord
    {
        public string username = "";
        public string firstName = "";
        public string lastName = "";
        public int highScore = 0;
        public int gamesPlayed = 0;
        public long totalScore = 0;
        public double averageScore = 0.0;
        public int totalLinesCleared = 0;
        public int bestLevel = 0;
        public bool hasMatchHistory = false;
        public List<MatchRecord> history = new List<MatchRecord>();

        /// <summary>Computed competition rank (1-based; ties share the same rank).</summary>
        [NonSerialized]
        public int rank = 1;

        public string GetDisplayName()
        {
            string full = ((firstName ?? "") + " " + (lastName ?? "")).Trim();
            return string.IsNullOrEmpty(full) ? username : full;
        }
    }

    /// <summary>
    /// Single completed match entry recorded by ScoreManager.recordGameResult().
    /// </summary>
    [Serializable]
    public class MatchRecord
    {
        public int score = 0;
        public int lines = 0;
        public int level = 1;
        public string playedAtUtc = "";
    }

    /// <summary>
    /// High-level view mode shared between camera rig, podium, charts, and UI.
    /// </summary>
    public enum LeaderboardViewMode
    {
        Overview = 0,
        PodiumFocus = 1,
        PlayerStats = 2
    }

    /// <summary>
    /// Sort options for the scrollable leaderboard list.
    /// </summary>
    public enum LeaderboardSortMode
    {
        HighScoreDesc = 0,
        GamesPlayedDesc = 1,
        AverageScoreDesc = 2,
        UsernameAsc = 3
    }

    /// <summary>
    /// Derived statistical summary computed from a PlayerRecord and leaderboard context.
    /// </summary>
    public class PlayerStatsSummary
    {
        public int rank;
        public int totalPlayers;
        public int personalBest;
        public int gamesPlayed;
        public double averageScore;
        public int latestScore;
        public int scoreDeltaFromPrevious;
        public int totalLinesCleared;
        public int bestLevel;
        public double percentile;
        public bool hasMatchHistory;
        public bool hasProgressionDelta;
        public string trendLabel;
    }
}
