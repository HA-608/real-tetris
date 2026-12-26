using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using TetrisLeaderboard.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TetrisLeaderboard.UI
{
    /// <summary>
    /// Top-level UI coordinator managing the scrollable leaderboard list,
    /// search/sort controls, smooth CanvasGroup view transitions, hover banner, and errors.
    /// </summary>
    public class LeaderboardUIController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private CanvasGroup leaderboardListGroup;
        [SerializeField] private CanvasGroup statsPanelGroup;
        [SerializeField] private StatsPanelController statsPanel;

        [Header("Header Controls")]
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI hoverBannerText;
        [SerializeField] private TMP_InputField searchInput;
        [SerializeField] private TMP_Dropdown sortDropdown;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button overviewButton;
        [SerializeField] private Button statsViewButton;

        [Header("Scrollable List")]
        [SerializeField] private LeaderboardRowPrefab rowPrefab;
        [SerializeField] private Transform listContent;

        public event Action<PlayerRecord> PlayerSelected;
        public event Action<LeaderboardViewMode> ViewModeRequested;
        public event Action RefreshRequested;
        public event Action<string> SearchChanged;
        public event Action<LeaderboardSortMode> SortChanged;

        private readonly List<LeaderboardRowPrefab> spawnedRows = new List<LeaderboardRowPrefab>();
        private Coroutine fadeRoutine;

        public void Configure(
            CanvasGroup listGroup,
            CanvasGroup statsGroup,
            StatsPanelController statsCtrl,
            TextMeshProUGUI statusLbl,
            TextMeshProUGUI hoverLbl,
            TMP_InputField search,
            TMP_Dropdown sort,
            Button refreshBtn,
            Button overviewBtn,
            Button statsBtn,
            LeaderboardRowPrefab prefab,
            Transform content)
        {
            leaderboardListGroup = listGroup;
            statsPanelGroup = statsGroup;
            statsPanel = statsCtrl;
            statusText = statusLbl;
            hoverBannerText = hoverLbl;
            searchInput = search;
            sortDropdown = sort;
            refreshButton = refreshBtn;
            overviewButton = overviewBtn;
            statsViewButton = statsBtn;
            rowPrefab = prefab;
            listContent = content;
            BindControls();
        }

        private void Awake()
        {
            BindControls();
        }

        private void BindControls()
        {
            if (refreshButton != null)
            {
                refreshButton.onClick.RemoveAllListeners();
                refreshButton.onClick.AddListener(delegate { if (RefreshRequested != null) RefreshRequested(); });
            }
            if (overviewButton != null)
            {
                overviewButton.onClick.RemoveAllListeners();
                overviewButton.onClick.AddListener(delegate { if (ViewModeRequested != null) ViewModeRequested(LeaderboardViewMode.Overview); });
            }
            if (statsViewButton != null)
            {
                statsViewButton.onClick.RemoveAllListeners();
                statsViewButton.onClick.AddListener(delegate { if (ViewModeRequested != null) ViewModeRequested(LeaderboardViewMode.PlayerStats); });
            }
            if (searchInput != null)
            {
                searchInput.onValueChanged.RemoveAllListeners();
                searchInput.onValueChanged.AddListener(delegate (string q) { if (SearchChanged != null) SearchChanged(q); });
            }
            if (sortDropdown != null)
            {
                sortDropdown.onValueChanged.RemoveAllListeners();
                sortDropdown.onValueChanged.AddListener(delegate (int idx) { if (SortChanged != null) SortChanged((LeaderboardSortMode)idx); });
            }
        }

        public void PopulateList(List<PlayerRecord> players, PlayerRecord selected)
        {
            ClearRows();
            if (rowPrefab == null || listContent == null || players == null) return;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerRecord p = players[i];
                LeaderboardRowPrefab row = Instantiate(rowPrefab, listContent);
                row.gameObject.SetActive(true);
                bool isSel = selected != null && string.Equals(selected.username, p.username, StringComparison.OrdinalIgnoreCase);
                row.Bind(p, isSel);
                row.RowClicked += HandleRowClicked;
                spawnedRows.Add(row);
            }
        }

        public void HighlightSelected(PlayerRecord selected)
        {
            for (int i = 0; i < spawnedRows.Count; i++)
            {
                LeaderboardRowPrefab row = spawnedRows[i];
                if (row == null) continue;
                bool match = selected != null && row.BoundPlayer != null
                    && string.Equals(row.BoundPlayer.username, selected.username, StringComparison.OrdinalIgnoreCase);
                row.SetSelected(match);
            }
        }

        public void UpdateStats(PlayerRecord player, int totalPlayers)
        {
            if (statsPanel != null)
            {
                statsPanel.ShowPlayer(player, totalPlayers);
            }
        }

        public void SetStatus(string text, bool isError = false)
        {
            if (statusText == null) return;
            statusText.text = text;
            statusText.color = isError
                ? new Color(1.0f, 0.36f, 0.42f)
                : new Color(0.58f, 0.72f, 0.88f);
        }

        public void SetHoverInfo(PlayerRecord player)
        {
            if (hoverBannerText == null) return;
            if (player == null)
            {
                hoverBannerText.text = "Click a podium pillar or row to inspect stats  •  Right-drag to orbit  •  Scroll to zoom";
            }
            else
            {
                hoverBannerText.text = "#" + player.rank + "  " + player.username + "  —  High Score: " + player.highScore.ToString("N0")
                    + (player.hasMatchHistory ? ("  (" + player.gamesPlayed + " games)") : "  (Legacy score)");
            }
        }

        public void TransitionToView(LeaderboardViewMode mode)
        {
            bool showStats = mode == LeaderboardViewMode.PlayerStats;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(CrossFadeRoutine(showStats));
        }

        private IEnumerator CrossFadeRoutine(bool showStats)
        {
            CanvasGroup targetOn = showStats ? statsPanelGroup : leaderboardListGroup;
            CanvasGroup targetOff = showStats ? leaderboardListGroup : statsPanelGroup;

            if (targetOn != null) targetOn.gameObject.SetActive(true);
            float startOn = targetOn != null ? targetOn.alpha : 0f;
            float startOff = targetOff != null ? targetOff.alpha : 1f;

            float duration = 0.30f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (targetOn != null) targetOn.alpha = Mathf.Lerp(startOn, 1f, t);
                if (targetOff != null) targetOff.alpha = Mathf.Lerp(startOff, 0f, t);
                yield return null;
            }

            if (targetOn != null)
            {
                targetOn.alpha = 1f;
                targetOn.interactable = true;
                targetOn.blocksRaycasts = true;
            }
            if (targetOff != null)
            {
                targetOff.alpha = 0f;
                targetOff.interactable = false;
                targetOff.blocksRaycasts = false;
                targetOff.gameObject.SetActive(false);
            }
            fadeRoutine = null;
        }

        private void HandleRowClicked(PlayerRecord player)
        {
            if (PlayerSelected != null) PlayerSelected(player);
        }

        private void ClearRows()
        {
            for (int i = 0; i < spawnedRows.Count; i++)
            {
                if (spawnedRows[i] != null)
                {
                    spawnedRows[i].RowClicked -= HandleRowClicked;
                    Destroy(spawnedRows[i].gameObject);
                }
            }
            spawnedRows.Clear();
        }
    }
}
