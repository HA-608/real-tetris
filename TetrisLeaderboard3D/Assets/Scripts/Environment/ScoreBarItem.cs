using System.Collections;
using TMPro;
using UnityEngine;

namespace TetrisLeaderboard.Environment
{
    /// <summary>
    /// Individual animated 3D bar used inside ScoreBarChart3D for historical match progression.
    /// </summary>
    public class ScoreBarItem : MonoBehaviour
    {
        [SerializeField] private Transform barMesh;
        [SerializeField] private Renderer barRenderer;
        [SerializeField] private TextMeshPro valueLabel;

        private Coroutine growRoutine;
        private MaterialPropertyBlock propBlock;
        private Color baseColor;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            propBlock = new MaterialPropertyBlock();
        }

        public void Configure(Transform mesh, Renderer rend, TextMeshPro label)
        {
            barMesh = mesh;
            barRenderer = rend;
            valueLabel = label;
        }

        public void Bind(int score, float targetHeight, Color color, float delaySeconds)
        {
            baseColor = color;
            if (valueLabel != null)
            {
                valueLabel.text = score.ToString("N0");
            }
            ApplyColor(color, 0.55f);

            if (growRoutine != null) StopCoroutine(growRoutine);
            growRoutine = StartCoroutine(GrowRoutine(Mathf.Max(0.15f, targetHeight), delaySeconds));
        }

        private IEnumerator GrowRoutine(float targetHeight, float delay)
        {
            SetHeight(0.05f);
            if (delay > 0f) yield return new WaitForSeconds(delay);

            float duration = 0.55f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                SetHeight(Mathf.Lerp(0.05f, targetHeight, eased));
                yield return null;
            }
            SetHeight(targetHeight);
            growRoutine = null;
        }

        private void SetHeight(float h)
        {
            if (barMesh != null)
            {
                Vector3 s = barMesh.localScale;
                s.y = h;
                barMesh.localScale = s;
                Vector3 p = barMesh.localPosition;
                p.y = h * 0.5f;
                barMesh.localPosition = p;
            }
            if (valueLabel != null)
            {
                Vector3 lp = valueLabel.transform.localPosition;
                lp.y = h + 0.25f;
                valueLabel.transform.localPosition = lp;
            }
        }

        private void ApplyColor(Color c, float emissionStrength)
        {
            if (barRenderer == null) return;
            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            barRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(ColorId, c);
            propBlock.SetColor(BaseColorId, c);
            propBlock.SetColor(EmissionColorId, c * emissionStrength);
            barRenderer.SetPropertyBlock(propBlock);
        }

        private void OnMouseEnter()
        {
            ApplyColor(Color.Lerp(baseColor, Color.white, 0.3f), 1.4f);
        }

        private void OnMouseExit()
        {
            ApplyColor(baseColor, 0.55f);
        }
    }
}
