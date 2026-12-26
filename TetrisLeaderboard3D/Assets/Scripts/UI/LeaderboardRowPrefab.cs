using System;
using TMPro;
using TetrisLeaderboard.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TetrisLeaderboard.UI
{
    /// <summary>
    /// Dynamically instantiated UI prefab row for the scrollable leaderboard list.
    /// Provides hover highlighting, selected state styling, and click callbacks.
    /// </summary>
    public class LeaderboardRowPrefab : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image accentStripe;
        [SerializeField] private TextMeshProUGUI rankLabel;
        [SerializeField] private TextMeshProUGUI usernameLabel;
        [SerializeField] private TextMeshProUGUI metaLabel;
        [SerializeField] private TextMeshProUGUI scoreLabel;

        [SerializeField] private Color normalBg = new Color(0.06f, 0.08f, 0.14f, 0.85f);
        [SerializeField] private Color hoverBg = new Color(0.11f, 0.16f, 0.27f, 0.96f);
        [SerializeField] private Color selectedBg = new Color(0.10f, 0.24f, 0.34f, 0.98f);

        public PlayerRecord BoundPlayer { get; private set; }
        public event Action<PlayerRecord> RowClicked;

        private bool isHovered = false;
        private bool isSelected = false;

        public void Configure(
            Image bg,
            Image stripe,
            TextMeshProUGUI rank,
            TextMeshProUGUI user,
            TextMeshProUGUI meta,
            TextMeshProUGUI score)
        {
            backgroundImage = bg;
            accentStripe = stripe;
            rankLabel = rank;
            usernameLabel = user;
            metaLabel = meta;
            scoreLabel = score;
        }

        public void Bind(PlayerRecord player, bool selected)
        {
            BoundPlayer = player;
            isSelected = selected;

            Color rankColor = GetRankColor(player.rank);

            if (rankLabel != null)
            {
                rankLabel.text = "#" + player.rank;
                rankLabel.color = rankColor;
            }
            if (usernameLabel != null)
            {
                usernameLabel.text = player.username;
            }
            if (metaLabel != null)
            {
                metaLabel.text = player.hasMatchHistory
                    ? player.gamesPlayed + " games  •  Avg " + player.averageScore.ToString("N0")
                    : player.GetDisplayName();
            }
            if (scoreLabel != null)
            {
                scoreLabel.text = player.highScore.ToString("N0");
                scoreLabel.color = player.rank == 1 ? new Color(1.0f, 0.84f, 0.0f) : new Color(0.0f, 0.90f, 1.0f);
            }
            if (accentStripe != null)
            {
                accentStripe.color = rankColor;
            }

            ApplyVisuals();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            if (backgroundImage != null)
            {
                backgroundImage.color = isSelected ? selectedBg : (isHovered ? hoverBg : normalBg);
            }
            if (accentStripe != null)
            {
                accentStripe.gameObject.SetActive(isSelected || isHovered || (BoundPlayer != null && BoundPlayer.rank <= 3));
            }
        }

        private static Color GetRankColor(int rank)
        {
            if (rank == 1) return new Color(1.0f, 0.84f, 0.0f);   // Gold
            if (rank == 2) return new Color(0.0f, 0.90f, 1.0f);   // Cyan
            if (rank == 3) return new Color(0.75f, 0.28f, 1.0f);  // Purple
            return new Color(0.55f, 0.65f, 0.80f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            ApplyVisuals();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            ApplyVisuals();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (BoundPlayer != null && RowClicked != null)
            {
                RowClicked(BoundPlayer);
            }
        }
    }
}
