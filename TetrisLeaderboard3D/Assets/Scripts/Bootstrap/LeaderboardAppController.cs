using System;
using System.Collections.Generic;
using TetrisLeaderboard.Core;
using TetrisLeaderboard.Data;
using TetrisLeaderboard.Environment;
using TetrisLeaderboard.UI;
using UnityEngine;

namespace TetrisLeaderboard.Bootstrap
{
    /// <summary>
    /// Root application coordinator connecting data loading, 3D podium, 3D bar chart,
    /// camera rig, particle feedback, and UI panels via clean C# events.
    /// </summary>
    public class LeaderboardAppController : MonoBehaviour
    {
        [SerializeField] private LeaderboardDataService dataService;
        [SerializeField] private PodiumController podiumController;
        [SerializeField] private ScoreBarChart3D scoreBarChart3D;
        [SerializeField] private CameraRigController cameraRig;
        [SerializeField] private AmbientParticleController particleController;
        [SerializeField] private LeaderboardUIController uiController;

        private LeaderboardSnapshot currentSnapshot;
        private List<PlayerRecord> filteredPlayers = new List<PlayerRecord>();
        private PlayerRecord selectedPlayer;
        private LeaderboardSortMode currentSort = LeaderboardSortMode.HighScoreDesc;
        private string currentSearch = "";
        private LeaderboardViewMode currentView = LeaderboardViewMode.Overview;

        public void Configure(
            LeaderboardDataService data,
            PodiumController podium,
            ScoreBarChart3D chart3D,
            CameraRigController cam,
            AmbientParticleController particles,
            LeaderboardUIController ui)
        {
            dataService = data;
            podiumController = podium;
            scoreBarChart3D = chart3D;
            cameraRig = cam;
            particleController = particles;
            uiController = ui;
        }

        private void OnEnable()
        {
            if (dataService != null)
            {
                dataService.SnapshotLoaded += HandleSnapshotLoaded;
                dataService.LoadError += HandleLoadError;
            }
            if (podiumController != null)
            {
                podiumController.PlayerSelected += HandlePlayerSelected;
                podiumController.PlayerHovered += HandlePlayerHovered;
                podiumController.PlayerHoverExited += HandlePlayerHoverExited;
            }
            if (uiController != null)
            {
                uiController.PlayerSelected += HandlePlayerSelected;
                uiController.ViewModeRequested += SwitchViewMode;
                uiController.RefreshRequested += HandleRefreshRequested;
                uiController.SearchChanged += HandleSearchChanged;
                uiController.SortChanged += HandleSortChanged;
            }
        }

        private void OnDisable()
        {
            if (dataService != null)
            {
                dataService.SnapshotLoaded -= HandleSnapshotLoaded;
                dataService.LoadError -= HandleLoadError;
            }
            if (podiumController != null)
            {
                podiumController.PlayerSelected -= HandlePlayerSelected;
                podiumController.PlayerHovered -= HandlePlayerHovered;
                podiumController.PlayerHoverExited -= HandlePlayerHoverExited;
            }
            if (uiController != null)
            {
                uiController.PlayerSelected -= HandlePlayerSelected;
                uiController.ViewModeRequested -= SwitchViewMode;
                uiController.RefreshRequested -= HandleRefreshRequested;
                uiController.SearchChanged -= HandleSearchChanged;
                uiController.SortChanged -= HandleSortChanged;
            }
        }

        private void Start()
        {
            if (uiController != null)
            {
                uiController.TransitionToView(LeaderboardViewMode.Overview);
                uiController.SetHoverInfo(null);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SwitchViewMode(LeaderboardViewMode.Overview);
            }
            else if (Input.GetKeyDown(KeyCode.Tab))
            {
                SwitchViewMode(currentView == LeaderboardViewMode.PlayerStats
                    ? LeaderboardViewMode.Overview
                    : LeaderboardViewMode.PlayerStats);
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                HandleRefreshRequested();
            }
        }

