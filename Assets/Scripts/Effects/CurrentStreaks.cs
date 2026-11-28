using CannonDeepSea.EnvironmentSystem;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Akıntının suda görünmesi: kameranın önünde, akıntı yönünde süzülen ince, uzamış su çizgileri ve
    /// toz zerreleri. Akıntı güçlendikçe çizgiler hızlanır, uzar ve çoğalır; durgun suda neredeyse kaybolur.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class CurrentStreaks : MonoBehaviour
    {
        [SerializeField] WaterCurrent current;
        [SerializeField] Camera view;
        [SerializeField, Min(0f)] float speedPerStrength = 1.6f;
        [SerializeField, Min(0f)] float maxRate = 26f;

        ParticleSystem _ps;
        ParticleSystem.Particle[] _particles = new ParticleSystem.Particle[256];

        void Start()
        {
            _ps = GetComponent<ParticleSystem>();
            if (current == null) current = FindAnyObjectByType<WaterCurrent>();
            if (view == null) view = Camera.main;
        }

        void LateUpdate()
        {
            if (current == null || view == null) return;
            float s = current.Strength;
            float t = Mathf.Clamp01(Mathf.Abs(s) / Mathf.Max(0.01f, current.MaxStrength));

            // Kameranın görüş alanı kadar bir kutudan doğar
            float h = view.orthographicSize, w = h * view.aspect;
            transform.position = new Vector3(view.transform.position.x, view.transform.position.y, 0f);
            var shape = _ps.shape;
            shape.scale = new Vector3(w * 2.4f, h * 2f, 1f);
            var emission = _ps.emission;
            emission.rateOverTime = Mathf.Lerp(2f, maxRate, t) * (w / 16f);

            // Bütün zerreler akıntıyla aynı hızda kayar
            float vx = s * speedPerStrength;
            int n = _ps.GetParticles(_particles);
            for (int i = 0; i < n; i++)
            {
                Vector3 v = _particles[i].velocity;
                v.x = Mathf.Lerp(v.x, vx * (0.8f + 0.4f * (i % 5) / 4f), 0.1f);
                _particles[i].velocity = v;
            }
            _ps.SetParticles(_particles, n);

            var renderer = (ParticleSystemRenderer)_ps.GetComponent<Renderer>();
            renderer.velocityScale = Mathf.Lerp(0.05f, 0.35f, t);
        }
    }
}
