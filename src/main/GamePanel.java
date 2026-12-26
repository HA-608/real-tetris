package main;

import javax.swing.*;
import java.awt.*;

/**
 * The Main Game Panel.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Java class GamePanel.java displays the panel in which the user plays Tetris.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class GamePanel extends JPanel implements Runnable {
    public static final int WIDTH = 1280;
    public static final int HEIGHT = 720;
    private static final int FPS = 60;

    private volatile Thread gameThread;
    private final PlayManager playManager;
    private final User currentUser;
    private boolean scoreUpdated = false;
    private boolean gameOverShown = false;
    private Timer gameOverTimer;
    private JFrame jFrame;

    public GamePanel(User user) {
        this(user, null);
    }

    public GamePanel(User user, JFrame frame) {
        this.currentUser = user;
        this.jFrame = frame;
        this.setPreferredSize(new Dimension(WIDTH, HEIGHT));
        this.setBackground(new Color(11, 14, 24));
        this.setLayout(null);
        this.addKeyListener(new KeyHandler());
        this.setFocusable(true);
        this.setDoubleBuffered(true);

        playManager = new PlayManager();
        if (currentUser != null) {
            playManager.setHighScore(currentUser.getHighScore());
        }
    }

    public void setjFrame(JFrame frame) {
        this.jFrame = frame;
    }

    public void resetGame() {
        stopGameOverTimer();
        scoreUpdated = false;
        gameOverShown = false;
        playManager.resetGame();
        if (currentUser != null) {
            playManager.setHighScore(currentUser.getHighScore());
        }
    }

    private void stopGameOverTimer() {
        if (gameOverTimer != null) {
            gameOverTimer.stop();
            gameOverTimer = null;
        }
    }

    public void launchGame() {
        stopGameOverTimer();
        KeyHandler.reset();
        gameThread = new Thread(this, "TetrisGameLoop");
        gameThread.start();
    }

    @Override
    public void run() {
        final double drawInterval = 1_000_000_000.0 / FPS;
        double delta = 0;
        long lastTime = System.nanoTime();

        while (gameThread == Thread.currentThread()) {
            long currentTime = System.nanoTime();
            delta += (currentTime - lastTime) / drawInterval;
            lastTime = currentTime;

            if (delta >= 1) {
                update();
                repaint();
                delta = Math.min(delta - 1, 2); // avoid spiral of death after window drag
            } else {
                try {
                    Thread.sleep(2);
                } catch (InterruptedException e) {
                    Thread.currentThread().interrupt();
                    break;
                }
            }
        }
    }

    public void update() {
        if (!KeyHandler.pausePressed && !playManager.isGameOver()) {
            playManager.update();
        }

        if (playManager.isGameOver() && !scoreUpdated) {
            scoreUpdated = true;
            int finalScore = playManager.getScore();
            if (currentUser != null) {
                ScoreManager.recordGameResult(
                        currentUser,
                        finalScore,
                        playManager.getLinesCleared(),
                        playManager.getLevel()
                );
            }

            gameOverTimer = new Timer(1600, e -> showGameOverScreen());
            gameOverTimer.setRepeats(false);
            gameOverTimer.start();
        }
    }

    private void showGameOverScreen() {
        if (gameOverShown || jFrame == null) return;
        gameOverShown = true;
        gameThread = null;

        SwingUtilities.invokeLater(() -> {
            jFrame.getContentPane().removeAll();
            GameOverPanel gameOverPanel = new GameOverPanel(
                    jFrame,
                    currentUser,
                    playManager.getScore(),
                    playManager.getLinesCleared()
            );
            jFrame.add(gameOverPanel);
            jFrame.revalidate();
            jFrame.repaint();
        });
    }

    @Override
    protected void paintComponent(Graphics g) {
        super.paintComponent(g);
        playManager.draw((Graphics2D) g);
    }
}
