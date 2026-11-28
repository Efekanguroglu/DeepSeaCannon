using System.Collections.Generic;
using CannonDeepSea.Core;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Sahnedeki bir yapı. Fiziksel bir cisimdir: altındaki zemin oyulursa düşer,
    /// sert düşüşte hasar alır, haritanın dışına düşerse yok olur.
    /// Pivotu tabanının ortasındadır.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    public sealed class Building : MonoBehaviour
    {
        static readonly List<Building> s_all = new List<Building>();

        /// <summary>Sahnedeki tüm yapılar (etki alanı ve onarım bunu tarar).</summary>
        public static IReadOnlyList<Building> All => s_all;

        /// <summary>Herhangi bir yapı hasar alınca (yapı, hasar). Efektler ve geri bildirim bunu dinler.</summary>
        public static event System.Action<Building, float> AnyDamaged;

        /// <summary>Herhangi bir yapı canı bitip yıkılınca, yok olmadan hemen önce.</summary>
        public static event System.Action<Building> AnyDestroyed;

        [SerializeField] BuildingDefinition definition;
        [SerializeField] Team team;
        [Tooltip("Onarım kuralları: her darbenin ne kadarının kalıcı hasar olacağı buradan gelir.")]
        [SerializeField] RepairRules repairRules;

        [Header("Düşme")]
        [Tooltip("Bu hızın üstündeki çarpmalar hasar verir (birim/sn).")]
        [SerializeField, Min(0f)] float fallDamageThreshold = 4f;
        [SerializeField, Min(0f)] float fallDamagePerSpeed = 15f;
        [Tooltip("Bu yüksekliğin altına düşen yapı yok olur.")]
        [SerializeField] float destroyBelowY = -4f;

        [Header("Su ve devrilme")]
        [Tooltip("Suyun direnci: yapı düşerken ve savrulurken yavaşlar.")]
        [SerializeField, Min(0f)] float waterDrag = 0.6f;
        [SerializeField, Min(0f)] float waterAngularDrag = 2.5f;
        [Tooltip("Ağırlık merkezinin yüksekliği (boyun oranı). Alçak olan zor devrilir.")]
        [SerializeField, Range(0.1f, 0.5f)] float centerOfMassHeight = 0.3f;
        [Tooltip("Bu açıdan fazla eğilen yapı devrik sayılır: kuleler ateş edemez, onarılırken doğrulur.")]
        [SerializeField, Range(10f, 90f)] float toppleAngle = 55f;

        Health _health;
        Rigidbody2D _body;

        public BuildingDefinition Definition => definition;
        public Team Team => team;
        public Health Health => _health;
        public RepairRules RepairRules => repairRules;
        public Vector2 Size => definition != null ? definition.size : Vector2.one;
        public float InfluenceRadius => definition != null ? definition.influenceRadius : 0f;
        public Vector2 Center => (Vector2)transform.position + new Vector2(0f, Size.y * 0.5f);
        public Vector2 Top => (Vector2)transform.position + new Vector2(0f, Size.y);

        /// <summary>Dikten sapma açısı (derece).</summary>
        public float Tilt => Mathf.Abs(Mathf.DeltaAngle(0f, transform.eulerAngles.z));
        public bool IsTilted => Tilt > 6f;

        float _stunnedUntil = -1f;

        /// <summary>Şoklu yapı (denizanası): kule ateş edemez, üretim durur, kubbe söner.</summary>
        public bool IsStunned => Time.time < _stunnedUntil;
        public float StunLeft => Mathf.Max(0f, _stunnedUntil - Time.time);

        /// <summary>Herhangi bir yapı şoklanınca tetiklenir (süre).</summary>
        public static event System.Action<Building, float> AnyStunned;

        /// <summary>Yapıyı verilen süre boyunca şoklar; daha uzun bir şok varsa kısaltmaz.</summary>
        public void Stun(float seconds)
        {
            if (seconds <= 0f) return;
            _stunnedUntil = Mathf.Max(_stunnedUntil, Time.time + seconds);
            AnyStunned?.Invoke(this, seconds);
        }

        /// <summary>Devrik: kuleler ateş edemez; onarılırken doğrulur.</summary>
        public bool IsToppled => Tilt > toppleAngle;

        /// <summary>Onarım sırasında yapıyı yavaşça dikeltir (yan yatmışsa biraz kaldırarak).</summary>
        public void Straighten(float degreesPerSecond, float deltaTime)
        {
            if (_body == null) return;
            if (Tilt > 20f) _body.position += Vector2.up * 0.6f * deltaTime;
            _body.rotation = Mathf.MoveTowardsAngle(_body.rotation, 0f, degreesPerSecond * deltaTime);
            _body.angularVelocity = 0f;
            if (Tilt < 4f) Settle();
        }

        bool _loose;
        float _calm;

        /// <summary>Sarsılmış ve serbest: dönebilir, devrilebilir, yuvarlanabilir.</summary>
        public bool IsLoose => _loose;

        /// <summary>
        /// Yapıyı serbest bırakır (patlama sarstı ya da altı oyulup düşüyor). Durulunca ve neredeyse dikse
        /// kendiliğinden yeniden sabitlenir; böylece kurulan yapılar yamaçta kendi kendine devrilmez.
        /// </summary>
        public void Loosen()
        {
            if (definition != null && definition.floating) return;
            if (_body == null) return;
            _loose = true;
            _calm = 0f;
            _body.constraints = RigidbodyConstraints2D.None;
        }

        void Settle()
        {
            _loose = false;
            if (_body != null) _body.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        // Su altı fiziği: suyun direnci ve alçak ağırlık merkezi; sarsılana kadar dönmez
        void ConfigureBody()
        {
            if (_body == null) return;
            if (definition != null && definition.floating)
            {
                // Yüzen yapı: suda asılı durur, itilmez, düşmez
                _body.bodyType = RigidbodyType2D.Kinematic;
                _body.linearVelocity = Vector2.zero;
                _body.constraints = RigidbodyConstraints2D.FreezeRotation;
                return;
            }
            _body.constraints = _loose ? RigidbodyConstraints2D.None : RigidbodyConstraints2D.FreezeRotation;
            _body.linearDamping = waterDrag;
            _body.angularDamping = waterAngularDrag;
            _body.centerOfMass = new Vector2(0f, Size.y * centerOfMassHeight);
        }

        void Awake()
        {
            _health = GetComponent<Health>();
            if (repairRules != null) _health.ScarRatio = repairRules.scarRatio;
            _body = GetComponent<Rigidbody2D>();
            ConfigureBody();
            if (definition != null) _health.SetMax(definition.maxHealth);
            _health.Died += OnDied;
            _health.Damaged += OnDamaged;
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        /// <summary>İnşa edilen yapıyı kurar: tür, sahip takım ve zemin bağlantısı.</summary>
        public void Initialize(BuildingDefinition buildingDefinition, Team owner, DestructibleTerrain terrain)
        {
            definition = buildingDefinition;
            team = owner;
            _health.SetMax(definition.maxHealth);
            ConfigureBody();

            var snap = GetComponent<SnapToGround>();
            if (snap != null) snap.SetTerrain(terrain);
        }

        void FixedUpdate()
        {
            if (_body.position.y < destroyBelowY) Destroy(gameObject);

            if (definition != null && definition.floating) return;

            // Altı oyulup hızla düşen yapı serbest kalır, takla atabilir
            if (!_loose && _body.linearVelocity.sqrMagnitude > 2.25f) Loosen();

            if (_loose)
            {
                bool calm = _body.linearVelocity.sqrMagnitude < 0.01f && Mathf.Abs(_body.angularVelocity) < 3f;
                _calm = calm ? _calm + Time.fixedDeltaTime : 0f;
                if (_calm > 1.2f && Tilt < 12f) Settle();
            }
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            // Mermi çarpması düşme sayılmaz; onun hasarını patlama verir
            if (collision.gameObject.layer == PhysicsLayers.ProjectileLayer) return;

            float impact = collision.relativeVelocity.magnitude;
            if (impact > fallDamageThreshold)
                _health.Damage((impact - fallDamageThreshold) * fallDamagePerSpeed);
        }

        void OnDamaged(Health health, float amount) => AnyDamaged?.Invoke(this, amount);

        void OnDied(Health health)
        {
            AnyDestroyed?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
