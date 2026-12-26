# Unity 3D Leaderboard & Player Statistics Guide

This guide explains the architecture, every script, data flow, scene structure, Unity setup/build steps on Windows, customization tips, and technical questions you should be able to answer confidently about the `TetrisLeaderboard3D` companion application.

---

## 1. Architecture Overview

The repository contains two complementary pieces connected by a local JSON file:

```text
Existing Java Swing Tetris (src/main/*)
  ├── scores.txt                  (original CSV high-score file, preserved unchanged)
  ├── LeaderboardSync.java        (syncs scores.txt + appends real match history)
  ├── leaderboard_data.json       (shared JSON schema v1 read by Unity)
  └── UnityLauncher.java          (refreshes JSON and launches built Unity .exe with --data)
                │
                ▼
TetrisLeaderboard3D/ (Unity 2022.3 LTS, C#)
  ├── Assets/Scripts/Core/        (UnityEngine-free DTOs, JSON parser, stats & ranking math)
  ├── Assets/Scripts/Data/        (File discovery, auto-refresh polling, C# & Unity events)
  ├── Assets/Scripts/Environment/ (3D podium, 3D bar chart, camera rig, particle controller)
  ├── Assets/Scripts/UI/          (ThemePalette, animated counters, vector chart, rows, panels)
  ├── Assets/Scripts/Bootstrap/   (LeaderboardAppController event orchestrator)
  └── Assets/Editor/              (One-click scene/prefab/material builder + Windows build script)
```

**Why keep the existing Java game separate?**
- All existing Java Swing and web game features remain 100% preserved and runnable without Unity.
- Unity acts as a rich, interactive 3D presentation and analytics layer over the exact same scoring system.
- Separating `Core/` with `noEngineReferences: true` lets us compile and unit-test parsing, deduplication, ranking, and statistics math outside Unity.

---

## 2. Every C# Script and Its Purpose

### Core Layer (`Assets/Scripts/Core/` — pure C#, zero `UnityEngine` dependency)
| Script | Purpose |
|---|---|
| `LeaderboardModels.cs` | Serializable DTOs: `LeaderboardSnapshot`, `PlayerRecord`, `MatchRecord`, `PlayerStatsSummary`, plus `LeaderboardViewMode` and `LeaderboardSortMode` enums. |
| `LeaderboardDataParser.cs` | Dependency-free RFC 8259 recursive-descent JSON parser with graceful validation/error messages, case-insensitive player deduplication (handles legacy `HAdaGawd`/`HAdaGAWD`/`hadagawd` variants), aggregate recomputation, and legacy `scores.txt` fallback parsing. |
| `PlayerStatsCalculator.cs` | Competition ranking (ties share the same rank, e.g. `1, 1, 1, 4`), multi-mode sorting, search filtering, statistical summary (percentile, delta from previous match, trend label), and safe podium height normalization (including all-zero boards). |
| `TetrisLeaderboard.Core.asmdef` | Assembly definition marking `Core` as engine-independent for clean modular boundaries and fast recompilation. |

### Data Layer (`Assets/Scripts/Data/`)
| Script | Purpose |
|---|---|
| `LeaderboardEvents.cs` | Typed `UnityEvent<T>` subclasses so events can be wired either in code or directly in the Unity Inspector. |
| `LeaderboardDataService.cs` | Resolves data files in priority order: `--data <path>` CLI arg → repo root `leaderboard_data.json` → `StreamingAssets/leaderboard_data.json` → legacy `scores.txt`. Uses a coroutine polling timestamp/size to auto-reload when new scores arrive, reading with `FileShare.ReadWrite` so it never collides with Java writes. |

