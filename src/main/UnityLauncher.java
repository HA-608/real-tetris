package main;

import javax.swing.*;
import java.awt.*;
import java.io.File;
import java.io.IOException;
import java.util.Arrays;
import java.util.List;

/**
 * Launches the companion Unity 3D Leaderboard & Player Statistics application
 * after synchronizing leaderboard_data.json from the existing scoring system.
 */
public class UnityLauncher {
    private static final String ENV_EXE = "UNITY_LEADERBOARD_EXE";

    private static final List<String> DEFAULT_CANDIDATES = Arrays.asList(
            "TetrisLeaderboard3D/Builds/Windows/TetrisLeaderboard3D.exe",
            "../TetrisLeaderboard3D/Builds/Windows/TetrisLeaderboard3D.exe",
            "TetrisLeaderboard3D.exe"
    );

    public static void launch(Component parent) {
        LeaderboardSync.syncFromScoresFile();
        File jsonFile = LeaderboardSync.getPrimaryJsonFile();
        File exe = findExecutable();

        if (exe == null) {
            JOptionPane.showMessageDialog(
                    parent,
                    "Latest score data has been synced to:\n" + jsonFile.getAbsolutePath() + "\n\n"
                            + "The built Unity 3D executable was not found yet.\n"
                            + "Build it in Unity using: Tools -> Tetris 3D -> Build Windows Executable\n"
                            + "(Expected path: TetrisLeaderboard3D/Builds/Windows/TetrisLeaderboard3D.exe)\n\n"
                            + "See UNITY_GUIDE.md for setup and build instructions.",
                    "Unity 3D Leaderboard Not Built Yet",
                    JOptionPane.INFORMATION_MESSAGE
            );
            return;
        }

        try {
            ProcessBuilder pb = new ProcessBuilder(
                    exe.getAbsolutePath(),
                    "--data",
                    jsonFile.getAbsolutePath()
            );
            pb.directory(exe.getParentFile());
            pb.start();
        } catch (IOException ex) {
            JOptionPane.showMessageDialog(
                    parent,
                    "Could not launch the Unity 3D Leaderboard:\n" + ex.getMessage(),
                    "Launch Error",
                    JOptionPane.ERROR_MESSAGE
            );
        }
    }

    public static File findExecutable() {
        String envPath = System.getenv(ENV_EXE);
        if (envPath != null && !envPath.trim().isEmpty()) {
            File envFile = new File(envPath.trim());
            if (envFile.exists() && envFile.isFile()) {
                return envFile;
            }
        }
        for (String candidate : DEFAULT_CANDIDATES) {
            File f = new File(candidate);
            if (f.exists() && f.isFile()) {
                return f.getAbsoluteFile();
            }
        }
        return null;
    }
}
