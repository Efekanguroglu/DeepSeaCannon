using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Kraken dokunacının vuruşu: önce zeminde dönen bir girdap (uyarı), sonra dokunaç fırlar, vurur, sallanır ve geri çekilir.
    /// Hasar ve krater dokunaç tepeye vardığı anda bir kez uygulanır.
    /// </summary>
    public sealed class KrakenStrike : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float warning = 2.2f;
        [SerializeField, Min(0.05f)] float riseTime = 0.22f;
        [SerializeField, Min(0f)] float holdTime = 0.7f;
        [SerializeField, Min(0.05f)] float sinkTime = 0.45f;
        [Tooltip("Uyarı girdabı (döner, giderek belirginleşir).")]
        [SerializeField] SpriteRenderer vortex;
        [Tooltip("Dokunaç (pivotu altta; boyu 0'dan 1'e büyür).")]
        [SerializeField] Transform tentacle;
        [Tooltip("Dokunaç çıkarken savrulan bulanık su.")]
        [SerializeField] ParticleSystem eruption;
        [Tooltip("Vuruşun merkezi dokunacın dibinden bu kadar yukarıda.")]
        [SerializeField, Min(0f)] float strikeHeight = 0.5f;

        Team _team;
        float _damage;
        float _radius = 1f;
        Battlefield _battlefield;
        float _time;
        bool _struck;
        Vector3 _tentacleScale = Vector3.one;
        Color _vortexColor = Color.white;
        float _sway;

        public Team Team => _team;
        public float TimeToStrike => Mathf.Max(0f, warning + riseTime - _time);

        public void Init(Team team, float damage, float radius, Battlefield battlefield)
        {
            _team = team;
            _damage = damage;
            _radius = radius;
            _battlefield = battlefield != null ? battlefield : FindAnyObjectByType<Battlefield>();
            _sway = Random.Range(0f, 10f);
            if (tentacle != null)
            {
                _tentacleScale = tentacle.localScale;
                tentacle.localScale = new Vector3(_tentacleScale.x, 0f, _tentacleScale.z);
                // Kendi tarafına bakan dokunaç ters dönmesin: düşmana doğru kıvrılsın
                if (CannonDeepSea.AI.AiQueries.TryGetHeadquarters(team, out var hq) && hq.Center.x > transform.position.x) tentacle.localScale = new Vector3(-_tentacleScale.x, 0f, _tentacleScale.z);
                _tentacleScale.x = tentacle.localScale.x;
            }
            if (vortex != null) _vortexColor = vortex.color;
            Apply(0f);
        }

        void Update()
        {
            _time += Time.deltaTime;
            Apply(_time);
        }

        void Apply(float t)
        {
            float end = warning + riseTime + holdTime + sinkTime;

            if (vortex != null)
            {
                float appear = Mathf.Clamp01(t / (warning * 0.35f));
                float fade = t > warning + riseTime ? Mathf.Clamp01(1f - (t - warning - riseTime) / 0.4f) : 1f;
                float pulse = 1f + Mathf.Sin(t * 9f) * 0.06f;
                vortex.transform.localRotation = Quaternion.Euler(0f, 0f, -t * 55f); // yavaş: hızlı dönen sarmal baş döndürür
                vortex.transform.localScale = new Vector3(pulse, pulse * 0.45f, 1f) * Mathf.Lerp(0.8f, 1.45f, appear);
                Color c = _vortexColor;
                c.a *= appear * fade;
                vortex.color = c;
            }

            if (tentacle != null)
            {
                float h = 0f;
                if (t >= warning)
                {
                    float rise = Mathf.Clamp01((t - warning) / riseTime);
                    h = rise < 1f ? 1f - (1f - rise) * (1f - rise) : 1f;
                    if (rise >= 1f)
                    {
                        float after = t - warning - riseTime;
                        h = 1f + Mathf.Sin(after * 18f) * Mathf.Exp(-after * 6f) * 0.12f; // vuruş sarsıntısı
                        if (after > holdTime) h *= Mathf.Clamp01(1f - (after - holdTime) / sinkTime);
                    }
                }
                tentacle.localScale = new Vector3(_tentacleScale.x, _tentacleScale.y * h, _tentacleScale.z);
                tentacle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.4f + _sway) * 5f * h);
            }

            if (!_struck && t >= warning + riseTime * 0.85f) Strike();
            if (t >= end) Destroy(gameObject);
        }

        void Strike()
        {
            _struck = true;
            if (eruption != null) eruption.Play(true);
            if (_battlefield != null)
                _battlefield.Explode((Vector2)transform.position + Vector2.up * strikeHeight, _radius, _damage);
        }
    }
}
