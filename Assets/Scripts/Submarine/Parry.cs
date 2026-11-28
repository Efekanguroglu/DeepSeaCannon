using System.Collections;
using System.Collections.Generic;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.Effects;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Savuşturma (E): kısa bir an denizaltının çevresine gelen düşman mermileri geldiği yöne geri savrulur
    /// ve artık savuşturanın mermisi olur (biraz daha hızlı ve güçlü). Zamanlama ister: erken ya da geç basılırsa
    /// boşa gider ve kısa bir bekleme başlar; başarılı savuşturma beklemeyi sıfırlar.
    /// Onarım sırasında savuşturulamaz. Rakip yapay zeka zorluğuna göre arada bir savuşturur.
    /// </summary>
    [RequireComponent(typeof(SubmarineController))]
    public sealed class Parry : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;
        [Tooltip("Basınca savuşturmanın açık kaldığı süre (sn).")]
        [SerializeField, Min(0.05f)] float window = 0.22f;
        [SerializeField, Min(0.1f)] float radius = 1.6f;
        [Tooltip("Boşa giden savuşturmadan sonraki bekleme (sn).")]
        [SerializeField, Min(0f)] float cooldown = 0.9f;
        [SerializeField, Min(1f)] float speedMultiplier = 1.15f;
        [SerializeField, Min(1f)] float damageMultiplier = 1.25f;
        [Tooltip("Başarılı savuşturmada oyunun kısa donması (gerçek sn).")]
        [SerializeField, Min(0f)] float hitStop = 0.07f;

        [Header("Görsel")]
        [SerializeField] SpriteRenderer ring;
        [SerializeField] TextMesh label;
        [SerializeField] ParticleSystem burst;

        static readonly Collider2D[] s_hits = new Collider2D[16];
        static Coroutine s_hitStop;

        SubmarineController _controller;
        Repairer _repairer;
        float _window;
        float _cooldown;
        float _labelTime = 10f;
        float _ringTime = 10f;
        bool _success;
        Vector3 _labelBase;
        Vector3 _labelScale = Vector3.one;
        readonly HashSet<int> _rolled = new HashSet<int>();

        /// <summary>Yapay zekanın her yaklaşan mermiyi savuşturma olasılığı (0 = hiç). Oyuncuda kullanılmaz.</summary>
        public float AutoChance { get; set; }
        public Team Team => team;
        public bool IsActive => _window > 0f;
        public bool Ready => _cooldown <= 0f && _window <= 0f && !_controller.IsStunned && (_repairer == null || !_repairer.IsRepairing);
        public float Radius => radius * RadiusMultiplier;

        /// <summary>Kaptan pasifinin savuşturma alanı çarpanı.</summary>
        public float RadiusMultiplier { get; set; } = 1f;
        public int SuccessCount { get; private set; }
        public string HintLine { get; private set; }
        public bool HintReady { get; private set; }

        public event System.Action<Projectile> Parried;

        void Awake()
        {
            _controller = GetComponent<SubmarineController>();
            _repairer = GetComponent<Repairer>();
            if (label != null)
            {
                _labelBase = label.transform.localPosition;
                _labelScale = label.transform.localScale;
                label.gameObject.SetActive(false);
            }
            if (ring != null) ring.enabled = false;
        }

        void Update()
        {
            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);

            if (_controller.PlayerControlled)
            {
                if (KeyboardInput.ParryPressedThisFrame && !UiFocus.Captured) TryParry();
                UpdateHint();
            }
            else
            {
                HintLine = null;
                if (AutoChance > 0f) ThinkAuto();
            }

            AnimateRing();
            AnimateLabel();
        }

        void FixedUpdate()
        {
            if (_window <= 0f) return;
            _window -= Time.fixedDeltaTime;
            DeflectAround();
            if (_window <= 0f && !_success) _cooldown = cooldown;
        }

        /// <summary>Savuşturmayı başlatır. Hazır değilse false.</summary>
        public bool TryParry()
        {
            if (!Ready) return false;
            _window = window;
            _success = false;
            _ringTime = 0f;
            DeflectAround();
            return true;
        }

        void DeflectAround()
        {
            Vector2 center = transform.position;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(1 << PhysicsLayers.ProjectileLayer);
            int count = Physics2D.OverlapCircle(center, Radius, filter, s_hits);
            for (int i = 0; i < count; i++)
            {
                Projectile projectile = s_hits[i].GetComponentInParent<Projectile>();
                if (projectile == null || projectile.Team == team || !projectile.CanBeParried) continue;

                Vector2 incoming = projectile.Body.linearVelocity;
                Vector2 away = (Vector2)projectile.transform.position - center;
                Vector2 back = incoming.sqrMagnitude > 0.01f ? -incoming.normalized : away.normalized;
                Vector2 dir = (back * 0.75f + away.normalized * 0.25f).normalized;
                float speed = Mathf.Max(incoming.magnitude, 8f) * speedMultiplier;
                projectile.Deflect(dir * speed, team, damageMultiplier);
                OnSuccess(projectile);
            }
        }

        void OnSuccess(Projectile projectile)
        {
            if (!_success)
            {
                _success = true;
                _cooldown = 0f;
                _labelTime = 0f;
                if (label != null) label.gameObject.SetActive(true);
                if (burst != null) burst.Play(true);
                CameraShake.Shake(0.35f);
                if (hitStop > 0f && s_hitStop == null) s_hitStop = StartCoroutine(HitStop(hitStop));
            }
            SuccessCount++;
            Parried?.Invoke(projectile);
        }

        static IEnumerator HitStop(float seconds)
        {
            float before = Time.timeScale;
            Time.timeScale = Mathf.Min(before, 0.05f);
            yield return new WaitForSecondsRealtime(seconds);
            if (Time.timeScale <= 0.05f + 0.0001f) Time.timeScale = before;
            s_hitStop = null;
        }

        // Yapay zeka: yaklaşan her düşman mermisi için bir kez zar atar
        void ThinkAuto()
        {
            if (!Ready) return;
            Vector2 center = transform.position;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(1 << PhysicsLayers.ProjectileLayer);
            int count = Physics2D.OverlapCircle(center, Radius * 0.85f, filter, s_hits);
            for (int i = 0; i < count; i++)
            {
                Projectile projectile = s_hits[i].GetComponentInParent<Projectile>();
                if (projectile == null || projectile.Team == team || !projectile.CanBeParried) continue;
                if (!_rolled.Add(projectile.GetHashCode())) continue;
                if (_rolled.Count > 64) _rolled.Clear();
                if (Random.value < AutoChance)
                {
                    TryParry();
                    return;
                }
            }
        }

        void UpdateHint()
        {
            // Yalnızca yakında bir düşman mermisi varken hatırlatır
            HintLine = null;
            Vector2 center = transform.position;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(1 << PhysicsLayers.ProjectileLayer);
            int count = Physics2D.OverlapCircle(center, Radius * 2.6f, filter, s_hits);
            for (int i = 0; i < count; i++)
            {
                Projectile projectile = s_hits[i].GetComponentInParent<Projectile>();
                if (projectile == null || projectile.Team == team || !projectile.CanBeParried) continue;
                HintReady = Ready;
                HintLine = Ready ? "E: Savuştur" : "E: Bekle";
                return;
            }
        }

        void AnimateRing()
        {
            if (ring == null) return;
            _ringTime += Time.unscaledDeltaTime;
            float life = 0.32f;
            bool show = _ringTime < life;
            if (ring.enabled != show) ring.enabled = show;
            if (!show) return;
            float t = _ringTime / life;
            float s = Mathf.Lerp(0.55f, 1f, 1f - (1f - t) * (1f - t)) * Radius;
            ring.transform.localScale = new Vector3(s, s, 1f);
            Color c = _success ? new Color(1f, 0.95f, 0.6f, 1f) : new Color(0.7f, 0.95f, 1f, 1f);
            c.a = 1f - t;
            ring.color = c;
        }

        void AnimateLabel()
        {
            if (label == null || !label.gameObject.activeSelf) return;
            _labelTime += Time.unscaledDeltaTime;
            float t = _labelTime / 1.2f;
            if (t >= 1f)
            {
                label.gameObject.SetActive(false);
                return;
            }
            label.transform.localPosition = _labelBase + Vector3.up * (0.5f * t);
            label.transform.rotation = Quaternion.identity;
            Color c = label.color;
            c.a = 1f - t * t;
            label.color = c;
            float pop = 1f + Mathf.Max(0f, 0.35f - t) * 1.5f;
            label.transform.localScale = _labelScale * pop;
        }
    }
}
