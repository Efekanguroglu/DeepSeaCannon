using System.Collections.Generic;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Volkanik Baca (deniz altındaki sıcak su bacası): belirli aralıklarla püskürür ve çevresindeki
    /// düşman yapılarına hasar verir. Püskürmeden önce uyarır: çatlaklar parlar, kabarcıklar çoğalır,
    /// menzil halkası belirir. Böylece iki taraf da ne zaman püsküreceğini görür.
    /// </summary>
    [RequireComponent(typeof(Building))]
    public sealed class ThermalVent : MonoBehaviour, IUpgradeHandler
    {
        Building _stunSource;
        bool Stunned => (_stunSource != null ? _stunSource : (_stunSource = GetComponentInParent<Building>())) != null && _stunSource.IsStunned;

        [SerializeField, Min(0.5f)] float interval = 6f;
        [Tooltip("Püskürmeden önceki uyarı süresi (sn).")]
        [SerializeField, Min(0f)] float warning = 1.3f;
        [SerializeField, Min(0.1f)] float radius = 4f;
        [SerializeField, Min(0f)] float damage = 18f;
        [Tooltip("Menzil kenarındaki hasar oranı (merkezde tam hasar).")]
        [SerializeField, Range(0f, 1f)] float edgeDamage = 0.5f;
        [Tooltip("Her yükseltme seviyesinin hasara eklediği oran.")]
        [SerializeField, Min(0f)] float damagePerLevel = 0.3f;
        [Tooltip("Her yükseltme seviyesinin bekleme süresinden düştüğü oran.")]
        [SerializeField, Range(0f, 0.3f)] float intervalPerLevel = 0.12f;

        [Header("Görsel")]
        [Tooltip("Bacanın ağzı; püskürme buradan çıkar, menzil buradan ölçülür.")]
        [SerializeField] Transform mouth;
        [Tooltip("Çatlakların sıcak ışığı.")]
        [SerializeField] SpriteRenderer glow;
        [Tooltip("Sürekli: ince kabarcıklar ve titreşen sıcak su; uyarıda çoğalır.")]
        [SerializeField] ParticleSystem simmer;
        [Tooltip("Püskürmede birlikte oynatılan parçalar (mineral bulutu, kabarcık patlaması, şok halkası).")]
        [SerializeField] ParticleSystem[] eruption;
        [Tooltip("Uyarıda beliren menzil halkası.")]
        [SerializeField] LineRenderer rangeRing;
        [SerializeField, Range(16, 96)] int ringSegments = 56;

        Building _building;
        float _timer;
        float _flash;
        int _level = 1;
        readonly List<Building> _hits = new List<Building>();

        public float Radius => radius;
        public float Interval => interval * Mathf.Max(0.3f, 1f - intervalPerLevel * (_level - 1));
        public float Damage => damage * (1f + damagePerLevel * (_level - 1));
        public float Warning01 => warning <= 0f ? 0f : Mathf.Clamp01((_timer - (Interval - warning)) / warning);
        Vector2 Origin => mouth != null ? (Vector2)mouth.position : (Vector2)transform.position;

        public event System.Action<ThermalVent> Erupted;

        void Awake()
        {
            _building = GetComponent<Building>();
            _timer = Random.Range(0f, interval * 0.4f);
            if (rangeRing != null)
            {
                rangeRing.useWorldSpace = true;
                rangeRing.loop = true;
                rangeRing.positionCount = ringSegments;
                rangeRing.enabled = false;
            }
        }

        public void ApplyLevel(int level) => _level = Mathf.Max(1, level);

        void Update()
        {
            if (!Stunned) _timer += Time.deltaTime;
            float w = Warning01;
            _flash = Mathf.Max(0f, _flash - Time.deltaTime * 2.5f);

            if (glow != null)
            {
                Color c = glow.color;
                float idle = 0.3f + 0.1f * Mathf.Sin(Time.time * 2.5f);
                float alarm = w * (0.65f + 0.35f * Mathf.Sin(Time.time * 28f));
                c.a = Mathf.Max(idle, alarm, _flash);
                glow.color = c;
            }

            if (simmer != null)
            {
                ParticleSystem.EmissionModule emission = simmer.emission;
                emission.rateOverTimeMultiplier = Mathf.Lerp(3f, 22f, w);
            }

            UpdateRing(Mathf.Max(w, _flash) * 0.55f);

            if (_timer >= Interval)
            {
                _timer = 0f;
                Erupt();
            }
        }

        void Erupt()
        {
            _flash = 1f;
            if (eruption != null)
            {
                foreach (ParticleSystem part in eruption)
                {
                    if (part != null) part.Play(true);
                }
            }

            // Önce topla: hasar bir yapıyı yıkıp listeyi değiştirebilir
            Vector2 origin = Origin;
            _hits.Clear();
            foreach (Building building in Building.All)
            {
                if (building != null && building.Team != _building.Team && Distance(building, origin) <= radius) _hits.Add(building);
            }
            foreach (Building building in _hits)
            {
                if (building == null) continue;
                float falloff = Mathf.Lerp(1f, edgeDamage, Distance(building, origin) / radius);
                building.Health.Damage(Damage * falloff);
            }
            Erupted?.Invoke(this);
        }

        // Yapının kutusuna en yakın noktaya uzaklık
        static float Distance(Building building, Vector2 point)
        {
            Vector2 half = building.Size * 0.5f;
            Vector2 d = building.Center - point;
            float dx = Mathf.Max(0f, Mathf.Abs(d.x) - half.x);
            float dy = Mathf.Max(0f, Mathf.Abs(d.y) - half.y);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        void UpdateRing(float alpha)
        {
            if (rangeRing == null) return;
            rangeRing.enabled = alpha > 0.01f;
            if (!rangeRing.enabled) return;
            Vector2 o = Origin;
            for (int i = 0; i < ringSegments; i++)
            {
                float a = i * Mathf.PI * 2f / ringSegments;
                rangeRing.SetPosition(i, new Vector3(o.x + Mathf.Cos(a) * radius, o.y + Mathf.Sin(a) * radius, 0f));
            }
            Color c = rangeRing.startColor;
            c.a = alpha;
            rangeRing.startColor = c;
            rangeRing.endColor = c;
        }
    }
}
