using System;
using System.Collections.Generic;
using System.IO;
using TetrisLeaderboard.Core;

namespace TetrisLeaderboard.Tests
{
    /// <summary>
    /// Real unit & integration test runner for TetrisLeaderboard.Core.
    /// Compiles and runs directly with standard C# compiler (csc.exe) even without Unity installed.
    /// </summary>
    public static class CoreTests
    {
        private static int passed = 0;
        private static int failed = 0;

        public static int Main(string[] args)
        {
            string repoRoot = args.Length > 0 ? args[0] : ".";
            string jsonPath = Path.Combine(repoRoot, "leaderboard_data.json");
            string txtPath = Path.Combine(repoRoot, "scores.txt");

            Run("ParseRealLeaderboardJson", delegate
            {
                Assert(File.Exists(jsonPath), "Expected leaderboard_data.json at " + jsonPath);
                string err;
                LeaderboardSnapshot snap = LeaderboardDataParser.ParseJson(File.ReadAllText(jsonPath), out err);
                Assert(err == null, "Unexpected parse error: " + err);
                Assert(snap != null && snap.players.Count > 0, "Expected players in real JSON");
                // Legacy scores.txt has 10 rows with 3 case-variants of HAdaGawd/HAdaGAWD/hadagawd => 8 unique players
                Assert(snap.players.Count == 8, "Expected 8 deduplicated players from scores.txt, got " + snap.players.Count);
                Assert(snap.players[0].highScore == 100, "Expected top score 100, got " + snap.players[0].highScore);
                Assert(snap.players[0].rank == 1 && snap.players[1].rank == 1 && snap.players[2].rank == 1, "Expected 3-way tie at rank #1");
                Assert(snap.players[3].rank == 4, "Expected next rank after 3-way tie to be #4, got #" + snap.players[3].rank);
                // Ensure NO fabricated match history on legacy entries
                for (int i = 0; i < snap.players.Count; i++)
                {
                    if (snap.players[i].history.Count == 0)
                    {
                        Assert(!snap.players[i].hasMatchHistory && snap.players[i].gamesPlayed == 0,
                            "Legacy entry must not fabricate match history for " + snap.players[i].username);
                    }
                }
            });

            Run("ParseLegacyScoresTxtFallback", delegate
            {
                Assert(File.Exists(txtPath), "Expected scores.txt at " + txtPath);
                string err;
                LeaderboardSnapshot snap = LeaderboardDataParser.ParseLegacyScoresTxt(File.ReadAllText(txtPath), out err);
                Assert(err == null, "Unexpected legacy parse error: " + err);
                Assert(snap.players.Count == 8, "Expected 8 deduplicated legacy players, got " + snap.players.Count);
            });

            Run("MalformedAndEmptyJsonHandledGracefully", delegate
            {
                string err;
                Assert(LeaderboardDataParser.ParseJson("", out err) == null && err != null, "Empty JSON should return error");
                Assert(LeaderboardDataParser.ParseJson("{broken", out err) == null && err != null, "Broken JSON should return error");
                Assert(LeaderboardDataParser.ParseJson("{}", out err) == null && err != null, "Missing players array should return error");
            });

            Run("HistoryAggregatesAndProgressionDelta", delegate
            {
                string sample = "{\"schemaVersion\":1,\"players\":[{\"username\":\"Tester\",\"firstName\":\"T\",\"lastName\":\"One\",\"highScore\":500,\"history\":["
                    + "{\"score\":100,\"lines\":1,\"level\":1,\"playedAtUtc\":\"2026-01-01T00:00:00Z\"},"
                    + "{\"score\":300,\"lines\":3,\"level\":1,\"playedAtUtc\":\"2026-01-02T00:00:00Z\"},"
                    + "{\"score\":500,\"lines\":5,\"level\":2,\"playedAtUtc\":\"2026-01-03T00:00:00Z\"}]}]}";
                string err;
                LeaderboardSnapshot snap = LeaderboardDataParser.ParseJson(sample, out err);
                Assert(err == null && snap.players.Count == 1, "Sample history parse failed");
                PlayerRecord p = snap.players[0];
                PlayerStatsSummary s = PlayerStatsCalculator.BuildSummary(p, 1);
                Assert(s.gamesPlayed == 3, "Expected 3 games");
                Assert(Math.Abs(s.averageScore - 300.0) < 0.01, "Expected avg 300, got " + s.averageScore);
                Assert(s.totalLinesCleared == 9, "Expected 9 total lines");
                Assert(s.bestLevel == 2, "Expected best level 2");
                Assert(s.hasProgressionDelta && s.scoreDeltaFromPrevious == 200, "Expected +200 progression delta");
                Assert(s.trendLabel == "Improving", "Expected Improving trend");
            });

            Run("PodiumHeightsHandleAllZeroSafely", delegate
            {
                List<PlayerRecord> zeros = new List<PlayerRecord>
                {
                    new PlayerRecord { username = "A", highScore = 0 },
                    new PlayerRecord { username = "B", highScore = 0 }
                };
                float[] h = PlayerStatsCalculator.ComputePodiumHeights(zeros, 0.2f);
                Assert(h.Length == 3 && h[0] > h[1] && h[2] >= 0.2f, "Unexpected podium heights for all-zero data");
            });

            Run("FilterAndSortModes", delegate
            {
                List<PlayerRecord> list = new List<PlayerRecord>
                {
                    new PlayerRecord { username = "Zed", highScore = 100, gamesPlayed = 5, averageScore = 50 },
                    new PlayerRecord { username = "Alpha", highScore = 400, gamesPlayed = 1, averageScore = 400 }
                };
                PlayerStatsCalculator.SortAndRank(list, LeaderboardSortMode.UsernameAsc);
                Assert(list[0].username == "Alpha" && list[0].rank == 1, "Expected Alpha #1");
                List<PlayerRecord> filtered = PlayerStatsCalculator.Filter(list, "ze");
                Assert(filtered.Count == 1 && filtered[0].username == "Zed", "Expected filter to match Zed");
            });

            Console.WriteLine("CORE_TESTS_SUMMARY passed=" + passed + " failed=" + failed);
            return failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("[FAIL] " + name + ": " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
    }
}
