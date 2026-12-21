package tetromino;

import java.awt.*;

/**
 * A Mino Bar (I-piece) class.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class Mino_Bar extends Mino {
    public Mino_Bar() {
        create(new Color(0, 229, 255)); // Guideline Cyan
    }

    @Override
    public void setXY(int x, int y) {
        // o o o o
        block[0].x = x;
        block[0].y = y;
        block[1].x = x - Block.SIZE;
        block[1].y = y;
        block[2].x = x + Block.SIZE;
        block[2].y = y;
        block[3].x = x + 2 * Block.SIZE;
        block[3].y = y;
        direction = 1;
    }

    private void setHorizontal(int targetDir) {
        b[0].x = block[0].x;
        b[0].y = block[0].y;
        b[1].x = block[0].x - Block.SIZE;
        b[1].y = block[0].y;
        b[2].x = block[0].x + Block.SIZE;
        b[2].y = block[0].y;
        b[3].x = block[0].x + 2 * Block.SIZE;
        b[3].y = block[0].y;
        updateXY(targetDir);
    }

    private void setVertical(int targetDir) {
        b[0].x = block[0].x;
        b[0].y = block[0].y;
        b[1].x = block[0].x;
        b[1].y = block[0].y - Block.SIZE;
        b[2].x = block[0].x;
        b[2].y = block[0].y + Block.SIZE;
        b[3].x = block[0].x;
        b[3].y = block[0].y + 2 * Block.SIZE;
        updateXY(targetDir);
    }

    @Override
    public void getDirection1() {
        setHorizontal(1);
    }

    @Override
    public void getDirection2() {
        setVertical(2);
    }

    @Override
    public void getDirection3() {
        setHorizontal(3);
    }

    @Override
    public void getDirection4() {
        setVertical(4);
    }
}
