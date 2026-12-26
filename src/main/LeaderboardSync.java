package main;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.*;
import java.time.Instant;
import java.util.*;

/**
 * Synchronizes the existing scores.txt file and recorded match history into
 * leaderboard_data.json so the Unity 3D Leaderboard application can read
 * accurate, real-time player statistics with zero external dependencies.
 */
public class LeaderboardSync {
    public static final String JSON_FILE = "leaderboard_data.json";
    public static final String UNITY_STREAMING_JSON = "TetrisLeaderboard3D/Assets/StreamingAssets/leaderboard_data.json";
    private static final int SCHEMA_VERSION = 1;

    private static class PlayerRecord {
        String username;
        String firstName;
        String lastName;
        int highScore;
        final List<ScoreHistoryEntry> history = new ArrayList<>();

        PlayerRecord(String username, String firstName, String lastName, int highScore) {
            this.username = username;
            this.firstName = firstName;
            this.lastName = lastName;
            this.highScore = Math.max(0, highScore);
        }

        int getGamesPlayed() {
            return history.size();
        }

        long getTotalScore() {
            long sum = 0;
            for (ScoreHistoryEntry e : history) {
                sum += e.getScore();
            }
            return sum;
        }

        double getAverageScore() {
            if (history.isEmpty()) return 0.0;
            return (double) getTotalScore() / history.size();
        }

        int getTotalLines() {
            int sum = 0;
            for (ScoreHistoryEntry e : history) {
                sum += e.getLines();
            }
            return sum;
        }

        int getBestLevel() {
            int best = 0;
            for (ScoreHistoryEntry e : history) {
                if (e.getLevel() > best) best = e.getLevel();
            }
            return best;
        }
    }

    /** Records a completed match and exports updated JSON files. */
    public static synchronized void recordMatch(User user, int score, int linesCleared, int level) {
        if (user == null) return;
        Map<String, PlayerRecord> records = loadExistingRecords();
        mergeScoresFile(records);

        String key = safeTrim(user.getUsername()).toLowerCase(Locale.ROOT);
        if (key.isEmpty()) return;

        PlayerRecord rec = records.get(key);
        if (rec == null) {
            rec = new PlayerRecord(
                    safeTrim(user.getUsername()),
                    safeTrim(user.getFirstName()),
                    safeTrim(user.getLastName()),
                    Math.max(user.getHighScore(), score)
            );
            records.put(key, rec);
        } else if (score > rec.highScore) {
            rec.highScore = score;
        }

        String timestamp = Instant.now().toString();
        rec.history.add(new ScoreHistoryEntry(score, linesCleared, level, timestamp));
        writeSnapshot(records);
    }

    /** Rebuilds leaderboard_data.json from scores.txt while preserving any real match history. */
    public static synchronized void syncFromScoresFile() {
        Map<String, PlayerRecord> records = loadExistingRecords();
        mergeScoresFile(records);
        writeSnapshot(records);
    }

    public static File getPrimaryJsonFile() {
        return new File(JSON_FILE).getAbsoluteFile();
    }

    private static void mergeScoresFile(Map<String, PlayerRecord> records) {
        List<User> users = ScoreManager.loadAllUsers();
        for (User u : users) {
            String username = safeTrim(u.getUsername());
            if (username.isEmpty()) continue;
            String key = username.toLowerCase(Locale.ROOT);
            PlayerRecord existing = records.get(key);
            if (existing == null) {
                records.put(key, new PlayerRecord(
                        username,
                        safeTrim(u.getFirstName()),
                        safeTrim(u.getLastName()),
                        u.getHighScore()
                ));
            } else {
                // Keep highest score; prefer casing from the highest-scoring legacy record
                if (u.getHighScore() > existing.highScore) {
                    existing.highScore = u.getHighScore();
                    existing.username = username;
                    if (!safeTrim(u.getFirstName()).isEmpty()) existing.firstName = safeTrim(u.getFirstName());
                    if (!safeTrim(u.getLastName()).isEmpty()) existing.lastName = safeTrim(u.getLastName());
                }
            }
        }
    }

    private static Map<String, PlayerRecord> loadExistingRecords() {
        Map<String, PlayerRecord> map = new LinkedHashMap<>();
        Path path = Paths.get(JSON_FILE);
        if (!Files.exists(path)) {
            return map;
        }

        try {
            String content = new String(Files.readAllBytes(path), StandardCharsets.UTF_8);
            parseExistingJson(content, map);
        } catch (Exception e) {
            // Corrupt JSON should not crash the game; fall back to rebuilding from scores.txt
            System.err.println("[LeaderboardSync] Warning: could not parse existing " + JSON_FILE + " (" + e.getMessage() + "). Rebuilding.");
        }
        return map;
    }

