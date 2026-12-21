package tetromino;

import main.PlayManager;

import java.awt.*;
import java.util.List;

/**
 * A Mino class.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Java class Mino.java uses 4 blocks to define and build a mino,
 * with accurate rotation collision checking, wall kicks, ghost projection,
 * and lock delay.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class Mino {
    public Block[] block = new Block[4];
    public Block[] b = new Block[4];
    public int direction = 1; // 1, 2, 3, 4
    public boolean active = true;
    public boolean deactivate = false;

    protected int autoDropCounter = 0;
    protected int deactivationCounter = 0;
    protected int lockResetCount = 0;
    protected static final int LOCK_DELAY_FRAMES = 30; // 0.5s at 60 FPS
    protected static final int MAX_LOCK_RESETS = 15;

    // Wall kick offsets tried in order (in grid cells: dx, dy)
    private static final int[][] WALL_KICKS = {
            {0, 0},
            {-1, 0},
            {1, 0},
            {0, -1},
            {-2, 0},
            {2, 0},
            {-1, -1},
            {1, -1},
            {0, -2}
    };

    public void create(Color color) {
        for (int i = 0; i < 4; i++) {
            block[i] = new Block(color);
            b[i] = new Block(color);
        }
    }

    public Color getColor() {
        return block[0].color;
    }

    public void setXY(int x, int y) {
    }

    public void resetState() {
        direction = 1;
        active = true;
        deactivate = false;
        autoDropCounter = 0;
        deactivationCounter = 0;
        lockResetCount = 0;
    }

    public void getDirection1() {
    }

    public void getDirection2() {
    }

    public void getDirection3() {
    }

    public void getDirection4() {
    }

    protected void updateXY(int targetDirection) {
        List<Block> staticBlocks = PlayManager.staticBlocks;
        for (int[] kick : WALL_KICKS) {
            int dx = kick[0] * Block.SIZE;
            int dy = kick[1] * Block.SIZE;
            if (!collides(b, dx, dy, staticBlocks)) {
                this.direction = targetDirection;
                for (int i = 0; i < 4; i++) {
                    block[i].x = b[i].x + dx;
                    block[i].y = b[i].y + dy;
                }
                resetLockDelayIfSupported();
                return;
            }
        }
    }

    public boolean rotateCW() {
        int oldDir = direction;
        int ox = block[0].x;
        int oy = block[0].y;
        switch (direction) {
            case 1: getDirection2(); break;
            case 2: getDirection3(); break;
            case 3: getDirection4(); break;
            case 4: getDirection1(); break;
        }
        return direction != oldDir || block[0].x != ox || block[0].y != oy;
    }

    public boolean rotateCCW() {
        int oldDir = direction;
        int ox = block[0].x;
        int oy = block[0].y;
        switch (direction) {
            case 1: getDirection4(); break;
            case 2: getDirection1(); break;
            case 3: getDirection2(); break;
            case 4: getDirection3(); break;
        }
        return direction != oldDir || block[0].x != ox || block[0].y != oy;
    }

    public boolean canMove(int dx, int dy) {
        return !collides(block, dx, dy, PlayManager.staticBlocks);
    }

    public boolean move(int dx, int dy) {
        if (!canMove(dx, dy)) {
            return false;
        }
        for (int i = 0; i < 4; i++) {
            block[i].x += dx;
            block[i].y += dy;
        }
        if (dy > 0) {
            autoDropCounter = 0;
        }
        if (dx != 0) {
            resetLockDelayIfSupported();
        }
        return true;
    }

    public int getGhostOffsetY() {
        int offset = 0;
        while (!collides(block, 0, offset + Block.SIZE, PlayManager.staticBlocks)) {
            offset += Block.SIZE;
        }
        return offset;
    }

    public int hardDrop() {
        int offset = getGhostOffsetY();
        int rows = offset / Block.SIZE;
        for (int i = 0; i < 4; i++) {
            block[i].y += offset;
        }
        active = false;
        deactivate = false;
        deactivationCounter = 0;
        return rows;
    }

    private void resetLockDelayIfSupported() {
        if (deactivate && lockResetCount < MAX_LOCK_RESETS) {
            deactivationCounter = 0;
            lockResetCount++;
        }
    }

    public static boolean collides(Block[] blocks, int dx, int dy, List<Block> staticBlocks) {
        for (Block blk : blocks) {
            int nx = blk.x + dx;
            int ny = blk.y + dy;

            // Left, right, and bottom boundaries (allow spawning/rotating slightly above top_y)
            if (nx < PlayManager.left_x || nx + Block.SIZE > PlayManager.right_x || ny + Block.SIZE > PlayManager.bottom_y) {
                return true;
            }

            // Static blocks
            for (Block s : staticBlocks) {
                if (nx == s.x && ny == s.y) {
                    return true;
                }
            }
        }
        return false;
    }

    public void updateGravityAndLock(int dropInterval) {
        boolean onGround = !canMove(0, Block.SIZE);

        if (onGround) {
            deactivate = true;
            deactivationCounter++;
            if (deactivationCounter >= LOCK_DELAY_FRAMES) {
                deactivationCounter = 0;
                if (!canMove(0, Block.SIZE)) {
                    active = false;
                } else {
                    deactivate = false;
                }
            }
        } else {
            deactivate = false;
            deactivationCounter = 0;
            autoDropCounter++;
            if (autoDropCounter >= dropInterval) {
                move(0, Block.SIZE);
                autoDropCounter = 0;
            }
        }
    }

    public void drawGhost(Graphics2D g1) {
        int ghostY = getGhostOffsetY();
        if (ghostY <= 0) return;
        for (Block blk : block) {
            int gy = blk.y + ghostY;
            if (gy >= PlayManager.top_y) {
                Block.drawAt(g1, blk.x, gy, blk.color, true);
            }
        }
    }

    public void draw(Graphics2D g1) {
        for (Block blk : block) {
            if (blk.y >= PlayManager.top_y) {
                blk.draw(g1);
            }
        }
    }

    /** Draw centered inside an arbitrary preview box. */
    public void drawPreview(Graphics2D g1, int boxX, int boxY, int boxW, int boxH) {
        int minX = Integer.MAX_VALUE, maxX = Integer.MIN_VALUE;
        int minY = Integer.MAX_VALUE, maxY = Integer.MIN_VALUE;
        for (Block blk : block) {
            minX = Math.min(minX, blk.x);
            maxX = Math.max(maxX, blk.x + Block.SIZE);
            minY = Math.min(minY, blk.y);
            maxY = Math.max(maxY, blk.y + Block.SIZE);
        }
        int shapeW = maxX - minX;
        int shapeH = maxY - minY;
        int offsetX = boxX + (boxW - shapeW) / 2 - minX;
        int offsetY = boxY + (boxH - shapeH) / 2 - minY;
        for (Block blk : block) {
            Block.drawAt(g1, blk.x + offsetX, blk.y + offsetY, blk.color, false);
        }
    }
}