### 3D Environment Layer (`Assets/Scripts/Environment/`)
| Script | Purpose |
|---|---|
| `PodiumController.cs` | Manages the 3 podium slots (`#1` Gold, `#2` Cyan, `#3` Purple), computes normalized heights via `PlayerStatsCalculator`, highlights the selected player, and forwards click/hover events. |
| `PodiumSlotView.cs` | Controls a single 3D pillar: EaseOutCubic height animation coroutine, rotating/bobbing trophy badge, `AnimatedCounterText` score readout, `MaterialPropertyBlock` hover/selection glow (no material leaks), spotlight intensity, and raycast mouse interaction guarded against UI overlap via `EventSystem.current.IsPointerOverGameObject()`. |
| `ScoreBarChart3D.cs` | Dynamically instantiates `ScoreBar.prefab` items for up to the selected player's 10 most recent **real** matches, with a gradient from blue → cyan → green. Displays an honest notice when a player only has a legacy high score. |
| `ScoreBarItem.cs` | Individual animated 3D bar with delayed EaseOutCubic grow coroutine, world-space score label, and hover emissive feedback via `MaterialPropertyBlock`. |
| `CameraRigController.cs` | Smooth EaseInOutCubic camera transitions between `Overview`, `PodiumFocus`, and `PlayerStats` presets, plus right-drag orbit, scroll-wheel zoom, and subtle idle sway. |
| `AmbientParticleController.cs` | Manages ambient floating neon dust particles and plays a colored celebratory particle burst when a top-3 podium player is selected. |

### UI Layer (`Assets/Scripts/UI/`)
| Script | Purpose |
|---|---|
| `ThemePalette.cs` | `ScriptableObject` storing the dark obsidian background, panel surfaces, neon accents, and typography colors in one reusable asset. |
| `AnimatedCounterText.cs` | Reusable `TMP_Text` component (works on both 3D `TextMeshPro` and UI `TextMeshProUGUI`) that animates integers with EaseOutCubic easing using `Time.unscaledDeltaTime`. |
| `ScoreLineChartUI.cs` | Custom `MaskableGraphic` rendering a crisp vector grid, filled area, line segments, and dot markers directly in `OnPopulateMesh(VertexHelper)` — zero external chart libraries. |
| `LeaderboardRowPrefab.cs` | Dynamic row instantiated inside the scrollable `ScrollRect`; implements `IPointerEnterHandler`, `IPointerExitHandler`, and `IPointerClickHandler` for hover/select styling and click selection. |
| `StatsPanelController.cs` | Displays personal best, rank badge, animated percentile fill bar, games played, average score, total lines cleared, best level, score trend delta, `ScoreLineChartUI`, and recent match log. Shows `—` and an explanatory message for legacy entries without match history. |
| `LeaderboardUIController.cs` | Coordinates header buttons (`PODIUM`, `PLAYER STATS`, `REFRESH`), search input, sort dropdown, scrollable list lifecycle, hover banner, status/error text, and smooth `CanvasGroup` cross-fades. |

### Bootstrap & Editor Layer
| Script | Purpose |
|---|---|
| `Bootstrap/LeaderboardAppController.cs` | Scene root connecting `LeaderboardDataService`, `PodiumController`, `ScoreBarChart3D`, `CameraRigController`, `AmbientParticleController`, and `LeaderboardUIController`. Also handles keyboard shortcuts (`Esc` = Overview, `Tab` = toggle Stats, `R` = Refresh). |
| `Editor/LeaderboardSceneBuilder.cs` | One-click menu command (`Tools → Tetris 3D → Build Scene & Assets`) that generates `ThemePalette.asset`, PBR materials, all 3 prefabs, lighting, particles, UI Canvas, wires every reference, and saves `Assets/Scenes/MainLeaderboard.unity`. |
| `Editor/BuildScript.cs` | Menu command (`Tools → Tetris 3D → Build Windows Executable`) and batch-mode entry point building `Builds/Windows/TetrisLeaderboard3D.exe`. |

---

## 3. Scene Structure (`MainLeaderboard.unity`)

When generated by `Tools → Tetris 3D → Build Scene & Assets`, the Hierarchy looks like:

```text
MainLeaderboard
├── Directional Key Light          (soft shadows, cool white)
├── Rim Light                      (point light, neon purple edge lighting)
├── Main Camera                    (CameraRigController + AudioListener)
├── EventSystem                    (UI + 3D click guard)
├── ArenaFloor                     (metallic obsidian cube floor)
├── ArenaGridLines                 (thin emissive cyan grid cubes)
├── PodiumRoot                     (PodiumController)
│   ├── Podium_Rank1               (center, Gold)
│   ├── Podium_Rank2               (left, Cyan)
│   └── Podium_Rank3               (right, Purple)
├── StatsArena3D                   (ScoreBarChart3D, x = 11.5)
│   ├── ChartPlatform
│   ├── ChartTitle                 (TextMeshPro 3D)
│   ├── EmptyNotice                (TextMeshPro 3D)
│   └── BarsContainer              (runtime ScoreBar.prefab instances)
├── Particles                      (AmbientParticleController)
│   ├── AmbientDust
│   └── SelectionBurst
├── UICanvas                       (LeaderboardUIController, 1920x1080 scaler)
│   ├── HeaderBar                  (Title, Status, Podium / Stats / Refresh buttons)
│   ├── HoverBanner                (contextual tooltip & camera hints)
│   ├── LeaderboardPanel           (CanvasGroup: search, sort, ScrollRect + Content)
│   └── StatsPanel                 (CanvasGroup + StatsPanelController + ScoreLineChartUI)
└── LeaderboardApp                 (LeaderboardDataService + LeaderboardAppController)
```

