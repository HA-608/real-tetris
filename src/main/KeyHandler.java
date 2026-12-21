package main;

import java.awt.event.KeyEvent;
import java.awt.event.KeyListener;

/**
 * A Key Handler.
 * <p>
 * Purdue University -- CS18000 -- Fall 2025 -- Honors Project
 * Supports WASD and Arrow keys, CW/CCW rotation, hard drop, hold piece,
 * pause toggle without key-repeat flicker, and clean state resets.
 *
 * @author Harsh Anand Purdue CS
 * @version December 5, 2025
 */
public class KeyHandler implements KeyListener {

    public static volatile boolean leftHeld, rightHeld, downHeld;
    public static volatile boolean leftPressed, rightPressed, downPressed;
    public static volatile boolean rotateCWPressed, rotateCCWPressed;
    public static volatile boolean hardDropPressed, holdPressed;
    public static volatile boolean pausePressed;

    private static volatile boolean spaceHeld, cHeld, shiftHeld, pHeld, escHeld, upHeld, wHeld, xHeld, zHeld;

    public static void reset() {
        leftHeld = rightHeld = downHeld = false;
        leftPressed = rightPressed = downPressed = false;
        rotateCWPressed = rotateCCWPressed = false;
        hardDropPressed = holdPressed = false;
        pausePressed = false;
        spaceHeld = cHeld = shiftHeld = pHeld = escHeld = upHeld = wHeld = xHeld = zHeld = false;
    }

    @Override
    public void keyTyped(KeyEvent e) {
    }

    @Override
    public void keyPressed(KeyEvent e) {
        int code = e.getKeyCode();

        if (code == KeyEvent.VK_A || code == KeyEvent.VK_LEFT) {
            if (!leftHeld) leftPressed = true;
            leftHeld = true;
        }
        if (code == KeyEvent.VK_D || code == KeyEvent.VK_RIGHT) {
            if (!rightHeld) rightPressed = true;
            rightHeld = true;
        }
        if (code == KeyEvent.VK_S || code == KeyEvent.VK_DOWN) {
            if (!downHeld) downPressed = true;
            downHeld = true;
        }

        if (code == KeyEvent.VK_W) {
            if (!wHeld) rotateCWPressed = true;
            wHeld = true;
        }
        if (code == KeyEvent.VK_UP) {
            if (!upHeld) rotateCWPressed = true;
            upHeld = true;
        }
        if (code == KeyEvent.VK_X) {
            if (!xHeld) rotateCWPressed = true;
            xHeld = true;
        }
        if (code == KeyEvent.VK_Z) {
            if (!zHeld) rotateCCWPressed = true;
            zHeld = true;
        }

        if (code == KeyEvent.VK_SPACE) {
            if (!spaceHeld) hardDropPressed = true;
            spaceHeld = true;
        }
        if (code == KeyEvent.VK_C) {
            if (!cHeld) holdPressed = true;
            cHeld = true;
        }
        if (code == KeyEvent.VK_SHIFT) {
            if (!shiftHeld) holdPressed = true;
            shiftHeld = true;
        }

        if (code == KeyEvent.VK_P) {
            if (!pHeld) pausePressed = !pausePressed;
            pHeld = true;
        }
        if (code == KeyEvent.VK_ESCAPE) {
            if (!escHeld) pausePressed = !pausePressed;
            escHeld = true;
        }
    }

    @Override
    public void keyReleased(KeyEvent e) {
        int code = e.getKeyCode();

        if (code == KeyEvent.VK_A || code == KeyEvent.VK_LEFT) {
            leftHeld = false;
        }
        if (code == KeyEvent.VK_D || code == KeyEvent.VK_RIGHT) {
            rightHeld = false;
        }
        if (code == KeyEvent.VK_S || code == KeyEvent.VK_DOWN) {
            downHeld = false;
        }

        if (code == KeyEvent.VK_W) wHeld = false;
        if (code == KeyEvent.VK_UP) upHeld = false;
        if (code == KeyEvent.VK_X) xHeld = false;
        if (code == KeyEvent.VK_Z) zHeld = false;
        if (code == KeyEvent.VK_SPACE) spaceHeld = false;
        if (code == KeyEvent.VK_C) cHeld = false;
        if (code == KeyEvent.VK_SHIFT) shiftHeld = false;
        if (code == KeyEvent.VK_P) pHeld = false;
        if (code == KeyEvent.VK_ESCAPE) escHeld = false;
    }
}