        private void HandleSnapshotLoaded(LeaderboardSnapshot snapshot)
        {
            currentSnapshot = snapshot ?? new LeaderboardSnapshot();
            if (currentSnapshot.players == null) currentSnapshot.players = new List<PlayerRecord>();

            // Keep previously selected player if still present
            if (selectedPlayer != null)
            {
                PlayerRecord refreshed = FindByUsername(currentSnapshot.players, selectedPlayer.username);
                selectedPlayer = refreshed;
            }
            if (selectedPlayer == null && currentSnapshot.players.Count > 0)
            {
                selectedPlayer = currentSnapshot.players[0];
            }

            if (podiumController != null)
            {
                List<PlayerRecord> ranked = new List<PlayerRecord>(currentSnapshot.players);
                PlayerStatsCalculator.SortAndRank(ranked, LeaderboardSortMode.HighScoreDesc);
                podiumController.DisplayTopPlayers(ranked);
                podiumController.HighlightPlayer(selectedPlayer);
            }

            ApplyFilterAndSort();

            if (scoreBarChart3D != null) scoreBarChart3D.ShowPlayerHistory(selectedPlayer);
            if (uiController != null)
            {
                uiController.UpdateStats(selectedPlayer, currentSnapshot.players.Count);
                string source = dataService != null && !string.IsNullOrEmpty(dataService.LastSourceLabel)
                    ? dataService.LastSourceLabel
                    : currentSnapshot.source;
                uiController.SetStatus("Synced: " + source + "  •  " + currentSnapshot.players.Count + " players", false);
            }
        }

        private void HandleLoadError(string error)
        {
            if (uiController != null)
            {
                uiController.SetStatus(error, true);
            }
        }

        private void HandlePlayerSelected(PlayerRecord player)
        {
            if (player == null) return;
            selectedPlayer = player;

            if (podiumController != null) podiumController.HighlightPlayer(player);
            if (uiController != null)
            {
                uiController.HighlightSelected(player);
                uiController.UpdateStats(player, currentSnapshot != null ? currentSnapshot.players.Count : 0);
                uiController.SetHoverInfo(player);
            }
            if (scoreBarChart3D != null) scoreBarChart3D.ShowPlayerHistory(player);

            if (particleController != null && podiumController != null && player.rank <= 3)
            {
                Transform t = podiumController.GetSlotFocusTransform(player);
                Color burstCol = player.rank == 1 ? new Color(1f, 0.84f, 0f) :
                                 player.rank == 2 ? new Color(0f, 0.9f, 1f) :
                                                    new Color(0.75f, 0.28f, 1f);
                particleController.PlaySelectionBurst(t.position + Vector3.up * 2.4f, burstCol);
            }

            SwitchViewMode(LeaderboardViewMode.PlayerStats);
        }

        private void HandlePlayerHovered(PlayerRecord player)
        {
            if (uiController != null) uiController.SetHoverInfo(player);
        }

        private void HandlePlayerHoverExited()
        {
            if (uiController != null) uiController.SetHoverInfo(selectedPlayer);
        }

        private void HandleRefreshRequested()
        {
            if (dataService != null) dataService.RefreshNow();
        }

        private void HandleSearchChanged(string query)
        {
            currentSearch = query ?? "";
            ApplyFilterAndSort();
        }

        private void HandleSortChanged(LeaderboardSortMode mode)
        {
            currentSort = mode;
            ApplyFilterAndSort();
        }

        private void ApplyFilterAndSort()
        {
            if (currentSnapshot == null || currentSnapshot.players == null) return;
            List<PlayerRecord> copy = new List<PlayerRecord>(currentSnapshot.players);
            PlayerStatsCalculator.SortAndRank(copy, currentSort);
            filteredPlayers = PlayerStatsCalculator.Filter(copy, currentSearch);
            if (uiController != null)
            {
                uiController.PopulateList(filteredPlayers, selectedPlayer);
            }
        }

        public void SwitchViewMode(LeaderboardViewMode mode)
        {
            currentView = mode;
            if (cameraRig != null)
            {
                Transform focus = (mode == LeaderboardViewMode.PodiumFocus && podiumController != null)
                    ? podiumController.GetSlotFocusTransform(selectedPlayer)
                    : null;
                cameraRig.TransitionTo(mode, focus);
            }
            if (uiController != null)
            {
                uiController.TransitionToView(mode);
            }
        }

        private static PlayerRecord FindByUsername(List<PlayerRecord> list, string username)
        {
            if (list == null || string.IsNullOrEmpty(username)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].username, username, StringComparison.OrdinalIgnoreCase))
                    return list[i];
            }
            return null;
        }
    }
}
