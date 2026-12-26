using UnityEngine;

namespace TetrisLeaderboard.Environment
{
    /// <summary>
    /// Controls subtle floating neon dust particles and a celebratory burst when selecting top players.
    /// </summary>
    public class AmbientParticleController : MonoBehaviour
    {
        [SerializeField] private ParticleSystem ambientDust;
        [SerializeField] private ParticleSystem selectionBurst;

        public void Configure(ParticleSystem dust, ParticleSystem burst)
        {
            ambientDust = dust;
            selectionBurst = burst;
        }

        public void PlaySelectionBurst(Vector3 worldPos, Color color)
        {
            if (selectionBurst == null) return;
            selectionBurst.transform.position = worldPos;
            ParticleSystem.MainModule main = selectionBurst.main;
            main.startColor = color;
            selectionBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            selectionBurst.Play();
        }
    }
}
