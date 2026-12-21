package main;

import javax.swing.*;
import java.awt.*;

/**
 * The end game panel.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Displays final stats and navigation after a game ends.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class GameOverPanel extends JPanel {
    private final JFrame jFrame;
    private final User currentUser;

    public GameOverPanel(JFrame frame, User user, int score, int lines) {
        this.jFrame = frame;
        this.currentUser = user;

        setLayout(null);
        setBackground(new Color(15, 19, 32));
        setPreferredSize(new Dimension(1280, 720));

        JLabel gameOverLabel = new JLabel("GAME OVER", SwingConstants.CENTER);
        gameOverLabel.setFont(new Font("SansSerif", Font.BOLD, 68));
        gameOverLabel.setForeground(new Color(255, 75, 85));
        gameOverLabel.setBounds(0, 95, 1280, 85);
        add(gameOverLabel);

        String username = user != null ? user.getUsername() : "Guest";
        int highScore = user != null ? user.getHighScore() : score;

        JLabel playerLabel = new JLabel("Player: " + username, SwingConstants.CENTER);
        playerLabel.setFont(new Font("SansSerif", Font.PLAIN, 28));
        playerLabel.setForeground(Color.WHITE);
        playerLabel.setBounds(0, 200, 1280, 40);
        add(playerLabel);

        JLabel scoreLabel = new JLabel("Final Score: " + score, SwingConstants.CENTER);
        scoreLabel.setFont(new Font("SansSerif", Font.BOLD, 42));
        scoreLabel.setForeground(new Color(255, 214, 0));
        scoreLabel.setBounds(0, 265, 1280, 52);
        add(scoreLabel);

        JLabel linesLabel = new JLabel("Lines Cleared: " + lines, SwingConstants.CENTER);
        linesLabel.setFont(new Font("SansSerif", Font.PLAIN, 28));
        linesLabel.setForeground(new Color(0, 229, 255));
        linesLabel.setBounds(0, 332, 1280, 40);
        add(linesLabel);

        JLabel highScoreLabel = new JLabel("Your High Score: " + highScore, SwingConstants.CENTER);
        highScoreLabel.setFont(new Font("SansSerif", Font.BOLD, 24));
        highScoreLabel.setForeground(new Color(52, 211, 88));
        highScoreLabel.setBounds(0, 390, 1280, 35);
        add(highScoreLabel);

        JButton playAgainButton = new JButton("PLAY AGAIN");
        playAgainButton.setFont(new Font("SansSerif", Font.BOLD, 24));
        playAgainButton.setBounds(390, 475, 230, 58);
        playAgainButton.setBackground(new Color(52, 211, 88));
        playAgainButton.setForeground(new Color(10, 15, 25));
        playAgainButton.setFocusPainted(false);
        add(playAgainButton);

        JButton leaderboardButton = new JButton("LEADERBOARD");
        leaderboardButton.setFont(new Font("SansSerif", Font.BOLD, 22));
        leaderboardButton.setBounds(660, 475, 230, 58);
        leaderboardButton.setBackground(new Color(255, 193, 7));
        leaderboardButton.setForeground(new Color(10, 15, 25));
        leaderboardButton.setFocusPainted(false);
        add(leaderboardButton);

        JButton mainMenuButton = new JButton("MAIN MENU");
        mainMenuButton.setFont(new Font("SansSerif", Font.BOLD, 20));
        mainMenuButton.setBounds(520, 558, 240, 50);
        mainMenuButton.setBackground(new Color(200, 210, 228));
        mainMenuButton.setForeground(new Color(10, 15, 25));
        mainMenuButton.setFocusPainted(false);
        add(mainMenuButton);

        playAgainButton.addActionListener(e -> playAgain());
        leaderboardButton.addActionListener(e -> displayLeaderboard());
        mainMenuButton.addActionListener(e -> returnMainMenu());
    }

    private void playAgain() {
        jFrame.getContentPane().removeAll();
        GamePanel gamePanel = new GamePanel(currentUser, jFrame);
        gamePanel.resetGame();
        jFrame.add(gamePanel);
        jFrame.revalidate();
        jFrame.repaint();
        gamePanel.requestFocusInWindow();
        gamePanel.launchGame();
    }

    private void displayLeaderboard() {
        jFrame.getContentPane().removeAll();
        LeaderboardPanel leaderboardPanel = new LeaderboardPanel(jFrame, currentUser);
        jFrame.add(leaderboardPanel);
        jFrame.revalidate();
        jFrame.repaint();
    }

    private void returnMainMenu() {
        jFrame.getContentPane().removeAll();
        LoginPanel loginPanel = new LoginPanel(jFrame);
        jFrame.add(loginPanel);
        jFrame.revalidate();
        jFrame.repaint();
    }
}
