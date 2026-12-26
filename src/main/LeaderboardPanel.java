package main;

import javax.swing.*;
import javax.swing.table.DefaultTableCellRenderer;
import javax.swing.table.DefaultTableModel;
import java.awt.*;
import java.util.List;

/**
 * A Leaderboard Panel.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Displays the maximum scores of all users sorted descending.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class LeaderboardPanel extends JPanel {
    private final JFrame jFrame;
    private final DefaultTableModel tableModel;
    private final User currentUser;

    public LeaderboardPanel(JFrame frame) {
        this(frame, null);
    }

    public LeaderboardPanel(JFrame frame, User user) {
        this.jFrame = frame;
        this.currentUser = user;
        setLayout(null);
        setBackground(new Color(15, 19, 32));
        setPreferredSize(new Dimension(1280, 720));

        JLabel titleLabel = new JLabel("LEADERBOARD", SwingConstants.CENTER);
        titleLabel.setFont(new Font("SansSerif", Font.BOLD, 52));
        titleLabel.setForeground(new Color(255, 214, 0));
        titleLabel.setBounds(0, 32, 1280, 64);
        add(titleLabel);

        String[] columnNames = {"Rank", "Username", "Name", "High Score"};
        tableModel = new DefaultTableModel(columnNames, 0) {
            @Override
            public boolean isCellEditable(int row, int column) {
                return false;
            }
        };

        JTable leaderboardTable = new JTable(tableModel);
        leaderboardTable.setFont(new Font("SansSerif", Font.PLAIN, 18));
        leaderboardTable.setRowHeight(36);
        leaderboardTable.setBackground(new Color(24, 30, 48));
        leaderboardTable.setForeground(Color.WHITE);
        leaderboardTable.setGridColor(new Color(55, 70, 105));
        leaderboardTable.setSelectionBackground(new Color(45, 75, 130));
        leaderboardTable.setSelectionForeground(Color.WHITE);
        leaderboardTable.getTableHeader().setFont(new Font("SansSerif", Font.BOLD, 20));
        leaderboardTable.getTableHeader().setBackground(new Color(32, 42, 68));
        leaderboardTable.getTableHeader().setForeground(new Color(0, 229, 255));

        DefaultTableCellRenderer centerRenderer = new DefaultTableCellRenderer();
        centerRenderer.setHorizontalAlignment(JLabel.CENTER);
        for (int i = 0; i < leaderboardTable.getColumnCount(); i++) {
            leaderboardTable.getColumnModel().getColumn(i).setCellRenderer(centerRenderer);
        }

        JScrollPane scrollPane = new JScrollPane(leaderboardTable);
        scrollPane.setBounds(200, 120, 880, 450);
        scrollPane.getViewport().setBackground(new Color(24, 30, 48));
        scrollPane.setBorder(BorderFactory.createLineBorder(new Color(65, 85, 130), 2));
        add(scrollPane);

        JButton backButton = new JButton(currentUser == null ? "BACK TO LOGIN" : "PLAY AGAIN");
        backButton.setFont(new Font("SansSerif", Font.BOLD, 20));
        backButton.setBounds(currentUser == null ? 390 : 280, 600, 220, 50);
        backButton.setBackground(new Color(52, 211, 88));
        backButton.setForeground(new Color(10, 15, 25)); // readable dark text on green
        backButton.setFocusPainted(false);
        add(backButton);

        JButton unity3DButton = new JButton("3D LEADERBOARD");
        unity3DButton.setFont(new Font("SansSerif", Font.BOLD, 19));
        unity3DButton.setBounds(currentUser == null ? 650 : 530, 600, 240, 50);
        unity3DButton.setBackground(new Color(0, 200, 235));
        unity3DButton.setForeground(new Color(8, 14, 24));
        unity3DButton.setFocusPainted(false);
        unity3DButton.addActionListener(e -> UnityLauncher.launch(this));
        add(unity3DButton);

        if (currentUser != null) {
            JButton mainMenuButton = new JButton("MAIN MENU");
            mainMenuButton.setFont(new Font("SansSerif", Font.BOLD, 20));
            mainMenuButton.setBounds(800, 600, 220, 50);
            mainMenuButton.setBackground(new Color(255, 75, 85));
            mainMenuButton.setForeground(Color.WHITE);
            mainMenuButton.setFocusPainted(false);
            add(mainMenuButton);

            mainMenuButton.addActionListener(e -> goBackToLogin());
        }

        backButton.addActionListener(e -> {
            if (currentUser == null) {
                goBackToLogin();
            } else {
                playAgain();
            }
        });

        loadLeaderboard();
    }

    private void loadLeaderboard() {
        tableModel.setRowCount(0);
        List<User> users = ScoreManager.getLeaderboard();

        int rank = 1;
        for (User user : users) {
            tableModel.addRow(new Object[]{
                    rank++,
                    user.getUsername(),
                    user.getFirstName() + " " + user.getLastName(),
                    user.getHighScore()
            });
        }

        if (users.isEmpty()) {
            tableModel.addRow(new Object[]{"-", "No players yet", "-", "0"});
        }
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

    private void goBackToLogin() {
        jFrame.getContentPane().removeAll();
        LoginPanel loginPanel = new LoginPanel(jFrame);
        jFrame.add(loginPanel);
        jFrame.revalidate();
        jFrame.repaint();
    }
}