    /**
     * Minimal safe parser for the schema emitted by this class so we preserve real match history
     * across sessions without introducing any third-party JSON library.
     */
    private static void parseExistingJson(String json, Map<String, PlayerRecord> out) {
        if (json == null || json.trim().isEmpty()) return;
        int playersIdx = json.indexOf("\"players\"");
        if (playersIdx < 0) return;
        int arrStart = json.indexOf('[', playersIdx);
        if (arrStart < 0) return;
        int arrEnd = findMatchingBracket(json, arrStart, '[', ']');
        if (arrEnd < 0) return;

        List<String> playerObjects = splitTopLevelObjects(json.substring(arrStart + 1, arrEnd));
        for (String obj : playerObjects) {
            String username = readJsonString(obj, "username");
            if (username == null || username.trim().isEmpty()) continue;
            String firstName = defaultStr(readJsonString(obj, "firstName"));
            String lastName = defaultStr(readJsonString(obj, "lastName"));
            int highScore = readJsonInt(obj, "highScore", 0);

            PlayerRecord rec = new PlayerRecord(username.trim(), firstName.trim(), lastName.trim(), highScore);

            int histIdx = obj.indexOf("\"history\"");
            if (histIdx >= 0) {
                int hStart = obj.indexOf('[', histIdx);
                if (hStart >= 0) {
                    int hEnd = findMatchingBracket(obj, hStart, '[', ']');
                    if (hEnd > hStart) {
                        List<String> histObjs = splitTopLevelObjects(obj.substring(hStart + 1, hEnd));
                        for (String h : histObjs) {
                            int hs = readJsonInt(h, "score", 0);
                            int hl = readJsonInt(h, "lines", 0);
                            int hv = readJsonInt(h, "level", 1);
                            String ts = defaultStr(readJsonString(h, "playedAtUtc"));
                            rec.history.add(new ScoreHistoryEntry(hs, hl, hv, ts));
                        }
                    }
                }
            }
            out.put(rec.username.toLowerCase(Locale.ROOT), rec);
        }
    }

    private static void writeSnapshot(Map<String, PlayerRecord> records) {
        List<PlayerRecord> sorted = new ArrayList<>(records.values());
        sorted.sort((a, b) -> {
            int cmp = Integer.compare(b.highScore, a.highScore);
            if (cmp != 0) return cmp;
            return a.username.compareToIgnoreCase(b.username);
        });

        StringBuilder sb = new StringBuilder();
        sb.append("{\n");
        sb.append("  \"schemaVersion\": ").append(SCHEMA_VERSION).append(",\n");
        sb.append("  \"lastUpdatedUtc\": \"").append(escapeJson(Instant.now().toString())).append("\",\n");
        sb.append("  \"source\": \"java-swing-tetris\",\n");
        sb.append("  \"players\": [");

        if (!sorted.isEmpty()) {
            sb.append("\n");
        }

        for (int i = 0; i < sorted.size(); i++) {
            PlayerRecord p = sorted.get(i);
            sb.append("    {\n");
            sb.append("      \"username\": \"").append(escapeJson(p.username)).append("\",\n");
            sb.append("      \"firstName\": \"").append(escapeJson(p.firstName)).append("\",\n");
            sb.append("      \"lastName\": \"").append(escapeJson(p.lastName)).append("\",\n");
            sb.append("      \"highScore\": ").append(p.highScore).append(",\n");
            sb.append("      \"gamesPlayed\": ").append(p.getGamesPlayed()).append(",\n");
            sb.append("      \"totalScore\": ").append(p.getTotalScore()).append(",\n");
            sb.append("      \"averageScore\": ").append(String.format(Locale.US, "%.2f", p.getAverageScore())).append(",\n");
            sb.append("      \"totalLinesCleared\": ").append(p.getTotalLines()).append(",\n");
            sb.append("      \"bestLevel\": ").append(p.getBestLevel()).append(",\n");
            sb.append("      \"hasMatchHistory\": ").append(!p.history.isEmpty()).append(",\n");
            sb.append("      \"history\": [");

            if (!p.history.isEmpty()) {
                sb.append("\n");
                for (int j = 0; j < p.history.size(); j++) {
                    ScoreHistoryEntry e = p.history.get(j);
                    sb.append("        { \"score\": ").append(e.getScore())
                      .append(", \"lines\": ").append(e.getLines())
                      .append(", \"level\": ").append(e.getLevel())
                      .append(", \"playedAtUtc\": \"").append(escapeJson(e.getPlayedAtUtc())).append("\" }");
                    if (j < p.history.size() - 1) sb.append(",");
                    sb.append("\n");
                }
                sb.append("      ");
            }
            sb.append("]\n");
            sb.append("    }");
            if (i < sorted.size() - 1) sb.append(",");
            sb.append("\n");
        }

        sb.append("  ]\n");
        sb.append("}\n");

        String json = sb.toString();
        writeFileAtomic(Paths.get(JSON_FILE), json);

        // Also mirror into Unity StreamingAssets when the Unity project folder is present
        Path unityDir = Paths.get(UNITY_STREAMING_JSON).getParent();
        if (unityDir != null && Files.exists(unityDir)) {
            writeFileAtomic(Paths.get(UNITY_STREAMING_JSON), json);
        }
    }

