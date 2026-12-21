package main;

import tetromino.*;

import java.awt.*;
import java.util.ArrayList;
import java.util.Collections;
import java.util.LinkedList;
import java.util.List;
import java.util.Queue;

/**
 * A Play Manager class.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Handles Tetris game state, 7-bag piece generation, hold/next queues,
 * ghost piece, level progression, line clears, combo scoring, and rendering.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class PlayManager {
    public static final int COLS = 10;
    public static final int ROWS = 20;
    public final int WIDTH = COLS * Block.SIZE;   // 300
    public final int HEIGHT = ROWS * Block.SIZE;  // 600

    public static int left_x;
    public static int right_x;
    public static int top_y;
    public static int bottom_y;

    public static ArrayList<Block> staticBlocks = new ArrayList<>();

    private final int MINO_START_X;
    private final int MINO_START_Y;

    private Mino currentMino;
    private Mino nextMino;
    private Mino heldMino;
    private boolean holdUsed = false;

    private final Queue<Integer> bag = new LinkedList<>();

    private int score = 0;
    private int linesCleared = 0;
    private int level = 1;
    private int combo = -1;
    private int highScore = 0;

    public int dropInterval = 48; // frames per drop at level 1
    private boolean gameOver = false;

    // DAS/ARR input timing (in frames at 60 FPS)
    private static final int DAS_FRAMES = 9;
    private static final int ARR_FRAMES = 2;
    private static final int SOFT_DROP_ARR = 2;
    private int moveDir = 0; // -1 left, 1 right, 0 none
    private int dasCounter = 0;
    private int arrCounter = 0;
    private int softDropCounter = 0;

    // Clear flash feedback
    private String lastActionText = "";
    private int lastActionTimer = 0;

    public PlayManager() {
        left_x = (GamePanel.WIDTH / 2) - (WIDTH / 2);
        right_x = left_x + WIDTH;
        top_y = (GamePanel.HEIGHT - HEIGHT) / 2;
        bottom_y = top_y + HEIGHT;

        MINO_START_X = left_x + (COLS / 2 - 1) * Block.SIZE;
        MINO_START_Y = top_y + Block.SIZE;

        resetGame();
    }

    public void setHighScore(int highScore) {
        this.highScore = Math.max(0, highScore);
    }

    private void refillBag() {
        List<Integer> seven = new ArrayList<>();
        for (int i = 0; i < 7; i++) {
            seven.add(i);
        }
        Collections.shuffle(seven);
        bag.addAll(seven);
    }

    private Mino createMinoByType(int type) {
        switch (type) {
            case 0: return new Mino_Z1();
            case 1: return new Mino_Z2();
            case 2: return new Mino_L1();
            case 3: return new Mino_L2();
            case 4: return new Mino_Square();
            case 5: return new Mino_T();
            case 6: return new Mino_Bar();
            default: return new Mino_T();
        }
    }

    private Mino nextFromBag() {
        if (bag.isEmpty()) {
            refillBag();
        }
        return createMinoByType(bag.poll());
    }

    private Mino freshCopyOf(Mino mino) {
        if (mino instanceof Mino_Z1) return new Mino_Z1();
        if (mino instanceof Mino_Z2) return new Mino_Z2();
        if (mino instanceof Mino_L1) return new Mino_L1();
        if (mino instanceof Mino_L2) return new Mino_L2();
        if (mino instanceof Mino_Square) return new Mino_Square();
        if (mino instanceof Mino_T) return new Mino_T();
        if (mino instanceof Mino_Bar) return new Mino_Bar();
        return new Mino_T();
    }

    public void resetGame() {
        staticBlocks.clear();
        bag.clear();
        score = 0;
        linesCleared = 0;
        level = 1;
        combo = -1;
        dropInterval = computeDropInterval(level);
        gameOver = false;
        holdUsed = false;
        heldMino = null;
        moveDir = 0;
        dasCounter = 0;
        arrCounter = 0;
        softDropCounter = 0;
        lastActionText = "";
        lastActionTimer = 0;

        KeyHandler.reset();

        currentMino = nextFromBag();
        currentMino.setXY(MINO_START_X, MINO_START_Y);
        nextMino = nextFromBag();
        nextMino.setXY(0, 0);
    }

    private int computeDropInterval(int lvl) {
        // Scales smoothly from 48 frames (level 1) down to 2 frames (level 15+)
        return Math.max(2, 52 - (lvl * 4));
    }

    public void update() {
        if (gameOver) return;

        if (lastActionTimer > 0) {
            lastActionTimer--;
        }

        handlePlayerInput();

        if (!gameOver && currentMino.active) {
            currentMino.updateGravityAndLock(dropInterval);
        }

        if (!gameOver && !currentMino.active) {
            lockCurrentMino();
        }
    }

    private void handlePlayerInput() {
        if (KeyHandler.holdPressed) {
            KeyHandler.holdPressed = false;
            holdCurrentPiece();
        }

        if (KeyHandler.rotateCWPressed) {
            KeyHandler.rotateCWPressed = false;
            currentMino.rotateCW();
        }

        if (KeyHandler.rotateCCWPressed) {
            KeyHandler.rotateCCWPressed = false;
            currentMino.rotateCCW();
        }

        if (KeyHandler.hardDropPressed) {
            KeyHandler.hardDropPressed = false;
            int rows = currentMino.hardDrop();
            score += rows * 2;
            updateHighScoreLive();
            return;
        }

        // Instant taps
        if (KeyHandler.leftPressed) {
            KeyHandler.leftPressed = false;
            currentMino.move(-Block.SIZE, 0);
            moveDir = -1;
            dasCounter = 0;
            arrCounter = 0;
        } else if (KeyHandler.rightPressed) {
            KeyHandler.rightPressed = false;
            currentMino.move(Block.SIZE, 0);
            moveDir = 1;
            dasCounter = 0;
            arrCounter = 0;
        }

        // Held DAS/ARR movement
        int heldDir = 0;
        if (KeyHandler.leftHeld && !KeyHandler.rightHeld) heldDir = -1;
        else if (KeyHandler.rightHeld && !KeyHandler.leftHeld) heldDir = 1;

        if (heldDir == 0) {
            moveDir = 0;
            dasCounter = 0;
            arrCounter = 0;
        } else {
            if (heldDir != moveDir) {
                moveDir = heldDir;
                dasCounter = 0;
                arrCounter = 0;
                currentMino.move(moveDir * Block.SIZE, 0);
            } else {
                dasCounter++;
                if (dasCounter >= DAS_FRAMES) {
                    arrCounter++;
                    if (arrCounter >= ARR_FRAMES) {
                        arrCounter = 0;
                        currentMino.move(moveDir * Block.SIZE, 0);
                    }
                }
            }
        }

        // Soft drop
        if (KeyHandler.downPressed) {
            KeyHandler.downPressed = false;
            softDropCounter = 0;
            if (currentMino.move(0, Block.SIZE)) {
                score += 1;
                updateHighScoreLive();
            }
        } else if (KeyHandler.downHeld) {
            softDropCounter++;
            if (softDropCounter >= SOFT_DROP_ARR) {
                softDropCounter = 0;
                if (currentMino.move(0, Block.SIZE)) {
                    score += 1;
                    updateHighScoreLive();
                }
            }
        } else {
            softDropCounter = 0;
        }
    }

    private void holdCurrentPiece() {
        if (holdUsed) return;
        holdUsed = true;

        Mino toHold = freshCopyOf(currentMino);
        toHold.setXY(0, 0);

        if (heldMino == null) {
            heldMino = toHold;
            currentMino = nextMino;
            nextMino = nextFromBag();
            nextMino.setXY(0, 0);
        } else {
            Mino swapIn = heldMino;
            heldMino = toHold;
            currentMino = swapIn;
        }
        currentMino.resetState();
        currentMino.setXY(MINO_START_X, MINO_START_Y);
    }

    private void lockCurrentMino() {
        boolean lockedAboveTop = false;
        for (Block blk : currentMino.block) {
            staticBlocks.add(blk);
            if (blk.y < top_y) {
                lockedAboveTop = true;
            }
        }

        // Always clear completed lines BEFORE checking game over
        int cleared = checkDelete();

        if (lockedAboveTop && cleared == 0) {
            gameOver = true;
            return;
        }

        holdUsed = false;
        currentMino = nextMino;
        currentMino.resetState();
        currentMino.setXY(MINO_START_X, MINO_START_Y);
        nextMino = nextFromBag();
        nextMino.setXY(0, 0);

        if (Mino.collides(currentMino.block, 0, 0, staticBlocks)) {
            gameOver = true;
        }
    }

    private int checkDelete() {
        int linesDeletedThisCheck = 0;

        for (int y = top_y; y < bottom_y; y += Block.SIZE) {
            int rowCount = 0;
            for (Block s : staticBlocks) {
                if (s.y == y) {
                    rowCount++;
                }
            }
            if (rowCount >= COLS) {
                linesDeletedThisCheck++;
                final int clearY = y;
                staticBlocks.removeIf(s -> s.y == clearY);
                for (Block s : staticBlocks) {
                    if (s.y < clearY) {
                        s.y += Block.SIZE;
                    }
                }
            }
        }

        if (linesDeletedThisCheck > 0) {
            combo++;
            linesCleared += linesDeletedThisCheck;

            int basePoints;
            String label;
            switch (linesDeletedThisCheck) {
                case 1: basePoints = 100; label = "SINGLE"; break;
                case 2: basePoints = 300; label = "DOUBLE"; break;
                case 3: basePoints = 500; label = "TRIPLE"; break;
                default: basePoints = 800; label = "TETRIS!"; break;
            }
            int comboBonus = combo > 0 ? 50 * combo * level : 0;
            score += basePoints * level + comboBonus;
            updateHighScoreLive();

            lastActionText = combo > 0 ? label + "  x" + (combo + 1) : label;
            lastActionTimer = 75;

            level = 1 + (linesCleared / 10);
            dropInterval = computeDropInterval(level);
        } else {
            combo = -1;
        }
        return linesDeletedThisCheck;
    }

    private void updateHighScoreLive() {
        if (score > highScore) {
            highScore = score;
        }
    }

    public int getScore() { return score; }
    public int getLinesCleared() { return linesCleared; }
    public int getLevel() { return level; }
    public boolean isGameOver() { return gameOver; }

    public void draw(Graphics2D g1) {
        g1.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON);
        g1.setRenderingHint(RenderingHints.KEY_TEXT_ANTIALIASING, RenderingHints.VALUE_TEXT_ANTIALIAS_ON);

        // Background
        GradientPaint bg = new GradientPaint(
                0, 0, new Color(11, 14, 24),
                0, GamePanel.HEIGHT, new Color(19, 24, 42)
        );
        g1.setPaint(bg);
        g1.fillRect(0, 0, GamePanel.WIDTH, GamePanel.HEIGHT);

        // Board backdrop
        g1.setColor(new Color(8, 10, 18));
        g1.fillRoundRect(left_x, top_y, WIDTH, HEIGHT, 8, 8);

        // Subtle grid
        g1.setColor(new Color(255, 255, 255, 16));
        g1.setStroke(new BasicStroke(1f));
        for (int c = 1; c < COLS; c++) {
            int gx = left_x + c * Block.SIZE;
            g1.drawLine(gx, top_y, gx, bottom_y);
        }
        for (int r = 1; r < ROWS; r++) {
            int gy = top_y + r * Block.SIZE;
            g1.drawLine(left_x, gy, right_x, gy);
        }

        // Board border
        g1.setColor(new Color(70, 210, 255, 180));
        g1.setStroke(new BasicStroke(3f));
        g1.drawRoundRect(left_x - 2, top_y - 2, WIDTH + 4, HEIGHT + 4, 8, 8);

        // Static blocks
        for (Block s : staticBlocks) {
            if (s.y >= top_y) {
                s.draw(g1);
            }
        }

        // Ghost + current piece
        if (currentMino != null && !gameOver) {
            currentMino.drawGhost(g1);
            currentMino.draw(g1);
        }

        // Side panels
        int leftPanelX = left_x - 230;
        int rightPanelX = right_x + 40;

        // HOLD panel (top-left)
        drawPanelBox(g1, leftPanelX, top_y, 190, 145, "HOLD (C)");
        if (heldMino != null) {
            heldMino.drawPreview(g1, leftPanelX + 10, top_y + 42, 170, 92);
        }

        // Stats panel (left)
        drawStatCard(g1, leftPanelX, top_y + 175, 190, 78, "SCORE", String.valueOf(score), new Color(255, 214, 0));
        drawStatCard(g1, leftPanelX, top_y + 270, 190, 78, "BEST", String.valueOf(highScore), new Color(52, 211, 88));
        drawStatCard(g1, leftPanelX, top_y + 365, 190, 78, "LEVEL", String.valueOf(level), new Color(192, 72, 255));
        drawStatCard(g1, leftPanelX, top_y + 460, 190, 78, "LINES", String.valueOf(linesCleared), new Color(0, 229, 255));

        // NEXT panel (top-right)
        drawPanelBox(g1, rightPanelX, top_y, 190, 145, "NEXT");
        if (nextMino != null) {
            nextMino.drawPreview(g1, rightPanelX + 10, top_y + 42, 170, 92);
        }

        // Controls card (right)
        drawPanelBox(g1, rightPanelX, top_y + 175, 190, 290, "CONTROLS");
        g1.setFont(new Font("SansSerif", Font.PLAIN, 14));
        String[][] controls = {
                {"Move", "← / →  or  A / D"},
                {"Rotate CW", "↑ / W / X"},
                {"Rotate CCW", "Z"},
                {"Soft Drop", "↓ / S"},
                {"Hard Drop", "SPACE"},
                {"Hold Piece", "C / SHIFT"},
                {"Pause", "P / ESC"}
        };
        int cy = top_y + 230;
        for (String[] row : controls) {
            g1.setColor(new Color(160, 175, 200));
            g1.drawString(row[0], rightPanelX + 16, cy);
            g1.setColor(Color.WHITE);
            FontMetrics fm = g1.getFontMetrics();
            g1.drawString(row[1], rightPanelX + 174 - fm.stringWidth(row[1]), cy);
            cy += 33;
        }

        // Action toast (Single / Double / Triple / Tetris!)
        if (lastActionTimer > 0 && !lastActionText.isEmpty()) {
            float alpha = Math.min(1f, lastActionTimer / 25f);
            g1.setColor(new Color(255, 214, 0, (int) (alpha * 255)));
            g1.setFont(new Font("SansSerif", Font.BOLD, 24));
            FontMetrics fm = g1.getFontMetrics();
            g1.drawString(lastActionText, left_x + (WIDTH - fm.stringWidth(lastActionText)) / 2, top_y - 16);
        }

        // Pause Overlay
        if (KeyHandler.pausePressed && !gameOver) {
            g1.setColor(new Color(8, 10, 18, 200));
            g1.fillRoundRect(left_x, top_y, WIDTH, HEIGHT, 8, 8);
            g1.setColor(new Color(255, 214, 0));
            g1.setFont(new Font("SansSerif", Font.BOLD, 42));
            drawCenteredString(g1, "PAUSED", left_x, top_y + HEIGHT / 2 - 12, WIDTH);
            g1.setColor(new Color(210, 220, 240));
            g1.setFont(new Font("SansSerif", Font.PLAIN, 18));
            drawCenteredString(g1, "Press P or ESC to resume", left_x, top_y + HEIGHT / 2 + 28, WIDTH);
        }

        // Game Over Overlay
        if (gameOver) {
            g1.setColor(new Color(8, 10, 18, 215));
            g1.fillRoundRect(left_x, top_y, WIDTH, HEIGHT, 8, 8);
            g1.setColor(new Color(255, 75, 85));
            g1.setFont(new Font("SansSerif", Font.BOLD, 42));
            drawCenteredString(g1, "GAME OVER", left_x, top_y + HEIGHT / 2 - 16, WIDTH);
            g1.setColor(Color.WHITE);
            g1.setFont(new Font("SansSerif", Font.BOLD, 22));
            drawCenteredString(g1, "Final Score: " + score, left_x, top_y + HEIGHT / 2 + 26, WIDTH);
        }
    }

    private void drawPanelBox(Graphics2D g1, int x, int y, int w, int h, String title) {
        g1.setColor(new Color(18, 23, 38));
        g1.fillRoundRect(x, y, w, h, 10, 10);
        g1.setColor(new Color(65, 85, 130));
        g1.setStroke(new BasicStroke(2f));
        g1.drawRoundRect(x, y, w, h, 10, 10);
        g1.setColor(new Color(170, 195, 230));
        g1.setFont(new Font("SansSerif", Font.BOLD, 15));
        drawCenteredString(g1, title, x, y + 28, w);
    }

    private void drawStatCard(Graphics2D g1, int x, int y, int w, int h, String label, String value, Color accent) {
        g1.setColor(new Color(18, 23, 38));
        g1.fillRoundRect(x, y, w, h, 10, 10);
        g1.setColor(new Color(65, 85, 130));
        g1.setStroke(new BasicStroke(2f));
        g1.drawRoundRect(x, y, w, h, 10, 10);
        g1.setColor(new Color(165, 185, 215));
        g1.setFont(new Font("SansSerif", Font.BOLD, 13));
        drawCenteredString(g1, label, x, y + 24, w);
        g1.setColor(accent);
        g1.setFont(new Font("SansSerif", Font.BOLD, 28));
        drawCenteredString(g1, value, x, y + 60, w);
    }

    private void drawCenteredString(Graphics2D g1, String text, int x, int y, int width) {
        FontMetrics fm = g1.getFontMetrics();
        g1.drawString(text, x + (width - fm.stringWidth(text)) / 2, y);
    }
}