---

## 4. Communication With the Existing Java Application

### Data Schema (`leaderboard_data.json`)
- Emitted by `src/main/LeaderboardSync.java` using atomic temp-file replacement (`*.tmp` → `Files.move`).
- Mirrored into `TetrisLeaderboard3D/Assets/StreamingAssets/leaderboard_data.json` so a standalone build always has a baseline snapshot.
- Every time `GamePanel` detects game over, `ScoreManager.recordGameResult(user, score, lines, level)` updates `scores.txt` (if high score) **and** appends a real `ScoreHistoryEntry` to `leaderboard_data.json` (even when the score is lower than the player's personal best).
- Legacy entries that only existed in `scores.txt` intentionally keep `gamesPlayed: 0`, `hasMatchHistory: false`, and `history: []` — no fake history is ever fabricated.

### Launching Unity From Java
1. In the Java game's Leaderboard screen, click **3D LEADERBOARD**.
2. `UnityLauncher.launch()` refreshes `leaderboard_data.json` first.
3. It searches `UNITY_LEADERBOARD_EXE`, then `TetrisLeaderboard3D/Builds/Windows/TetrisLeaderboard3D.exe`.
4. If found, it starts the executable with `--data "<absolute-path-to-leaderboard_data.json>"`.
5. If not built yet, it shows an informational dialog with the exact path to the freshly synced JSON and points here.

### Error Handling
- Missing file → status banner warns clearly, renders an empty board without crashing.
- Malformed JSON → Java rebuilds from `scores.txt`; Unity logs a warning, shows the error message in the header status bar, and keeps the last valid snapshot.
- Locked file during write → Unity opens with `FileShare.ReadWrite` so concurrent reads succeed.
- Duplicate usernames with different casing → merged case-insensitively on both Java and C# sides.

---

## 5. Key Technical Decisions & Reasoning

1. **Custom Recursive-Descent JSON Parser instead of `JsonUtility`:** Unity's built-in `JsonUtility` is strict, gives vague error messages, struggles with malformed data, and cannot cleanly validate missing required keys. Our small parser in `LeaderboardDataParser.cs` handles malformed files cleanly and runs outside Unity for unit testing.
2. **`MaterialPropertyBlock` instead of `renderer.material`:** Accessing `renderer.material` clones a new material asset in memory per pillar/bar, causing memory leaks and breaking GPU batching. `MaterialPropertyBlock` overrides albedo/emission cleanly per instance with zero allocations.
3. **Custom `MaskableGraphic` Vector Line Chart (`ScoreLineChartUI`):** Avoids third-party dependencies while delivering crisp resolution-independent vector lines, shaded area, and data dots directly inside Unity UI.
4. **C# Events + `UnityEvent<T>`:** Decouples UI, 3D visuals, camera, and data loading. Adding a new reaction (e.g., sound effect on selection) only subscribes to `PlayerSelected` without editing the podium or list scripts.
5. **One-Click Editor Scene Builder:** Because Unity was not installed in the authoring environment, generating the scene/prefabs/materials via `LeaderboardSceneBuilder.cs` guarantees deterministic, error-free Unity serialization and proper GUID `.meta` files created by Unity itself.

---

## 6. Installing Unity & Building on Windows

1. **Install Unity Hub** from [https://unity.com/download](https://unity.com/download).
2. In Unity Hub → **Installs → Install Editor**, install **Unity 2022.3 LTS** (recommended: `2022.3.50f1` or latest `2022.3.x` patch).
   - Select module: **Windows Build Support (IL2CPP)** or **Mono** (default Mono is fastest to install and build).
3. In Unity Hub → **Projects → Add → Add project from disk**, choose:
   ```text
   <repo-root>\TetrisLeaderboard3D
   ```
4. Wait for Unity to import packages (including TextMeshPro). If prompted to **Import TMP Essentials**, click **Import TMP Essentials**.
5. In the top menu bar, run:
   ```text
   Tools → Tetris 3D → Build Scene & Assets
   ```
6. Press **Play** to test interactively inside Unity!
7. To build the Windows executable that launches from the Java game, run:
   ```text
   Tools → Tetris 3D → Build Windows Executable
   ```
   Output: `TetrisLeaderboard3D\Builds\Windows\TetrisLeaderboard3D.exe`.

**Headless CLI build (optional, once Unity is installed):**
```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.50f1\Editor\Unity.exe" -batchmode -quit -projectPath ".\TetrisLeaderboard3D" -executeMethod TetrisLeaderboard.Editor.BuildScript.BuildWindows -logFile build.log
```

---

## 7. How to Modify & Extend Each Feature

- **Change colors/theme:** Edit `Assets/Materials/ThemePalette.asset` in the Inspector (or tweak `ThemePalette.cs` defaults and re-run Scene Builder).
- **Adjust podium height/speed:** Select `Podium_Rank1/2/3` in Hierarchy → tweak `minHeight`, `maxHeight`, `growDuration`, `bobAmplitude` on `PodiumSlotView`.
- **Change camera angles or orbit limits:** Select `Main Camera` → adjust `overviewPosition`, `statsPosition`, `orbitSensitivity`, and `transitionDuration` on `CameraRigController`.
- **Show more history bars in 3D:** Select `StatsArena3D` → change `maxBars` or `spacing` on `ScoreBarChart3D`.
- **Add sound effects on player selection:** Add an `AudioSource` to `LeaderboardApp`, subscribe to `podiumController.PlayerSelected` and `uiController.PlayerSelected`, and call `audioSource.PlayOneShot(clip)`.
- **Connect the web version later:** Export the browser `localStorage` key `real_tetris_leaderboard_v1` as JSON matching the `leaderboard_data.json` schema and pass it via `--data`.

---

## 8. Technical Questions You Should Be Able to Explain

1. **Why separate `Core/` into its own `.asmdef` with `noEngineReferences: true`?**
   Pure business logic (parsing, ranking, statistics) becomes faster to compile, easier to reason about, and unit-testable with any C# compiler without booting the Unity Editor.
2. **How do C# `event Action<T>` and `UnityEvent<T>` differ, and why are both used here?**
   `event Action<T>` is lightweight, strongly typed, and ideal for script-to-script communication; `UnityEvent<T>` is serializable so designers can attach callbacks directly in the Inspector.
3. **Why use `MaterialPropertyBlock` instead of `renderer.material` for hover glow?**
   `renderer.material` instantiates a duplicate material per object, increasing memory usage and draw calls. `MaterialPropertyBlock` modifies shader properties per instance without cloning materials.
4. **How do coroutines differ from `Update()` for animations like pillar growth and score count-ups?**
   Coroutines express finite, multi-step sequences with local `elapsed`/`duration` state cleanly and stop automatically when done, avoiding cluttered timer flags inside `Update()`.
5. **Why does `LeaderboardDataService` use `FileShare.ReadWrite`?**
   So Unity can safely read `leaderboard_data.json` even at the moment the Java app is replacing or flushing it, preventing Windows file-locking exceptions.
6. **Why does `PodiumSlotView` check `EventSystem.current.IsPointerOverGameObject()`?**
   To prevent clicks/hovers intended for the scrollable UI list from passing through and accidentally selecting or hovering a 3D pillar behind the panel.
7. **How does `ScoreLineChartUI` draw a chart without any external library?**
   It extends `MaskableGraphic` and overrides `OnPopulateMesh(VertexHelper)` to emit custom quad triangles for grid lines, area fill, thick line segments, and circular dot markers.
8. **Why do legacy entries show `gamesPlayed: 0` instead of `1`?**
   `scores.txt` only stores each player's highest score — it never recorded match counts or timestamps. Reporting `0` / `"Legacy High Score Only"` keeps the analytics truthful until real matches are played and recorded.
