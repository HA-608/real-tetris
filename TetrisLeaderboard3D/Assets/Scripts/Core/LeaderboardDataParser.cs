using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TetrisLeaderboard.Core
{
    /// <summary>
    /// Dependency-free, fault-tolerant JSON parser and serializer for leaderboard_data.json.
    /// Also supports reading legacy scores.txt directly as a graceful fallback.
    /// Kept UnityEngine-free so it can be unit-tested with standard C# compilers.
    /// </summary>
    public static class LeaderboardDataParser
    {
        public static LeaderboardSnapshot ParseJson(string json, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(json) || json.Trim().Length == 0)
            {
                error = "Leaderboard JSON file is empty.";
                return null;
            }

            try
            {
                int index = 0;
                object root = ReadValue(json, ref index);
                Dictionary<string, object> dict = root as Dictionary<string, object>;
                if (dict == null)
                {
                    error = "Root JSON value must be an object.";
                    return null;
                }

                LeaderboardSnapshot snapshot = new LeaderboardSnapshot();
                snapshot.schemaVersion = GetInt(dict, "schemaVersion", 1);
                snapshot.lastUpdatedUtc = GetString(dict, "lastUpdatedUtc", "");
                snapshot.source = GetString(dict, "source", "unknown");

                List<object> playersRaw = GetArray(dict, "players");
                if (playersRaw == null)
                {
                    error = "Missing 'players' array in leaderboard JSON.";
                    return null;
                }

                Dictionary<string, PlayerRecord> merged = new Dictionary<string, PlayerRecord>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < playersRaw.Count; i++)
                {
                    Dictionary<string, object> pDict = playersRaw[i] as Dictionary<string, object>;
                    if (pDict == null) continue;

                    string username = GetString(pDict, "username", "").Trim();
                    if (string.IsNullOrEmpty(username)) continue;

                    PlayerRecord rec = new PlayerRecord();
                    rec.username = username;
                    rec.firstName = GetString(pDict, "firstName", "").Trim();
                    rec.lastName = GetString(pDict, "lastName", "").Trim();
                    rec.highScore = Math.Max(0, GetInt(pDict, "highScore", 0));

                    List<object> historyRaw = GetArray(pDict, "history");
                    if (historyRaw != null)
                    {
                        for (int j = 0; j < historyRaw.Count; j++)
                        {
                            Dictionary<string, object> hDict = historyRaw[j] as Dictionary<string, object>;
                            if (hDict == null) continue;
                            MatchRecord m = new MatchRecord();
                            m.score = Math.Max(0, GetInt(hDict, "score", 0));
                            m.lines = Math.Max(0, GetInt(hDict, "lines", 0));
                            m.level = Math.Max(1, GetInt(hDict, "level", 1));
                            m.playedAtUtc = GetString(hDict, "playedAtUtc", "");
                            rec.history.Add(m);
                        }
                    }

                    RecomputeAggregates(rec);

                    PlayerRecord existing;
                    if (!merged.TryGetValue(username, out existing))
                    {
                        merged[username] = rec;
                    }
                    else
                    {
                        MergeRecords(existing, rec);
                    }
                }

                snapshot.players = new List<PlayerRecord>(merged.Values);
                PlayerStatsCalculator.SortAndRank(snapshot.players, LeaderboardSortMode.HighScoreDesc);
                return snapshot;
            }
            catch (Exception ex)
            {
                error = "Malformed JSON: " + ex.Message;
                return null;
            }
        }

        /// <summary>
        /// Parses the original CSV scores.txt format (username,firstName,lastName,highScore)
        /// as a fallback when leaderboard_data.json has not been generated yet.
        /// </summary>
        public static LeaderboardSnapshot ParseLegacyScoresTxt(string content, out string error)
        {
            error = null;
            LeaderboardSnapshot snapshot = new LeaderboardSnapshot();
            snapshot.schemaVersion = 1;
            snapshot.source = "legacy-scores-txt";
            snapshot.lastUpdatedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

            if (content == null)
            {
                error = "Legacy scores.txt content is null.";
                return snapshot;
            }

            Dictionary<string, PlayerRecord> merged = new Dictionary<string, PlayerRecord>(StringComparer.OrdinalIgnoreCase);
            string[] lines = content.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                string[] parts = line.Split(',');
                if (parts.Length < 4) continue;

                string username = parts[0].Trim();
                if (username.Length == 0) continue;

                int parsedScore = 0;
                int.TryParse(parts[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedScore);
                parsedScore = Math.Max(0, parsedScore);

                PlayerRecord rec = new PlayerRecord();
                rec.username = username;
                rec.firstName = parts[1].Trim();
                rec.lastName = parts[2].Trim();
                rec.highScore = parsedScore;
                RecomputeAggregates(rec);

                PlayerRecord existing;
                if (!merged.TryGetValue(username, out existing))
                {
                    merged[username] = rec;
                }
                else
                {
                    MergeRecords(existing, rec);
                }
            }

            snapshot.players = new List<PlayerRecord>(merged.Values);
            PlayerStatsCalculator.SortAndRank(snapshot.players, LeaderboardSortMode.HighScoreDesc);
            return snapshot;
        }

        public static void RecomputeAggregates(PlayerRecord rec)
        {
            if (rec == null) return;
            if (rec.history == null) rec.history = new List<MatchRecord>();

            rec.gamesPlayed = rec.history.Count;
            rec.hasMatchHistory = rec.gamesPlayed > 0;
            rec.totalScore = 0;
            rec.totalLinesCleared = 0;
            rec.bestLevel = 0;

            for (int i = 0; i < rec.history.Count; i++)
            {
                MatchRecord m = rec.history[i];
                rec.totalScore += Math.Max(0, m.score);
                rec.totalLinesCleared += Math.Max(0, m.lines);
                if (m.level > rec.bestLevel) rec.bestLevel = m.level;
                if (m.score > rec.highScore) rec.highScore = m.score;
            }

            rec.averageScore = rec.gamesPlayed > 0
                ? (double)rec.totalScore / rec.gamesPlayed
                : 0.0;
        }

        private static void MergeRecords(PlayerRecord target, PlayerRecord incoming)
        {
            if (incoming.highScore > target.highScore)
            {
                target.highScore = incoming.highScore;
                target.username = incoming.username;
                if (!string.IsNullOrEmpty(incoming.firstName)) target.firstName = incoming.firstName;
                if (!string.IsNullOrEmpty(incoming.lastName)) target.lastName = incoming.lastName;
            }
            if (incoming.history != null && incoming.history.Count > 0)
            {
                target.history.AddRange(incoming.history);
            }
            RecomputeAggregates(target);
        }

        // ==================== Minimal RFC 8259 JSON Recursive-Descent Parser ====================

        private static void SkipWhitespace(string s, ref int i)
        {
            while (i < s.Length)
            {
                char c = s[i];
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r') i++;
                else break;
            }
        }

        private static object ReadValue(string s, ref int i)
        {
            SkipWhitespace(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end of JSON.");
            char c = s[i];
            if (c == '{') return ReadObject(s, ref i);
            if (c == '[') return ReadArray(s, ref i);
            if (c == '"') return ReadString(s, ref i);
            if (c == 't') { ExpectLiteral(s, ref i, "true"); return true; }
            if (c == 'f') { ExpectLiteral(s, ref i, "false"); return false; }
            if (c == 'n') { ExpectLiteral(s, ref i, "null"); return null; }
            if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber(s, ref i);
            throw new FormatException("Unexpected character '" + c + "' at index " + i + ".");
        }

        private static Dictionary<string, object> ReadObject(string s, ref int i)
        {
            Dictionary<string, object> dict = new Dictionary<string, object>(StringComparer.Ordinal);
            i++; // consume '{'
            SkipWhitespace(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return dict; }

            while (true)
            {
                SkipWhitespace(s, ref i);
                if (i >= s.Length || s[i] != '"')
                    throw new FormatException("Expected string key at index " + i + ".");
                string key = ReadString(s, ref i);

                SkipWhitespace(s, ref i);
                if (i >= s.Length || s[i] != ':')
                    throw new FormatException("Expected ':' after key '" + key + "'.");
                i++;

                object val = ReadValue(s, ref i);
                dict[key] = val;

                SkipWhitespace(s, ref i);
                if (i >= s.Length) throw new FormatException("Unterminated JSON object.");
                if (s[i] == '}') { i++; return dict; }
                if (s[i] == ',') { i++; continue; }
                throw new FormatException("Expected ',' or '}' in object at index " + i + ".");
            }
        }

        private static List<object> ReadArray(string s, ref int i)
        {
            List<object> list = new List<object>();
            i++; // consume '['
            SkipWhitespace(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return list; }

            while (true)
            {
                list.Add(ReadValue(s, ref i));
                SkipWhitespace(s, ref i);
                if (i >= s.Length) throw new FormatException("Unterminated JSON array.");
                if (s[i] == ']') { i++; return list; }
                if (s[i] == ',') { i++; continue; }
                throw new FormatException("Expected ',' or ']' in array at index " + i + ".");
            }
        }

        private static string ReadString(string s, ref int i)
        {
            i++; // consume '"'
            StringBuilder sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c == '\\')
                {
                    if (i >= s.Length) throw new FormatException("Unterminated escape sequence.");
                    char esc = s[i++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 > s.Length) throw new FormatException("Invalid unicode escape.");
                            int code = int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                            sb.Append((char)code);
                            i += 4;
                            break;
                        default:
                            sb.Append(esc);
                            break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            throw new FormatException("Unterminated JSON string.");
        }

        private static double ReadNumber(string s, ref int i)
        {
            int start = i;
            if (s[i] == '-') i++;
            while (i < s.Length && char.IsDigit(s[i])) i++;
            if (i < s.Length && s[i] == '.')
            {
                i++;
                while (i < s.Length && char.IsDigit(s[i])) i++;
            }
            if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
            {
                i++;
                if (i < s.Length && (s[i] == '+' || s[i] == '-')) i++;
                while (i < s.Length && char.IsDigit(s[i])) i++;
            }
            string raw = s.Substring(start, i - start);
            return double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static void ExpectLiteral(string s, ref int i, string literal)
        {
            if (i + literal.Length > s.Length || string.CompareOrdinal(s, i, literal, 0, literal.Length) != 0)
            {
                throw new FormatException("Expected '" + literal + "' at index " + i + ".");
            }
            i += literal.Length;
        }

        private static string GetString(Dictionary<string, object> d, string key, string fallback)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return fallback;
            return v as string ?? Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        private static int GetInt(Dictionary<string, object> d, string key, int fallback)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return fallback;
            if (v is double)
            {
                double dv = (double)v;
                if (double.IsNaN(dv) || double.IsInfinity(dv)) return fallback;
                if (dv > int.MaxValue) return int.MaxValue;
                if (dv < int.MinValue) return int.MinValue;
                return (int)Math.Round(dv);
            }
            int parsed;
            if (int.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                return parsed;
            return fallback;
        }

        private static List<object> GetArray(Dictionary<string, object> d, string key)
        {
            object v;
            if (!d.TryGetValue(key, out v)) return null;
            return v as List<object>;
        }
    }
}
