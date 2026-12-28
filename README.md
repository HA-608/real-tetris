# Tetris

A complete, polished **Tetris** game available both as a **playable web app** (HTML5 Canvas) and as the original **Java Swing desktop app** (Purdue CS18000 Fall 2025 Honors Project).

## Play Online

Once GitHub Pages is enabled on this repository, play right in your browser at:
**https://ha-608.github.io/real-tetris/**
- Interactive **3D Leaderboard & Player Statistics**: **https://ha-608.github.io/real-tetris/leaderboard3d.html** (also linked directly via the **3D Stats** button inside the game!)

*(To run locally without GitHub Pages, just open `index.html` in any web browser.)*

## Web Version Features
- Modern **Tetris Guideline** mechanics: **SRS rotation** with official wall kick tables
- **7-bag randomizer**, **3-piece Next queue**, **Hold piece** (`C` / `Shift`), and **Ghost piece** preview
- **Hard Drop** (`Space`) with impact trail & particle bursts, **Soft Drop** (`↓` / `S`)
- **Lock delay** with move/rotate reset cap, **DAS/ARR** smooth key repeat
- Full scoring: Single/Double/Triple/Tetris, **T-Spins**, **Back-to-Back**, **Combos**, **Perfect Clears**, and level-up speed progression
- Procedural **Web Audio** sound effects & optional chiptune music toggle (zero external assets)
- Persistent player high scores & **Leaderboard** (`localStorage`)
- Responsive layout with **on-screen touch controls** for mobile

## Controls
| Action | Keys |
|---|---|
| Move | `←` `→` or `A` `D` |
| Rotate CW | `↑` or `W` or `X` |
| Rotate CCW | `Z` |
| Soft Drop | `↓` or `S` |
| Hard Drop | `Space` |
| Hold Piece | `C` or `Shift` |
| Pause / Resume | `P` or `Esc` |
| Restart | `R` |
| Mute SFX | `M` |

## What Was Fixed in the Java Version
- **Missing Z1 piece**: Fixed duplicate `Mino_Z2` in `PlayManager` switch statement (`case 0` now spawns `Mino_Z1`)
- **Rotation collision bug**: Fixed `checkRotationCollision()` checking current `block[]` positions instead of candidate `b[]` positions (stopped pieces from overlapping into locked blocks)
- **Wall kicks & lock delay**: Added wall kick offsets, reset lock delay when shifting/rotating off ledges, fixed `deactivationCounter == 45` soft-lock, and reset `autoDropCounter` on soft drop
- **Shared static state bugs**: Cleared `staticBlocks` and reset `KeyHandler` flags on every new game so returning to menu or restarting never freezes or leaks old blocks
- **Input & gameplay upgrades**: Added Arrow keys, CCW rotation (`Z`), Hard Drop (`Space`), Hold (`C`/`Shift`), Ghost piece, 7-bag randomizer, standard 10×20 board, level speed scaling, Guideline colors (distinct per piece), and combo scoring
- **Loop & UI fixes**: Fixed integer division in frame timer, eliminated 100% CPU busy-wait, fixed `volatile` game thread, sanitized CSV commas in `ScoreManager`, handled blank/corrupt lines, fixed welcome-back name bug, centered panels, and improved button contrast on `LeaderboardPanel`

## Run the Java Desktop Version
```bash
javac -d out src/main/*.java src/tetromino/*.java
java -cp out main.Main
```
Or run the bundled jar:
```bash
java -jar Tetris.jar
```

To refresh the shared JSON leaderboard file from `scores.txt`:
```bash
java -cp out main.LeaderboardSync
```

## Unity 3D Leaderboard & Player Statistics (`TetrisLeaderboard3D/`)
A companion **Unity 2022.3 LTS (C#)** application connects directly to the Java scoring system via `leaderboard_data.json` (while keeping `scores.txt` fully intact):

- **Interactive 3D Podium**: Dynamic gold/cyan/purple pillars for ranks 1–3 with smooth height growth, animated score counters, bobbing trophy badges, hover/selection glow (`MaterialPropertyBlock`), spotlights, and celebratory particle bursts.
- **3D Score Progression Arena**: Instantiates animated `ScoreBar.prefab` bars for a selected player's real recorded match history (honestly displaying legacy-only status when no match history exists yet).
- **Scrollable Leaderboard & Player Stats UI**: TextMeshPro interface with search, multi-mode sorting, smooth `CanvasGroup` transitions, animated percentile bar, custom vector `ScoreLineChartUI`, and recent match log.
- **Camera Controls**: Smooth damped transitions between Podium Overview, Podium Focus, and Player Stats views, plus right-drag orbit and scroll zoom (`Tab` toggles views, `Esc` returns to Overview, `R` refreshes).
- **Java Integration**: `ScoreManager.recordGameResult()` appends every completed match to `leaderboard_data.json` (not only high scores), and the **3D LEADERBOARD** button in `LeaderboardPanel` launches `TetrisLeaderboard3D.exe` with `--data <path>`.

### Quick Setup on Windows
1. Install **Unity Hub** and **Unity 2022.3 LTS** (with Windows Build Support).
2. Add `TetrisLeaderboard3D/` in Unity Hub and open it (import TMP Essentials if prompted).
3. Run **`Tools → Tetris 3D → Build Scene & Assets`**, then press **Play**.
4. Build the standalone executable with **`Tools → Tetris 3D → Build Windows Executable`** (outputs `TetrisLeaderboard3D/Builds/Windows/TetrisLeaderboard3D.exe`).

See **[UNITY_GUIDE.md](UNITY_GUIDE.md)** for full architecture documentation, every script's purpose, extension guides, and technical interview Q&A.
