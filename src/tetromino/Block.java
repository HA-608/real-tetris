package tetromino;

import java.awt.*;

/**
 * The Block class.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Java class Block.java defines all the features of the blocks used for building each mino.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class Block extends Rectangle {
    public int x, y;
    public static final int SIZE = 30;
    public Color color;

    public Block(Color color) {
        this.color = color;
    }

    public void draw(Graphics2D g1) {
        drawAt(g1, x, y, color, false);
    }

    public static void drawAt(Graphics2D g1, int px, int py, Color color, boolean ghost) {
        int margin = 1;
        int size = SIZE - (margin * 2);
        int bx = px + margin;
        int by = py + margin;

        if (ghost) {
            g1.setColor(new Color(color.getRed(), color.getGreen(), color.getBlue(), 45));
            g1.fillRoundRect(bx, by, size, size, 4, 4);
            g1.setColor(new Color(color.getRed(), color.getGreen(), color.getBlue(), 165));
            Stroke old = g1.getStroke();
            g1.setStroke(new BasicStroke(1.5f));
            g1.drawRoundRect(bx + 1, by + 1, size - 2, size - 2, 4, 4);
            g1.setStroke(old);
            return;
        }

        // Base fill
        g1.setColor(color);
        g1.fillRoundRect(bx, by, size, size, 4, 4);

        // Top-left bevel highlight
        g1.setColor(new Color(255, 255, 255, 85));
        g1.fillRect(bx + 2, by + 2, size - 4, 3);
        g1.fillRect(bx + 2, by + 2, 3, size - 4);

        // Bottom-right bevel shadow
        g1.setColor(new Color(0, 0, 0, 85));
        g1.fillRect(bx + 2, by + size - 5, size - 4, 3);
        g1.fillRect(bx + size - 5, by + 2, 3, size - 4);

        // Subtle inner shine
        g1.setColor(new Color(255, 255, 255, 28));
        g1.fillRect(bx + 6, by + 6, size - 12, size - 12);
    }
}
