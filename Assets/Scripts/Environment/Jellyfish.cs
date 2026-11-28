using CannonDeepSea.Combat;
using CannonDeepSea.Effects;
using CannonDeepSea.Submarine;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.EnvironmentSystem
{
    /// <summary>
    /// Gezen denizanası: suda nabız gibi kasılarak süzülür, akıntıyla kayar. Bir denizaltı ona değerse
    /// denizaltı kısa bir süre şoklanır (yüzemez, ateş edemez) ve hafifçe savrulur. Her iki taraf için aynı tehlike.
    /// Yakınında patlama olursa söner ve kaybolur (yönetici bir süre sonra yenisini çıkarır).
    /// </summary>
    public sealed class Jellyfish : MonoBehaviour
    {
        [SerializeField] Transform body;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] StunVisual stunVisual;
        [SerializeField, Min(0.1f)] float touchRadius = 0.6f;
        [SerializeField, Min(0.1f)] float stunSeconds = 1.6f;
        [SerializeField, Min(0f)] float knockback = 3.5f;
        [SerializeField, Min(0.1f)] float pulseInterval = 1.7f;
        [SerializeField, Min(0f)] float pulseImpulse = 1.1f;
        [SerializeField, Min(0f)] float sinkSpeed = 0.35f;
        [SerializeField, Min(0f)] float shockCooldown = 2.5f;
        [Tooltip("Patlama bu kadar yakına düşerse denizanası söner (krater yarıçapına eklenir).")]
        [SerializeField, Min(0f)] float fragility = 0.9f;

        Battlefield _battlefield;
        DestructibleTerrain _terrain;
        SubmarineController[] _subs = new SubmarineController[0];
        Vector2 _velocity;
        float _pulse;
        float _cooldown;
        float _dying = -1f;
        float _flash;
        Vector3 _bodyScale = Vector3.one;
        Color _glowColor = Color.white;

        public bool IsAlive => _dying < 0f;
        public event System.Action<Jellyfish> Died;

        void Start()
        {
            _battlefield = FindAnyObjectByType<Battlefield>();
            _terrain = _battlefield != null ? _battlefield.Terrain : FindAnyObjectByType<DestructibleTerrain>();
            if (_battlefield != null) _battlefield.Exploded += OnExploded;
            _subs = FindObjectsByType<SubmarineController>();
            _pulse = Random.Range(0f, pulseInterval);
            if (body != null) _bodyScale = body.localScale;
            if (glow != null) _glowColor = glow.color;
        }

        void OnDestroy()
        {
            if (_battlefield != null) _battlefield.Exploded -= OnExploded;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_dying >= 0f)
            {
                _dying += dt;
                float t = Mathf.Clamp01(_dying / 0.6f);
                if (body != null) body.localScale = _bodyScale * (1f + t * 0.3f);
                foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
                {
                    Color c = sr.color;
                    c.a = Mathf.Min(c.a, 1f - t);
                    sr.color = c;
                }
                transform.position += Vector3.up * dt * 0.5f;
                if (t >= 1f) Destroy(gameObject);
                return;
            }

            _cooldown = Mathf.Max(0f, _cooldown - dt);
            _flash = Mathf.Max(0f, _flash - dt * 3f);

            // Nabız: çan kasılır, yukarı itilir; arada yavaşça batar
            _pulse += dt;
            float phase = _pulse / pulseInterval;
            if (phase >= 1f)
            {
                _pulse = 0f;
                phase = 0f;
                _velocity += new Vector2(Random.Range(-0.25f, 0.25f), 1f) * pulseImpulse;
            }
            _velocity += Vector2.down * sinkSpeed * dt;
            if (_battlefield != null) _velocity += _battlefield.CurrentForce * 0.08f * dt;
            _velocity *= Mathf.Exp(-1.2f * dt);

            Vector2 p = (Vector2)transform.position + _velocity * dt;
            Rect bounds = _terrain != null ? _terrain.WorldBounds : new Rect(0f, 0f, 32f, 18f);
            float floor = bounds.yMin + 1f;
            if (_terrain != null && _terrain.TryGetSurfaceY(p.x, out float surface)) floor = surface + 1.4f;
            if (p.y < floor) _velocity.y += (floor - p.y) * 2f * dt;
            if (p.y > bounds.yMax - 2f) _velocity.y -= 1.5f * dt;
            if (p.x < bounds.xMin + 4f) _velocity.x += 0.4f * dt;
            if (p.x > bounds.xMax - 4f) _velocity.x -= 0.4f * dt;
            transform.position = new Vector3(p.x, p.y, 0f);

            if (body != null)
            {
                float squeeze = phase < 0.18f ? Mathf.Sin(phase / 0.18f * Mathf.PI) : 0f;
                body.localScale = new Vector3(_bodyScale.x * (1f - squeeze * 0.18f), _bodyScale.y * (1f + squeeze * 0.12f), _bodyScale.z);
                body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-_velocity.x * 10f, -15f, 15f));
            }
            if (glow != null)
            {
                Color c = Color.Lerp(_glowColor, Color.white, _flash);
                c.a = _glowColor.a * (0.7f + 0.3f * Mathf.Sin(Time.time * 2.2f)) + _flash * 0.4f;
                glow.color = c;
            }

            if (_cooldown <= 0f) TouchSubmarines(p);
        }

        void TouchSubmarines(Vector2 p)
        {
            foreach (SubmarineController sub in _subs)
            {
                if (sub == null || sub.IsStunned) continue;
                Vector2 away = (Vector2)sub.transform.position - p;
                if (away.magnitude > touchRadius) continue;
                sub.Stun(stunSeconds);
                sub.Knock((away.sqrMagnitude > 0.001f ? away.normalized : Vector2.up) * knockback / 3f);
                StunVisual.Attach(stunVisual, sub.transform, Vector3.zero, 0.9f, stunSeconds);
                if (sub.PlayerControlled) CameraShake.Shake(0.3f);
                _cooldown = shockCooldown;
                _flash = 1f;
            }
        }

        void OnExploded(Explosion explosion)
        {
            if (_dying >= 0f) return;
            if (Vector2.Distance(explosion.Point, transform.position) > explosion.Radius + fragility) return;
            _dying = 0f;
            Died?.Invoke(this);
        }
    }
}
