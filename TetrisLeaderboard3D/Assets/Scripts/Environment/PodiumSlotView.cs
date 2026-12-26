using System;
using System.Collections;
using TMPro;
using TetrisLeaderboard.Core;
using TetrisLeaderboard.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TetrisLeaderboard.Environment
{
    /// <summary>
    /// Interactive 3D podium pillar for one of the top three players.
    /// Supports animated height scaling, score count-up, hover glow, trophy bobbing,
    /// and mouse click selection (working cleanly alongside UI raycasts).
    /// </summary>
    public class PodiumSlotView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform pillarTransform;
        [SerializeField] private Renderer pillarRenderer;
        [SerializeField] private Renderer accentRingRenderer;
        [SerializeField] private Transform badgeAnchor;
        [SerializeField] private TextMeshPro rankText;
        [SerializeField] private TextMeshPro usernameText;
        [SerializeField] private AnimatedCounterText scoreCounter;
        [SerializeField] private Light spotLight;

        [Header("Settings")]
        [SerializeField] private int rankSlot = 1;
        [SerializeField] private float minHeight = 0.8f;
        [SerializeField] private float maxHeight = 3.8f;
        [SerializeField] private float growDuration = 0.75f;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobSpeed = 1.9f;

        public event Action<PlayerRecord> SlotClicked;
        public event Action<PlayerRecord> SlotHovered;
        public event Action SlotHoverExited;

        public PlayerRecord BoundPlayer { get; private set; }
        public int RankSlot { get { return rankSlot; } }

        private Color baseAccentColor = new Color(0f, 0.9f, 1f);
        private bool isHovered = false;
        private bool isSelected = false;
        private float currentHeight = 0.8f;
        private Vector3 badgeBaseLocalPos;
        private MaterialPropertyBlock pillarBlock;
        private MaterialPropertyBlock ringBlock;
        private Coroutine heightRoutine;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            pillarBlock = new MaterialPropertyBlock();
            ringBlock = new MaterialPropertyBlock();
            if (badgeAnchor != null)
            {
                badgeBaseLocalPos = badgeAnchor.localPosition;
            }
        }

        public void Configure(
            Transform pillar,
            Renderer pillarRend,
            Renderer ringRend,
            Transform badge,
            TextMeshPro rankLabel,
            TextMeshPro nameLabel,
            AnimatedCounterText counter,
            Light lightRef,
            int slot,
            Color accent)
        {
            pillarTransform = pillar;
            pillarRenderer = pillarRend;
            accentRingRenderer = ringRend;
            badgeAnchor = badge;
            rankText = rankLabel;
            usernameText = nameLabel;
            scoreCounter = counter;
            spotLight = lightRef;
            rankSlot = slot;
            baseAccentColor = accent;
            if (badgeAnchor != null) badgeBaseLocalPos = badgeAnchor.localPosition;
        }

        public void SetAccentColor(Color color)
        {
            baseAccentColor = color;
            UpdateVisualFeedback();
        }

        public void SetRankSlot(int slot)
        {
            rankSlot = Mathf.Clamp(slot, 1, 3);
        }

        public void Bind(PlayerRecord player, float normalizedHeight)
        {
            BoundPlayer = player;
            float targetHeight = Mathf.Lerp(minHeight, maxHeight, Mathf.Clamp01(normalizedHeight));

            if (rankText != null)
            {
                rankText.text = "#" + (player != null ? player.rank : rankSlot);
            }

            if (usernameText != null)
            {
                usernameText.text = player != null ? player.username : "—";
            }

            if (scoreCounter != null)
            {
                if (player != null)
                    scoreCounter.AnimateTo(player.highScore, 0.8f);
                else
                    scoreCounter.SetImmediate("0");
            }

            if (heightRoutine != null) StopCoroutine(heightRoutine);
            heightRoutine = StartCoroutine(AnimateHeightRoutine(targetHeight));
            UpdateVisualFeedback();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            UpdateVisualFeedback();
        }

        private void Update()
        {
            if (badgeAnchor != null)
            {
                float offset = Mathf.Sin(Time.time * bobSpeed + rankSlot * 1.1f) * bobAmplitude;
                float selectLift = isSelected ? 0.16f : (isHovered ? 0.08f : 0f);
                badgeAnchor.localPosition = badgeBaseLocalPos + Vector3.up * (currentHeight + offset + selectLift);
                badgeAnchor.Rotate(Vector3.up, (isSelected ? 48f : 22f) * Time.deltaTime, Space.Self);
            }
        }

        private IEnumerator AnimateHeightRoutine(float target)
        {
            float start = currentHeight;
            float elapsed = 0f;
            while (elapsed < growDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / growDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f); // EaseOutCubic
                currentHeight = Mathf.Lerp(start, target, eased);
                ApplyHeight(currentHeight);
                yield return null;
            }
            currentHeight = target;
            ApplyHeight(target);
            heightRoutine = null;
        }

        private void ApplyHeight(float h)
        {
            if (pillarTransform != null)
            {
                Vector3 s = pillarTransform.localScale;
                s.y = h;
                pillarTransform.localScale = s;
                Vector3 p = pillarTransform.localPosition;
                p.y = h * 0.5f;
                pillarTransform.localPosition = p;
            }
            if (accentRingRenderer != null)
            {
                Vector3 rp = accentRingRenderer.transform.localPosition;
                rp.y = h + 0.02f;
                accentRingRenderer.transform.localPosition = rp;
            }
            if (rankText != null)
            {
                Vector3 lp = rankText.transform.localPosition;
                lp.y = Mathf.Max(0.42f, h * 0.45f);
                rankText.transform.localPosition = lp;
            }
            if (usernameText != null)
            {
                Vector3 np = usernameText.transform.localPosition;
                np.y = h + 0.62f;
                usernameText.transform.localPosition = np;
            }
            if (scoreCounter != null)
            {
                Vector3 sp = scoreCounter.transform.localPosition;
                sp.y = h + 0.30f;
                scoreCounter.transform.localPosition = sp;
            }
        }

        private void UpdateVisualFeedback()
        {
            float intensity = isSelected ? 2.2f : (isHovered ? 1.5f : 0.75f);
            Color glow = baseAccentColor * intensity;

            if (accentRingRenderer != null)
            {
                accentRingRenderer.GetPropertyBlock(ringBlock);
                ringBlock.SetColor(ColorId, baseAccentColor);
                ringBlock.SetColor(BaseColorId, baseAccentColor);
                ringBlock.SetColor(EmissionColorId, glow);
                accentRingRenderer.SetPropertyBlock(ringBlock);
            }

            if (pillarRenderer != null)
            {
                pillarRenderer.GetPropertyBlock(pillarBlock);
                Color bodyTint = isSelected
                    ? Color.Lerp(new Color(0.10f, 0.13f, 0.22f), baseAccentColor, 0.22f)
                    : (isHovered ? new Color(0.12f, 0.16f, 0.26f) : new Color(0.08f, 0.10f, 0.18f));
                pillarBlock.SetColor(ColorId, bodyTint);
                pillarBlock.SetColor(BaseColorId, bodyTint);
                pillarRenderer.SetPropertyBlock(pillarBlock);
            }

            if (spotLight != null)
            {
                spotLight.color = baseAccentColor;
                spotLight.intensity = isSelected ? 5.2f : (isHovered ? 4.0f : 2.5f);
            }
        }

        private void OnMouseEnter()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            isHovered = true;
            UpdateVisualFeedback();
            if (BoundPlayer != null && SlotHovered != null) SlotHovered(BoundPlayer);
        }

        private void OnMouseExit()
        {
            isHovered = false;
            UpdateVisualFeedback();
            if (SlotHoverExited != null) SlotHoverExited();
        }

        private void OnMouseDown()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (BoundPlayer != null && SlotClicked != null) SlotClicked(BoundPlayer);
        }
    }
}
