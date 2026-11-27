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

        [SerializeField] BuildingDefinition definition;
        [SerializeField] Team team;

        [Header("Düşme")]
        [Tooltip("Bu hızın üstündeki çarpmalar hasar verir (birim/sn).")]
        [SerializeField, Min(0f)] float fallDamageThreshold = 4f;
        [SerializeField, Min(0f)] float fallDamagePerSpeed = 15f;
        [Tooltip("Bu yüksekliğin altına düşen yapı yok olur.")]
        [SerializeField] float destroyBelowY = -4f;

        Health _health;
        Rigidbody2D _body;

        public BuildingDefinition Definition => definition;
        public Team Team => team;
        public Health Health => _health;
        public Vector2 Size => definition != null ? definition.size : Vector2.one;
        public float InfluenceRadius => definition != null ? definition.influenceRadius : 0f;
        public Vector2 Center => (Vector2)transform.position + new Vector2(0f, Size.y * 0.5f);
        public Vector2 Top => (Vector2)transform.position + new Vector2(0f, Size.y);

        void Awake()
        {
            _health = GetComponent<Health>();
            _body = GetComponent<Rigidbody2D>();
            if (definition != null) _health.SetMax(definition.maxHealth);
            _health.Died += OnDied;
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        /// <summary>İnşa edilen yapıyı kurar: tür, sahip takım ve zemin bağlantısı.</summary>
        public void Initialize(BuildingDefinition buildingDefinition, Team owner, DestructibleTerrain terrain)
        {
            definition = buildingDefinition;
            team = owner;
            _health.SetMax(definition.maxHealth);

            var snap = GetComponent<SnapToGround>();
            if (snap != null) snap.SetTerrain(terrain);
        }

        void FixedUpdate()
        {
            if (_body.position.y < destroyBelowY) Destroy(gameObject);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            // Mermi çarpması düşme sayılmaz; onun hasarını patlama verir
            if (collision.gameObject.layer == PhysicsLayers.ProjectileLayer) return;

            float impact = collision.relativeVelocity.magnitude;
            if (impact > fallDamageThreshold)
                _health.Damage((impact - fallDamageThreshold) * fallDamagePerSpeed);
        }

        void OnDied(Health health) => Destroy(gameObject);
    }
}
