using UnityEngine;

namespace CannonDeepSea.TerrainSystem
{
    /// <summary>
    /// Nesneyi bulunduğu x konumundaki en üst zemin yüzeyine oturtur.
    /// Harita değişince (zemin baştan kurulunca) kendiliğinden yeniden oturur.
    /// Rigidbody2D varsa fizik konumunu da günceller.
    /// </summary>
    public sealed class SnapToGround : MonoBehaviour
    {
        [SerializeField] DestructibleTerrain terrain;

        [Tooltip("Yüzeyin ne kadar üstünde dursun (birim).")]
        [SerializeField] float heightOffset = 0.45f;

        [Tooltip("Oyun başlarken zemine otursun mu? İnşa edilen yapılarda kapalı (zaten doğru yere konuyorlar).")]
        [SerializeField] bool snapOnStart = true;

        bool _subscribed;

        void OnEnable() => Subscribe();
        void OnDisable() => Unsubscribe();

        void Start()
        {
            if (snapOnStart) Snap();
        }

        /// <summary>Çalışma sırasında oluşturulan nesneler için zemini bağlar.</summary>
        public void SetTerrain(DestructibleTerrain value)
        {
            Unsubscribe();
            terrain = value;
            if (isActiveAndEnabled) Subscribe();
        }

        [ContextMenu("Zemine Oturt")]
        public void Snap()
        {
            if (terrain == null) return;
            if (!terrain.TryGetSurfaceY(transform.position.x, out float surfaceY)) return;

            var target = new Vector2(transform.position.x, surfaceY + heightOffset);
            var body = GetComponent<Rigidbody2D>();
            if (body != null && Application.isPlaying)
            {
                body.position = target;
                body.linearVelocity = Vector2.zero;
            }
            transform.position = new Vector3(target.x, target.y, transform.position.z);
        }

        void Subscribe()
        {
            if (terrain == null || _subscribed) return;
            terrain.Rebuilt += Snap;
            _subscribed = true;
        }

        void Unsubscribe()
        {
            if (terrain != null && _subscribed) terrain.Rebuilt -= Snap;
            _subscribed = false;
        }
    }
}
