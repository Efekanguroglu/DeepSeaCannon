using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Fırlatılan mermi. Yerçekimi ve akıntıyla uçar, ilk çarpmada patlar.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Projectile : MonoBehaviour
    {
        Rigidbody2D _body;
        ProjectileData _data;
        Battlefield _battlefield;
        float _age;
        bool _exploded;

        public ProjectileData Data => _data;
        public Team Team { get; private set; }

        void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
        }

        public void Launch(Vector2 velocity, ProjectileData data, Battlefield battlefield, Team team = Team.Left)
        {
            Team = team;
            _data = data;
            _battlefield = battlefield;
            _body.gravityScale = data.gravityScale;
            _body.linearVelocity = velocity;
            FaceVelocity();
        }

        void FixedUpdate()
        {
            if (_data == null) return;

            if (_battlefield != null)
                _body.AddForce(_battlefield.CurrentForce * _data.currentInfluence);

            FaceVelocity();

            _age += Time.fixedDeltaTime;
            if (_age >= _data.lifetime || (_battlefield != null && _battlefield.IsOutOfBounds(_body.position)))
                Destroy(gameObject);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (_exploded || _data == null) return;
            _exploded = true;

            Vector2 point = collision.contactCount > 0 ? collision.GetContact(0).point : _body.position;
            if (_battlefield != null) _battlefield.Explode(point, _data.craterRadius, _data.damage);
            Destroy(gameObject);
        }

        // Rakip baloncuk kubbesine giren mermi kenarda zararsızca yutulur
        void OnTriggerEnter2D(Collider2D other)
        {
            if (_exploded || _data == null) return;
            var dome = other.GetComponent<ShieldDome>();
            if (dome == null || !dome.IsUp || dome.Team == Team) return;

            _exploded = true;
            dome.Absorb(_data.damage);
            Destroy(gameObject);
        }

        // Merminin burnu uçuş yönüne baksın (torpido çizimi gelince önemli olacak).
        void FaceVelocity()
        {
            Vector2 v = _body.linearVelocity;
            if (v.sqrMagnitude < 0.01f) return;
            _body.SetRotation(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        }
    }
}
