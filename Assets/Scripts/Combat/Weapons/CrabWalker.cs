using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Yengeç Mayını: sırtında patlayıcıyla zemin üzerinde en yakın düşman kulesine yürür, varınca patlar.
    /// Hasarı azdır ama kulelerin dibine kadar gider. Yakınında bir patlama olursa yengeç ölür (karşı koyma şansı).
    /// Uzun süre hedefe varamazsa olduğu yerde patlar.
    /// </summary>
    public sealed class CrabWalker : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float speed = 1.3f;
        [SerializeField, Min(1f)] float lifetime = 18f;
        [Tooltip("Hedef yapının kenarına bu kadar yaklaşınca patlar (birim).")]
        [SerializeField, Min(0.05f)] float triggerDistance = 0.35f;
        [Tooltip("Bu kadar yakınında patlama olursa yengeç ölür (birim).")]
        [SerializeField, Min(0f)] float fragility = 0.8f;
        [Tooltip("Yürürken sallanan ve yöne dönen görsel.")]
        [SerializeField] Transform body;

        Team _team;
        float _damage;
        float _radius = 0.5f;
        float _age;
        bool _dead;
        Battlefield _battlefield;
        DestructibleTerrain _terrain;
        Vector3 _bodyScale = Vector3.one;

        public Team Team => _team;

        public void Init(Team team, float damage, float radius, Battlefield battlefield)
        {
            _team = team;
            _damage = damage;
            _radius = radius;
            _battlefield = battlefield != null ? battlefield : FindAnyObjectByType<Battlefield>();
            _terrain = _battlefield != null ? _battlefield.Terrain : FindAnyObjectByType<DestructibleTerrain>();
            if (_battlefield != null) _battlefield.Exploded += OnExploded;
            if (body != null) _bodyScale = body.localScale;
            Snap();
        }

        void OnDestroy()
        {
            if (_battlefield != null) _battlefield.Exploded -= OnExploded;
        }

        void Update()
        {
            if (_dead) return;
            _age += Time.deltaTime;

            Vector3 p = transform.position;
            Building target = FindTarget(p.x);
            if (target != null)
            {
                float dx = target.Center.x - p.x;
                if (Mathf.Abs(dx) <= target.Size.x * 0.5f + triggerDistance)
                {
                    Blow();
                    return;
                }
                float dir = Mathf.Sign(dx);
                p.x += dir * speed * Time.deltaTime;
                if (body != null) body.localScale = new Vector3(Mathf.Abs(_bodyScale.x) * dir, _bodyScale.y, _bodyScale.z);
            }
            transform.position = p;
            Snap();

            if (body != null) body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_age * 18f) * 6f);
            if (_age >= lifetime) Blow();
        }

        // Önce en yakın düşman kulesi, yoksa en yakın düşman yapısı (yatay uzaklığa göre)
        Building FindTarget(float x)
        {
            Building best = null;
            float bestDistance = float.MaxValue;
            foreach (ProjectileLauncher launcher in ProjectileLauncher.All)
            {
                if (launcher == null || launcher.Team == _team) continue;
                Building building = launcher.GetComponentInParent<Building>();
                if (building == null) continue;
                float d = Mathf.Abs(building.Center.x - x);
                if (d < bestDistance) { bestDistance = d; best = building; }
            }
            if (best != null) return best;
            foreach (Building building in Building.All)
            {
                if (building == null || building.Team == _team) continue;
                float d = Mathf.Abs(building.Center.x - x);
                if (d < bestDistance) { bestDistance = d; best = building; }
            }
            return best;
        }

        void Snap()
        {
            if (_terrain != null && _terrain.TryGetSurfaceY(transform.position.x, out float y))
                transform.position = new Vector3(transform.position.x, y, 0f);
        }

        void OnExploded(Explosion explosion)
        {
            if (_dead) return;
            if (Vector2.Distance(explosion.Point, transform.position) <= explosion.Radius + fragility) Pop();
        }

        void Blow()
        {
            _dead = true;
            if (_battlefield != null)
            {
                _battlefield.Exploded -= OnExploded;
                _battlefield.Explode((Vector2)transform.position + Vector2.up * 0.15f, _radius, _damage);
            }
            Destroy(gameObject);
        }

        // Vurulan yengeç zararsızca dağılır
        void Pop()
        {
            _dead = true;
            if (_battlefield != null)
            {
                _battlefield.Exploded -= OnExploded;
                _battlefield.Explode((Vector2)transform.position + Vector2.up * 0.1f, 0.2f, 0f);
            }
            Destroy(gameObject);
        }
    }
}
