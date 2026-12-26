package main;

/**
 * Immutable record of a single completed Tetris match for persistent player statistics.
 */
public class ScoreHistoryEntry {
    private final int score;
    private final int lines;
    private final int level;
    private final String playedAtUtc;

    public ScoreHistoryEntry(int score, int lines, int level, String playedAtUtc) {
        this.score = Math.max(0, score);
        this.lines = Math.max(0, lines);
        this.level = Math.max(1, level);
        this.playedAtUtc = playedAtUtc == null ? "" : playedAtUtc;
    }

    public int getScore() {
        return score;
    }

    public int getLines() {
        return lines;
    }

    public int getLevel() {
        return level;
    }

    public String getPlayedAtUtc() {
        return playedAtUtc;
    }
}
