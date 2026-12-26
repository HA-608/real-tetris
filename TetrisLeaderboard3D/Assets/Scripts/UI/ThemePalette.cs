using UnityEngine;

namespace TetrisLeaderboard.UI
{
    /// <summary>
    /// Centralized ScriptableObject defining the dark neon visual design system.
    /// Edit this asset in the Inspector to restyle the entire 3D environment and UI.
    /// </summary>
    [CreateAssetMenu(fileName = "ThemePalette", menuName = "Tetris 3D/Theme Palette")]
    public class ThemePalette : ScriptableObject
    {
        public Color backgroundDark = new Color(0.035f, 0.047f, 0.090f);
        public Color panelSurface = new Color(0.070f, 0.094f, 0.165f, 0.90f);
        public Color cardSurface = new Color(0.045f, 0.062f, 0.118f, 0.94f);
        public Color borderMuted = new Color(0.32f, 0.44f, 0.68f, 0.35f);

        public Color accentCyan = new Color(0.0f, 0.90f, 1.0f);
        public Color accentGold = new Color(1.0f, 0.84f, 0.0f);
        public Color accentPurple = new Color(0.75f, 0.28f, 1.0f);
        public Color accentGreen = new Color(0.20f, 0.83f, 0.35f);
        public Color accentRed = new Color(1.0f, 0.27f, 0.35f);

        public Color textPrimary = new Color(0.95f, 0.97f, 1.0f);
        public Color textMuted = new Color(0.58f, 0.65f, 0.78f);
    }
}
