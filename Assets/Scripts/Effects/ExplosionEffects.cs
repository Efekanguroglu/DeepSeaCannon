using System.Collections;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using UnityEngine;
using UnityEngine.Pool;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Savaş alanındaki her patlamaya görüntü ve kamera sarsıntısı ekler; yıkılan yapılar daha büyük patlar.
    /// Efektler havuzdan gelir. Kum ve is rengi o anki haritanın zemin malzemesinden okunur,
    /// böylece her biyomda patlama o biyomun renginde olur.
    /// </summary>
    public sealed class ExplosionEffects : MonoBehaviour
    {
        static readonly int SurfaceColorId = Shader.PropertyToID("_SurfaceColor");
        static readonly int MiddleColorId = Shader.PropertyToID("_MiddleColor");
        static readonly int ScorchColorId = Shader.PropertyToID("_ScorchColor");

        [SerializeField] Battlefield battlefield;
        [SerializeField] ExplosionVfx prefab;

        [Tooltip("Zemin; kum ve is rengi bunun malzemesinden alınır.")]
        [SerializeField] Renderer terrainRenderer;

        [Header("Sarsıntı")]
        [SerializeField, Range(0f, 1f)] float shakePerExplosion = 0.18f;
        [SerializeField, Range(0f, 1f)] float shakePerDestruction = 0.5f;

        [Tooltip("Yıkılan yapının patlama yarıçapı, yapı genişliğinin bu katı.")]
        [SerializeField, Min(0.1f)] float destructionScale = 0.9f;

        [Header("Yedek renkler (zemin malzemesi okunamazsa)")]
        [SerializeField] Color fallbackSandA = new Color(0.98f, 0.88f, 0.56f, 1f);
        [SerializeField] Color fallbackSandB = new Color(0.93f, 0.72f, 0.43f, 1f);
        [SerializeField] Color fallbackSmoke = new Color(0.45f, 0.38f, 0.62f, 1f);

        ObjectPool<ExplosionVfx> _pool;

        /// <summary>Havuzun şimdiye kadar yarattığı efekt sayısı (yeniden kullanılınca artmaz).</summary>
        public int CreatedCount => _pool != null ? _pool.CountAll : 0;
        public int ActiveCount => _pool != null ? _pool.CountActive : 0;

        void Awake()
        {
            if (battlefield == null) battlefield = GetComponent<Battlefield>();
            _pool = new ObjectPool<ExplosionVfx>(
                createFunc: () =>
                {
                    ExplosionVfx vfx = Instantiate(prefab, transform);
                    vfx.gameObject.SetActive(false);
                    return vfx;
                },
                actionOnGet: vfx => vfx.gameObject.SetActive(true),
                actionOnRelease: vfx => vfx.gameObject.SetActive(false),
                actionOnDestroy: vfx => Destroy(vfx.gameObject),
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 32);
        }

        void OnEnable()
        {
            if (battlefield != null) battlefield.Exploded += OnExploded;
            Building.AnyDestroyed += OnBuildingDestroyed;
        }

        void OnDisable()
        {
            if (battlefield != null) battlefield.Exploded -= OnExploded;
            Building.AnyDestroyed -= OnBuildingDestroyed;
        }

        void OnExploded(Explosion explosion)
        {
            Spawn(explosion.Point, explosion.Radius);
            CameraShake.Shake(shakePerExplosion * Mathf.Clamp(explosion.Radius / 0.8f, 0.5f, 2f));
        }

        void OnBuildingDestroyed(Building building)
        {
            Spawn(building.Center, Mathf.Max(0.6f, building.Size.x * destructionScale));
            CameraShake.Shake(shakePerDestruction);
        }

        /// <summary>Verilen noktada, verilen yarıçapta bir patlama görüntüsü oynatır.</summary>
        public void Spawn(Vector2 point, float radius)
        {
            if (prefab == null) return;

            ReadColors(out Color sandA, out Color sandB, out Color smoke);
            ExplosionVfx vfx = _pool.Get();
            vfx.Play(point, radius, sandA, sandB, smoke);
            StartCoroutine(ReleaseLater(vfx));
        }

        IEnumerator ReleaseLater(ExplosionVfx vfx)
        {
            yield return new WaitForSeconds(vfx.Duration);
            _pool.Release(vfx);
        }

        void ReadColors(out Color sandA, out Color sandB, out Color smoke)
        {
            Material material = terrainRenderer != null ? terrainRenderer.sharedMaterial : null;
            if (material != null && material.HasProperty(SurfaceColorId))
            {
                sandA = material.GetColor(SurfaceColorId);
                sandB = material.HasProperty(MiddleColorId) ? material.GetColor(MiddleColorId) : sandA;
                smoke = material.HasProperty(ScorchColorId) ? material.GetColor(ScorchColorId) : fallbackSmoke;
                return;
            }
            sandA = fallbackSandA;
            sandB = fallbackSandB;
            smoke = fallbackSmoke;
        }
    }
}
