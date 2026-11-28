using System.Collections.Generic;
using CannonDeepSea.Combat;
using CannonDeepSea.Submarine;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.EnvironmentSystem
{
    /// <summary>
    /// Süs balığı sürüsü: suda tembelce dolaşan küçük balıklar. Yakınlarında bir patlama olursa ya da bir denizaltı
    /// içlerinden geçerse dağılırlar, biraz sonra yeniden toplanırlar. Oynanışa etkisi yoktur; deniz canlı görünsün diye.
    /// Bütün sürü tek bileşenle yönetilir (balık başına bileşen yok).
    /// </summary>
    public sealed class FishSchool : MonoBehaviour
    {
        [SerializeField] Sprite fishSprite;
        [SerializeField, Range(3, 24)] int count = 9;
        [SerializeField] Color tint = new Color(1f, 0.86f, 0.5f, 1f);
        [SerializeField, Min(0.05f)] float fishScale = 0.85f;
        [SerializeField] int sortingOrder = 3;
        [Tooltip("Sürünün yayıldığı alan (birim).")]
        [SerializeField] Vector2 spread = new Vector2(1.4f, 0.7f);
        [SerializeField, Min(0.1f)] float cruiseSpeed = 1.1f;
        [Tooltip("Patlama bu mesafeye kadar korkutur (krater yarıçapına eklenir).")]
        [SerializeField, Min(0f)] float scareDistance = 3.5f;
        [SerializeField, Min(0f)] float scareSpeed = 7f;
        [SerializeField, Min(0f)] float submarineScareDistance = 1.2f;

        struct Fish
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector2 position;
            public Vector2 velocity;
            public Vector2 offset;
            public float phase;
            public float scared;
        }

        readonly List<Fish> _fish = new List<Fish>();
        Battlefield _battlefield;
        DestructibleTerrain _terrain;
        SubmarineController[] _subs = new SubmarineController[0];
        Vector2 _center;
        Vector2 _heading;
        float _turnTimer;
        float _seed;

        /// <summary>Sürünün rengini kurulmadan önce ayarlar.</summary>
        public void SetTint(Color color) => tint = color;

        void Start()
        {
            _battlefield = FindAnyObjectByType<Battlefield>();
            _terrain = _battlefield != null ? _battlefield.Terrain : FindAnyObjectByType<DestructibleTerrain>();
            if (_battlefield != null) _battlefield.Exploded += OnExploded;
            _subs = FindObjectsByType<SubmarineController>();
            _seed = Random.Range(0f, 100f);
            _center = transform.position;
            _heading = Random.insideUnitCircle.normalized;
            if (_heading.sqrMagnitude < 0.01f) _heading = Vector2.right;

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Balık " + (i + 1));
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = fishSprite;
                sr.sortingOrder = sortingOrder;
                sr.color = Color.Lerp(tint, Color.white, Random.Range(0f, 0.25f));
                float s = fishScale * Random.Range(0.8f, 1.15f);
                go.transform.localScale = new Vector3(s, s, 1f);
                Vector2 offset = new Vector2(Random.Range(-1f, 1f) * spread.x, Random.Range(-1f, 1f) * spread.y);
                Vector2 start = _center + offset;
                go.transform.position = start;
                _fish.Add(new Fish { transform = go.transform, renderer = sr, position = start, offset = offset, phase = Random.Range(0f, 6.28f) });
            }
        }

        void OnDestroy()
        {
            if (_battlefield != null) _battlefield.Exploded -= OnExploded;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            MoveCenter(dt);

            for (int i = 0; i < _fish.Count; i++)
            {
                Fish f = _fish[i];
                if (f.transform == null) continue;
                f.scared = Mathf.Max(0f, f.scared - dt);

                // Denizaltı içlerinden geçerse kaçış
                foreach (SubmarineController sub in _subs)
                {
                    if (sub == null) continue;
                    Vector2 away = f.position - (Vector2)sub.transform.position;
                    if (away.sqrMagnitude < submarineScareDistance * submarineScareDistance)
                    {
                        f.velocity += away.normalized * scareSpeed * 0.5f * dt * 8f;
                        f.scared = Mathf.Max(f.scared, 0.6f);
                    }
                }

                // Sürüde kendi yerine doğru, hafif dalgalanarak yüz
                Vector2 wobble = new Vector2(Mathf.Sin(Time.time * 0.9f + f.phase), Mathf.Cos(Time.time * 1.3f + f.phase * 1.7f)) * 0.25f;
                Vector2 target = _center + f.offset + wobble;
                Vector2 desired = (target - f.position) * 1.6f;
                float maxSpeed = f.scared > 0f ? scareSpeed : cruiseSpeed * 1.6f;
                float steer = f.scared > 0f ? 1.5f : 3f;
                f.velocity = Vector2.MoveTowards(f.velocity, Vector2.ClampMagnitude(desired, maxSpeed), steer * dt * (f.scared > 0f ? 1f : 2f));
                f.velocity *= Mathf.Exp(-0.6f * dt);
                f.position += f.velocity * dt;

                // Zemine girmesin
                if (_terrain != null && _terrain.IsSolidAt(f.position))
                {
                    f.position += Vector2.up * 2.5f * dt;
                    if (f.velocity.y < 0f) f.velocity.y = -f.velocity.y * 0.5f;
                }

                f.transform.position = new Vector3(f.position.x, f.position.y, 0f);
                float vx = Mathf.Abs(f.velocity.x) > 0.05f ? f.velocity.x : _heading.x;
                Vector3 sc = f.transform.localScale;
                float sx = Mathf.Abs(sc.x) * (vx >= 0f ? 1f : -1f);
                f.transform.localScale = new Vector3(sx, sc.y, 1f);
                float tilt = Mathf.Clamp(f.velocity.y * 12f, -35f, 35f) * Mathf.Sign(sx);
                f.transform.localRotation = Quaternion.Euler(0f, 0f, tilt + Mathf.Sin(Time.time * 10f + f.phase) * (f.scared > 0f ? 8f : 3f));
                _fish[i] = f;
            }
        }

        // Sürü merkezi suyun ortasında tembel bir yol izler
        void MoveCenter(float dt)
        {
            _turnTimer -= dt;
            if (_turnTimer <= 0f)
            {
                _turnTimer = Random.Range(3f, 7f);
                _heading = (_heading + Random.insideUnitCircle * 0.8f).normalized;
            }

            Rect bounds = _terrain != null ? _terrain.WorldBounds : new Rect(0f, 0f, 32f, 18f);
            float floor = bounds.yMin + 2f;
            if (_terrain != null && _terrain.TryGetSurfaceY(_center.x, out float surface)) floor = surface + 1.3f;
            float ceiling = bounds.yMax - 1.5f;

            if (_center.x < bounds.xMin + 2f) _heading.x = Mathf.Abs(_heading.x) + 0.2f;
            if (_center.x > bounds.xMax - 2f) _heading.x = -Mathf.Abs(_heading.x) - 0.2f;
            if (_center.y < floor) _heading.y = Mathf.Abs(_heading.y) + 0.3f;
            if (_center.y > ceiling) _heading.y = -Mathf.Abs(_heading.y) - 0.3f;
            _heading = _heading.normalized;
            _heading.y *= 0.6f;

            Vector2 drift = _battlefield != null ? _battlefield.CurrentForce * 0.15f : Vector2.zero;
            _center += (_heading * cruiseSpeed + drift) * dt;
        }

        void OnExploded(Explosion explosion)
        {
            float reach = explosion.Radius + scareDistance;
            for (int i = 0; i < _fish.Count; i++)
            {
                Fish f = _fish[i];
                Vector2 away = f.position - explosion.Point;
                float d = away.magnitude;
                if (d > reach) continue;
                float strength = 1f - d / reach;
                f.velocity += (d > 0.01f ? away / d : Random.insideUnitCircle.normalized) * scareSpeed * (0.6f + strength);
                f.scared = 1.6f + strength * 1.4f;
                _fish[i] = f;
            }
            // Sürü de oradan uzaklaşır
            Vector2 centerAway = _center - explosion.Point;
            if (centerAway.magnitude < reach) _heading = (centerAway.normalized + _heading * 0.3f).normalized;
        }
    }
}
