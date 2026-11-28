using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>Özel mermi davranışı (ayrılan füze, yengeç mayını, lazer, atom…). Mermiyle aynı nesnede durur.</summary>
    public interface IProjectileBehavior
    {
        /// <summary>Fırlatılınca bir kez.</summary>
        void OnLaunch(Projectile projectile);

        /// <summary>Her fizik adımında. true dönerse bu adımda süre ve harita sınırı denetlenmez.</summary>
        bool OnTick(Projectile projectile);

        /// <summary>Bir şeye çarpınca. true dönerse çarpmayı kendisi halletmiştir (varsayılan patlama olmaz).</summary>
        bool OnImpact(Projectile projectile, Vector2 point, Collider2D other);
    }

    /// <summary>Kubbeye girince yutulmak yerine kendi işini yapmak isteyen davranış (ör. denizanası kubbeyi söndürür).</summary>
    public interface IDomeAware
    {
        /// <summary>true dönerse kubbe mermiyi yutmaz; davranış durumu kendisi halletmiştir.</summary>
        bool OnDome(Projectile projectile, ShieldDome dome);
    }

    /// <summary>
    /// Fırlatılan mermi. Yerçekimi ve akıntıyla uçar, ilk çarpmada patlar.
    /// Özel silahlar davranışlarını aynı nesnedeki IProjectileBehavior bileşenleriyle ekler.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Projectile : MonoBehaviour
    {
        Rigidbody2D _body;
        ProjectileData _data;
        Battlefield _battlefield;
        float _age;
        bool _exploded;
        readonly List<IProjectileBehavior> _behaviors = new List<IProjectileBehavior>();

        public ProjectileData Data => _data;
        public Team Team { get; private set; }
        public Rigidbody2D Body => _body;
        public Battlefield Battlefield => _battlefield;
        public float Age => _age;
        public bool IsFinished => _exploded;

        /// <summary>Silah güçlendirmesinden gelen hasar çarpanı.</summary>
        public float DamageMultiplier { get; set; } = 1f;

        /// <summary>Silahın seviyesi (1 = temel).</summary>
        public int Level { get; set; } = 1;

        public float Damage => _data != null ? _data.damage * DamageMultiplier : 0f;

        /// <summary>Uçuş bitince bir kez tetiklenir: nasıl bittiği ve nerede. Rakip yapay zeka atışını buna göre düzeltir.</summary>
        public event System.Action<Projectile, ProjectileOutcome, Vector2> Finished;

        void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            GetComponents(_behaviors);
        }

        public void Launch(Vector2 velocity, ProjectileData data, Battlefield battlefield, Team team = Team.Left)
        {
            Team = team;
            _data = data;
            _battlefield = battlefield;
            _body.mass = data.mass;
            _body.linearDamping = data.waterDrag;
            _body.gravityScale = data.EffectiveGravity;
            _body.linearVelocity = velocity;
            FaceVelocity();
            foreach (IProjectileBehavior behavior in _behaviors)
            {
                behavior.OnLaunch(this);
                if (_exploded) return;
            }
        }

        void FixedUpdate()
        {
            if (_data == null || _exploded) return;

            bool skipChecks = false;
            foreach (IProjectileBehavior behavior in _behaviors)
            {
                skipChecks |= behavior.OnTick(this);
                if (_exploded) return;
            }

            if (_battlefield != null)
                _body.AddForce(_battlefield.CurrentForce * _data.currentInfluence);

            FaceVelocity();

            _age += Time.fixedDeltaTime;
            if (skipChecks) return;
            if (_age >= _data.lifetime || (_battlefield != null && _battlefield.IsOutOfBounds(_body.position)))
                End(ProjectileOutcome.Expired, _body.position);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (_exploded || _data == null) return;

            Vector2 point = collision.contactCount > 0 ? collision.GetContact(0).point : _body.position;
            foreach (IProjectileBehavior behavior in _behaviors)
            {
                if (behavior.OnImpact(this, point, collision.collider)) return;
            }
            Explode(point);
        }

        // Rakip baloncuk kubbesine giren mermi kenarda zararsızca yutulur
        void OnTriggerEnter2D(Collider2D other)
        {
            if (_exploded || _data == null) return;
            var dome = other.GetComponent<ShieldDome>();
            if (dome == null || !dome.IsUp || dome.Team == Team) return;
            foreach (IProjectileBehavior behavior in _behaviors)
            {
                if (behavior is IDomeAware aware && aware.OnDome(this, dome)) return;
            }

            dome.Absorb(Damage);
            End(ProjectileOutcome.Absorbed, _body.position);
        }

        /// <summary>Verilen noktada patlar (krater ve hasar) ve uçuşu bitirir.</summary>
        public void Explode(Vector2 point, float radiusScale = 1f, float damageScale = 1f)
        {
            if (_exploded) return;
            if (_battlefield != null) _battlefield.Explode(point, _data.craterRadius * radiusScale, Damage * damageScale);
            End(ProjectileOutcome.Exploded, point);
        }

        /// <summary>Uçuşu patlatmadan bitirir; Finished bir kez tetiklenir.</summary>
        public void End(ProjectileOutcome outcome, Vector2 point)
        {
            if (_exploded) return;
            _exploded = true;
            Finished?.Invoke(this, outcome, point);
            Finished = null;
            Destroy(gameObject);
        }

        /// <summary>Savuşturulabilir mi: verisi izin veriyor, hâlâ uçuyor ve serbest (delmiyor, şişmiyor).</summary>
        public bool CanBeParried => !_exploded && _data != null && _data.parryable && _body.bodyType == RigidbodyType2D.Dynamic;

        /// <summary>Herhangi bir mermi savuşturulunca tetiklenir.</summary>
        public static event System.Action<Projectile, Team> AnyDeflected;

        /// <summary>
        /// Savuşturma: mermi yeni sahibine geçer ve verilen hızla geri savrulur. Asıl atıcı uçuşu
        /// "savuşturuldu" diye kapanmış sayar (rakip yapay zeka bundan yanlış ders çıkarmasın).
        /// </summary>
        public void Deflect(Vector2 velocity, Team newOwner, float damageScale = 1f)
        {
            if (_exploded) return;
            Finished?.Invoke(this, ProjectileOutcome.Parried, _body.position);
            Finished = null;
            Team = newOwner;
            DamageMultiplier *= damageScale;
            _age = 0f;
            _body.linearVelocity = velocity;
            FaceVelocity();
            AnyDeflected?.Invoke(this, newOwner);
        }

        /// <summary>Uçuşun sonucunu bekleyenleri başka bir mermiye devreder (ayrılan füzenin orta parçası).</summary>
        public void HandOver(Projectile other)
        {
            if (other == null) return;
            other.Finished += Finished;
            Finished = null;
        }

        // Merminin burnu uçuş yönüne baksın
        void FaceVelocity()
        {
            Vector2 v = _body.linearVelocity;
            if (v.sqrMagnitude < 0.01f) return;
            _body.SetRotation(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        }
    }
}
