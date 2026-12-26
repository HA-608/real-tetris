using System;
using System.Collections.Generic;
using TetrisLeaderboard.Core;
using UnityEngine;

namespace TetrisLeaderboard.Environment
{
    /// <summary>
    /// Coordinates the 3D top-three podium slots (center #1 gold, left #2 silver/cyan, right #3 bronze/purple).
    /// </summary>
    public class PodiumController : MonoBehaviour
    {
        [SerializeField] private PodiumSlotView[] slots = new PodiumSlotView[3];
        [SerializeField] private Color rank1Color = new Color(1.0f, 0.84f, 0.0f);
        [SerializeField] private Color rank2Color = new Color(0.0f, 0.90f, 1.0f);
        [SerializeField] private Color rank3Color = new Color(0.75f, 0.28f, 1.0f);

        public event Action<PlayerRecord> PlayerSelected;
        public event Action<PlayerRecord> PlayerHovered;
        public event Action PlayerHoverExited;

        public void SetSlots(PodiumSlotView first, PodiumSlotView second, PodiumSlotView third)
        {
            UnsubscribeAll();
            slots = new PodiumSlotView[] { first, second, third };
            SubscribeAll();
        }

        private void OnEnable()
        {
            SubscribeAll();
        }

        private void OnDisable()
        {
            UnsubscribeAll();
        }

        private void SubscribeAll()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].SlotClicked -= HandleSlotClicked;
                slots[i].SlotHovered -= HandleSlotHovered;
                slots[i].SlotHoverExited -= HandleHoverExit;
                slots[i].SlotClicked += HandleSlotClicked;
                slots[i].SlotHovered += HandleSlotHovered;
                slots[i].SlotHoverExited += HandleHoverExit;
            }
        }

        private void UnsubscribeAll()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].SlotClicked -= HandleSlotClicked;
                slots[i].SlotHovered -= HandleSlotHovered;
                slots[i].SlotHoverExited -= HandleHoverExit;
            }
        }

        public void DisplayTopPlayers(List<PlayerRecord> rankedPlayers)
        {
            if (slots == null || slots.Length == 0) return;

            List<PlayerRecord> top = new List<PlayerRecord>();
            if (rankedPlayers != null)
            {
                for (int i = 0; i < Math.Min(3, rankedPlayers.Count); i++)
                {
                    top.Add(rankedPlayers[i]);
                }
            }

            float[] heights = PlayerStatsCalculator.ComputePodiumHeights(top, 0.22f);
            Color[] palette = new Color[] { rank1Color, rank2Color, rank3Color };

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].SetRankSlot(i + 1);
                slots[i].SetAccentColor(palette[Mathf.Min(i, palette.Length - 1)]);
                PlayerRecord p = i < top.Count ? top[i] : null;
                slots[i].Bind(p, heights[i]);
            }
        }

        public void HighlightPlayer(PlayerRecord selected)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                bool match = selected != null && slots[i].BoundPlayer != null
                    && string.Equals(slots[i].BoundPlayer.username, selected.username, StringComparison.OrdinalIgnoreCase);
                slots[i].SetSelected(match);
            }
        }

        public Transform GetSlotFocusTransform(PlayerRecord player)
        {
            if (slots == null || player == null) return transform;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].BoundPlayer != null
                    && string.Equals(slots[i].BoundPlayer.username, player.username, StringComparison.OrdinalIgnoreCase))
                {
                    return slots[i].transform;
                }
            }
            return transform;
        }

        private void HandleSlotClicked(PlayerRecord p)
        {
            if (PlayerSelected != null) PlayerSelected(p);
        }

        private void HandleSlotHovered(PlayerRecord p)
        {
            if (PlayerHovered != null) PlayerHovered(p);
        }

        private void HandleHoverExit()
        {
            if (PlayerHoverExited != null) PlayerHoverExited();
        }
    }
}
