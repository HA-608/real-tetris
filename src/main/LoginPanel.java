package main;

import javax.swing.*;
import java.awt.*;

/**
 * A Login Panel.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Displays first name, last name, and username fields before launching Tetris.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class LoginPanel extends JPanel {
    private final JTextField fNField;
    private final JTextField lNField;
    private final JTextField usernameField;
    private User currentUser;
    private final JFrame jFrame;

    public LoginPanel(JFrame frame) {
        this.jFrame = frame;
        setLayout(null);
        setBackground(new Color(15, 19, 32));
        setPreferredSize(new Dimension(1280, 720));

        JLabel titleLabel = new JLabel("TETRIS", SwingConstants.CENTER);
        titleLabel.setFont(new Font("SansSerif", Font.BOLD, 68));
        titleLabel.setForeground(new Color(0, 229, 255));
        titleLabel.setBounds(0, 90, 1280, 85);
        add(titleLabel);

        JLabel subtitle = new JLabel("Enter your player info to play & track high scores", SwingConstants.CENTER);
        subtitle.setFont(new Font("SansSerif", Font.PLAIN, 18));
        subtitle.setForeground(new Color(165, 185, 215));
        subtitle.setBounds(0, 175, 1280, 30);
        add(subtitle);

        JLabel fNLabel = new JLabel("First Name:");
        fNLabel.setFont(new Font("SansSerif", Font.PLAIN, 20));
        fNLabel.setForeground(Color.WHITE);
        fNLabel.setBounds(400, 250, 150, 35);
        add(fNLabel);

        fNField = createField(550, 250);
        add(fNField);

        JLabel lastNameLabel = new JLabel("Last Name:");
        lastNameLabel.setFont(new Font("SansSerif", Font.PLAIN, 20));
        lastNameLabel.setForeground(Color.WHITE);
        lastNameLabel.setBounds(400, 310, 150, 35);
        add(lastNameLabel);

        lNField = createField(550, 310);
        add(lNField);

        JLabel usernameLabel = new JLabel("Username:");
        usernameLabel.setFont(new Font("SansSerif", Font.PLAIN, 20));
        usernameLabel.setForeground(Color.WHITE);
        usernameLabel.setBounds(400, 370, 150, 35);
        add(usernameLabel);

        usernameField = createField(550, 370);
        add(usernameField);

        JButton submitButton = new JButton("START GAME");
        submitButton.setFont(new Font("SansSerif", Font.BOLD, 20));
        submitButton.setBounds(490, 450, 300, 52);
        submitButton.setBackground(new Color(52, 211, 88));
        submitButton.setForeground(new Color(10, 15, 25));
        submitButton.setFocusPainted(false);
        add(submitButton);

        JButton leaderboardButton = new JButton("VIEW LEADERBOARD");
        leaderboardButton.setFont(new Font("SansSerif", Font.BOLD, 18));
        leaderboardButton.setBounds(490, 520, 300, 46);
        leaderboardButton.setBackground(new Color(255, 193, 7));
        leaderboardButton.setForeground(new Color(10, 15, 25));
        leaderboardButton.setFocusPainted(false);
        add(leaderboardButton);

        submitButton.addActionListener(e -> submitFunction());
        fNField.addActionListener(e -> lNField.requestFocusInWindow());
        lNField.addActionListener(e -> usernameField.requestFocusInWindow());
        usernameField.addActionListener(e -> submitFunction());
        leaderboardButton.addActionListener(e -> displayLeaderboard());
    }

    private JTextField createField(int x, int y) {
        JTextField field = new JTextField();
        field.setFont(new Font("SansSerif", Font.PLAIN, 18));
        field.setBounds(x, y, 300, 38);
        field.setBackground(new Color(26, 33, 54));
        field.setForeground(Color.WHITE);
        field.setCaretColor(Color.WHITE);
        field.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(new Color(70, 95, 145)),
                BorderFactory.createEmptyBorder(4, 10, 4, 10)
        ));
        return field;
    }

    private void submitFunction() {
        String firstName = fNField.getText().replace(",", " ").trim();
        String lastName = lNField.getText().replace(",", " ").trim();
        String username = usernameField.getText().replace(",", " ").trim();

        if (firstName.isEmpty() || lastName.isEmpty() || username.isEmpty()) {
            JOptionPane.showMessageDialog(this, "Please fill in all fields!", "Error", JOptionPane.ERROR_MESSAGE);
            return;
        }

        if (ScoreManager.checkUsername(username)) {
            currentUser = ScoreManager.getNewUser(username);
            JOptionPane.showMessageDialog(
                    this,
                    "Welcome back, " + currentUser.getFirstName() + "!\nYour high score: " + currentUser.getHighScore(),
                    "Login Successful",
                    JOptionPane.INFORMATION_MESSAGE
            );
        } else {
            currentUser = new User(firstName, lastName, username);
            ScoreManager.saveUserToFile(currentUser);
            JOptionPane.showMessageDialog(
                    this,
                    "Account created! Welcome, " + firstName + "!",
                    "Registration Successful",
                    JOptionPane.INFORMATION_MESSAGE
            );
        }

        launchGame();
    }

    private void launchGame() {
        jFrame.getContentPane().removeAll();
        GamePanel gamePanel = new GamePanel(currentUser, jFrame);
        jFrame.add(gamePanel);
        jFrame.revalidate();
        jFrame.repaint();
        gamePanel.requestFocusInWindow();
        gamePanel.launchGame();
    }

    private void displayLeaderboard() {
        jFrame.getContentPane().removeAll();
        LeaderboardPanel leaderboardPanel = new LeaderboardPanel(jFrame);
        jFrame.add(leaderboardPanel);
        jFrame.revalidate();
        jFrame.repaint();
    }

    public User getCurrentUser() {
        return currentUser;
    }
}