    private static void writeFileAtomic(Path target, String content) {
        try {
            Path temp = target.resolveSibling(target.getFileName().toString() + ".tmp");
            Files.write(temp, content.getBytes(StandardCharsets.UTF_8));
            try {
                Files.move(temp, target, StandardCopyOption.REPLACE_EXISTING, StandardCopyOption.ATOMIC_MOVE);
            } catch (AtomicMoveNotSupportedException ex) {
                Files.move(temp, target, StandardCopyOption.REPLACE_EXISTING);
            }
        } catch (IOException e) {
            System.err.println("[LeaderboardSync] Failed to write " + target + ": " + e.getMessage());
        }
    }

    private static String escapeJson(String s) {
        if (s == null) return "";
        StringBuilder out = new StringBuilder(s.length() + 8);
        for (int i = 0; i < s.length(); i++) {
            char c = s.charAt(i);
            switch (c) {
                case '\\': out.append("\\\\"); break;
                case '"': out.append("\\\""); break;
                case '\b': out.append("\\b"); break;
                case '\f': out.append("\\f"); break;
                case '\n': out.append("\\n"); break;
                case '\r': out.append("\\r"); break;
                case '\t': out.append("\\t"); break;
                default:
                    if (c < 0x20) {
                        out.append(String.format(Locale.US, "\\u%04x", (int) c));
                    } else {
                        out.append(c);
                    }
            }
        }
        return out.toString();
    }

    private static String safeTrim(String s) {
        return s == null ? "" : s.trim();
    }

    private static String defaultStr(String s) {
        return s == null ? "" : s;
    }

    private static int findMatchingBracket(String s, int openIdx, char open, char close) {
        int depth = 0;
        boolean inStr = false;
        boolean escape = false;
        for (int i = openIdx; i < s.length(); i++) {
            char c = s.charAt(i);
            if (escape) { escape = false; continue; }
            if (c == '\\' && inStr) { escape = true; continue; }
            if (c == '"') { inStr = !inStr; continue; }
            if (inStr) continue;
            if (c == open) depth++;
            else if (c == close) {
                depth--;
                if (depth == 0) return i;
            }
        }
        return -1;
    }

    private static List<String> splitTopLevelObjects(String s) {
        List<String> result = new ArrayList<>();
        int i = 0;
        while (i < s.length()) {
            int start = s.indexOf('{', i);
            if (start < 0) break;
            int end = findMatchingBracket(s, start, '{', '}');
            if (end < 0) break;
            result.add(s.substring(start, end + 1));
            i = end + 1;
        }
        return result;
    }

    private static String readJsonString(String obj, String key) {
        String needle = "\"" + key + "\"";
        int idx = obj.indexOf(needle);
        if (idx < 0) return null;
        int colon = obj.indexOf(':', idx + needle.length());
        if (colon < 0) return null;
        int start = obj.indexOf('"', colon + 1);
        if (start < 0) return null;
        StringBuilder sb = new StringBuilder();
        boolean escape = false;
        for (int i = start + 1; i < obj.length(); i++) {
            char c = obj.charAt(i);
            if (escape) {
                switch (c) {
                    case 'n': sb.append('\n'); break;
                    case 'r': sb.append('\r'); break;
                    case 't': sb.append('\t'); break;
                    case '"': sb.append('"'); break;
                    case '\\': sb.append('\\'); break;
                    default: sb.append(c); break;
                }
                escape = false;
            } else if (c == '\\') {
                escape = true;
            } else if (c == '"') {
                return sb.toString();
            } else {
                sb.append(c);
            }
        }
        return null;
    }

    private static int readJsonInt(String obj, String key, int fallback) {
        String needle = "\"" + key + "\"";
        int idx = obj.indexOf(needle);
        if (idx < 0) return fallback;
        int colon = obj.indexOf(':', idx + needle.length());
        if (colon < 0) return fallback;
        int i = colon + 1;
        while (i < obj.length() && Character.isWhitespace(obj.charAt(i))) i++;
        int start = i;
        while (i < obj.length() && (Character.isDigit(obj.charAt(i)) || obj.charAt(i) == '-')) i++;
        if (i == start) return fallback;
        try {
            return Integer.parseInt(obj.substring(start, i));
        } catch (NumberFormatException e) {
            return fallback;
        }
    }

    /** Standalone entry point to refresh leaderboard_data.json from scores.txt. */
    public static void main(String[] args) {
        syncFromScoresFile();
        System.out.println("Synced leaderboard JSON: " + getPrimaryJsonFile().getAbsolutePath());
    }
}
