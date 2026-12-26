using System;
using System.Collections;
using System.IO;
using TetrisLeaderboard.Core;
using UnityEngine;

namespace TetrisLeaderboard.Data
{
    /// <summary>
    /// Locates, loads, validates, and watches leaderboard_data.json exported by the Java Tetris app.
    /// Falls back gracefully to legacy scores.txt and StreamingAssets if needed.
    /// Broadcasts updates via both C# events and Inspector-bindable UnityEvents.
    /// </summary>
    public class LeaderboardDataService : MonoBehaviour
    {
        [Header("File Discovery")]
        [SerializeField] private string primaryFileName = "leaderboard_data.json";
        [SerializeField] private string legacyScoresFileName = "scores.txt";
        [SerializeField] private float autoRefreshSeconds = 3.0f;
        [SerializeField] private bool enableAutoRefresh = true;

        [Header("Events")]
        public LeaderboardUpdatedEvent OnSnapshotLoadedEvent = new LeaderboardUpdatedEvent();
        public DataErrorEvent OnLoadErrorEvent = new DataErrorEvent();

        public event Action<LeaderboardSnapshot> SnapshotLoaded;
        public event Action<string> LoadError;

        public LeaderboardSnapshot CurrentSnapshot { get; private set; }
        public string ActiveFilePath { get; private set; }
        public string LastError { get; private set; }
        public string LastSourceLabel { get; private set; }

        private DateTime lastWriteTimeUtc = DateTime.MinValue;
        private long lastFileLength = -1;
        private Coroutine pollRoutine;

        private void Awake()
        {
            ActiveFilePath = ResolveDataFilePath();
        }

        private void Start()
        {
            LoadNow(false);
            if (enableAutoRefresh)
            {
                pollRoutine = StartCoroutine(PollForChangesRoutine());
            }
        }

        private void OnDestroy()
        {
            if (pollRoutine != null)
            {
                StopCoroutine(pollRoutine);
                pollRoutine = null;
            }
        }

        public void SetCustomDataPath(string absolutePath)
        {
            if (!string.IsNullOrEmpty(absolutePath))
            {
                ActiveFilePath = absolutePath;
                lastWriteTimeUtc = DateTime.MinValue;
                lastFileLength = -1;
                LoadNow(false);
            }
        }

        public void RefreshNow()
        {
            ActiveFilePath = ResolveDataFilePath();
            LoadNow(false);
        }

        private IEnumerator PollForChangesRoutine()
        {
            WaitForSecondsRealtime wait = new WaitForSecondsRealtime(Mathf.Max(0.5f, autoRefreshSeconds));
            while (true)
            {
                yield return wait;
                if (string.IsNullOrEmpty(ActiveFilePath) || !File.Exists(ActiveFilePath))
                {
                    ActiveFilePath = ResolveDataFilePath();
                }
                LoadNow(true);
            }
        }

        private void LoadNow(bool onlyIfChanged)
        {
            if (string.IsNullOrEmpty(ActiveFilePath) || !File.Exists(ActiveFilePath))
            {
                string msg = "No score file found. Play Tetris or run LeaderboardSync to generate " + primaryFileName + ".";
                if (!onlyIfChanged)
                {
                    ReportError(msg);
                    EmitSnapshot(new LeaderboardSnapshot { source = "empty" });
                }
                return;
            }

            try
            {
                FileInfo info = new FileInfo(ActiveFilePath);
                if (onlyIfChanged && info.LastWriteTimeUtc == lastWriteTimeUtc && info.Length == lastFileLength)
                {
                    return;
                }

                string content = ReadFileShared(ActiveFilePath);
                string parseError;
                LeaderboardSnapshot snapshot;

                if (ActiveFilePath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                {
                    snapshot = LeaderboardDataParser.ParseLegacyScoresTxt(content, out parseError);
                    LastSourceLabel = "Legacy scores.txt";
                }
                else
                {
                    snapshot = LeaderboardDataParser.ParseJson(content, out parseError);
                    LastSourceLabel = Path.GetFileName(ActiveFilePath);
                }

                if (snapshot == null || parseError != null)
                {
                    ReportError(parseError ?? "Unable to parse leaderboard data.");
                    return;
                }

                lastWriteTimeUtc = info.LastWriteTimeUtc;
                lastFileLength = info.Length;
                LastError = null;
                EmitSnapshot(snapshot);
            }
            catch (Exception ex)
            {
                ReportError("Error reading " + Path.GetFileName(ActiveFilePath) + ": " + ex.Message);
            }
        }

        private static string ReadFileShared(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader reader = new StreamReader(fs))
            {
                return reader.ReadToEnd();
            }
        }

        private void EmitSnapshot(LeaderboardSnapshot snapshot)
        {
            CurrentSnapshot = snapshot;
            if (SnapshotLoaded != null) SnapshotLoaded(snapshot);
            if (OnSnapshotLoadedEvent != null) OnSnapshotLoadedEvent.Invoke(snapshot);
        }

        private void ReportError(string message)
        {
            LastError = message;
            Debug.LogWarning("[LeaderboardDataService] " + message);
            if (LoadError != null) LoadError(message);
            if (OnLoadErrorEvent != null) OnLoadErrorEvent.Invoke(message);
        }

        private string ResolveDataFilePath()
        {
            // 1. Command-line flag passed by UnityLauncher: --data "<path>"
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "--data", StringComparison.OrdinalIgnoreCase))
                {
                    string candidate = args[i + 1];
                    if (!string.IsNullOrEmpty(candidate) && File.Exists(candidate))
                        return Path.GetFullPath(candidate);
                }
            }

            // 2. Repository root relative to Unity project/editor/build folder
            string dataPath = Application.dataPath;
            string[] searchDirs = new string[]
            {
                Path.GetFullPath(Path.Combine(dataPath, "..")),
                Path.GetFullPath(Path.Combine(dataPath, "..", "..")),
                Path.GetFullPath(Path.Combine(dataPath, "..", "..", "..")),
                Path.GetFullPath(Path.Combine(dataPath, "..", "..", "..", "..")),
                Directory.GetCurrentDirectory()
            };

            foreach (string dir in searchDirs)
            {
                string jsonPath = Path.Combine(dir, primaryFileName);
                if (File.Exists(jsonPath)) return jsonPath;
            }

            // 3. StreamingAssets bundled snapshot
            string streamingJson = Path.Combine(Application.streamingAssetsPath, primaryFileName);
            if (File.Exists(streamingJson)) return streamingJson;

            // 4. Fallback to legacy scores.txt in repo root
            foreach (string dir in searchDirs)
            {
                string txtPath = Path.Combine(dir, legacyScoresFileName);
                if (File.Exists(txtPath)) return txtPath;
            }

            return Path.Combine(searchDirs[1], primaryFileName);
        }
    }
}
