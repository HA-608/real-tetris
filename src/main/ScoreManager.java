package main;

import java.io.*;
import java.util.*;

/**
 * The Score Manager class.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Uses file I/O to persist player high scores safely for the leaderboard.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class ScoreManager {
    private static final String SCORES_FILE = "scores.txt";

    private static String sanitize(String value) {
        if (value == null) return "";
        return value.replace(",", " ").replace("\n", " ").replace("\r", " ").trim();
    }

    public static void saveUserToFile(User user) {
        User clean = new User(
                sanitize(user.getFirstName()),
                sanitize(user.getLastName()),
                sanitize(user.getUsername())
        );
        clean.setHighScore(user.getHighScore());

        try (BufferedWriter writer = new BufferedWriter(new FileWriter(SCORES_FILE, true))) {
            writer.write(clean.toString());
            writer.newLine();
        } catch (IOException e) {
            e.printStackTrace();
        }
    }

    public static void updateHighScore(String username, int newScore) {
        String cleanName = sanitize(username);
        List<String> lines = new ArrayList<>();
        boolean updated = false;
        File file = new File(SCORES_FILE);

        if (!file.exists()) {
            return;
        }

        try (BufferedReader reader = new BufferedReader(new FileReader(file))) {
            String line;
            while ((line = reader.readLine()) != null) {
                if (line.trim().isEmpty()) continue;
                String[] parts = line.split(",");
                if (parts.length >= 4 && parts[0].equalsIgnoreCase(cleanName)) {
                    int currentScore = parseScoreSafe(parts[3]);
                    if (newScore > currentScore) {
                        parts[3] = String.valueOf(newScore);
                        line = String.join(",", parts);
                    }
                    updated = true;
                }
                lines.add(line);
            }
        } catch (IOException e) {
            e.printStackTrace();
            return;
        }

        if (updated) {
            try (BufferedWriter writer = new BufferedWriter(new FileWriter(file))) {
                for (String line : lines) {
                    writer.write(line);
                    writer.newLine();
                }
            } catch (IOException e) {
                e.printStackTrace();
            }
        }
    }

    private static int parseScoreSafe(String raw) {
        try {
            return Integer.parseInt(raw.trim());
        } catch (NumberFormatException e) {
            return 0;
        }
    }

    public static List<User> loadAllUsers() {
        List<User> users = new ArrayList<>();
        File file = new File(SCORES_FILE);

        if (!file.exists()) {
            return users;
        }

        try (BufferedReader reader = new BufferedReader(new FileReader(file))) {
            String line;
            while ((line = reader.readLine()) != null) {
                if (line.trim().isEmpty()) continue;
                String[] parts = line.split(",");
                if (parts.length >= 4) {
                    User user = new User(parts[1].trim(), parts[2].trim(), parts[0].trim());
                    user.setHighScore(parseScoreSafe(parts[3]));
                    users.add(user);
                }
            }
        } catch (IOException e) {
            e.printStackTrace();
        }

        return users;
    }

    public static List<User> getLeaderboard() {
        List<User> users = loadAllUsers();
        users.sort((u1, u2) -> Integer.compare(u2.getHighScore(), u1.getHighScore()));
        return users;
    }

    public static boolean checkUsername(String username) {
        return getNewUser(username) != null;
    }

    public static User getNewUser(String username) {
        String cleanName = sanitize(username);
        for (User user : loadAllUsers()) {
            if (user.getUsername().equalsIgnoreCase(cleanName)) {
                return user;
            }
        }
        return null;
    }
}
