using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Pervane: kanatlar dönüyormuş gibi görünür (yandan bakınca boyu değişir).
    /// Denizaltı hızlandıkça daha hızlı döner.
    /// </summary>
    public sealed class PropellerSpin : MonoBehaviour
    {
        [SerializeField] Rigidbody2D body;

        [Tooltip("Dururken saniyedeki tur.")]
        [SerializeField, Min(0f)] float idleTurns = 1.5f;

        [Tooltip("Her birim/sn hız için eklenen tur.")]
        [SerializeField, Min(0f)] float turnsPerSpeed = 1.6f;

        Vector3 _baseScale;
        float _phase;

        void Awake()
        {
            _baseScale = transform.localScale;
            if (body == null) body = GetComponentInParent<Rigidbody2D>();
        }

        void Update()
        {
            float turns = idleTurns + (body != null ? body.linearVelocity.magnitude * turnsPerSpeed : 0f);
            _phase += turns * Mathf.PI * 2f * Time.deltaTime;
            float s = Mathf.Cos(_phase);
            float y = Mathf.Sign(s) * Mathf.Max(0.18f, Mathf.Abs(s));
            transform.localScale = new Vector3(_baseScale.x, _baseScale.y * y, _baseScale.z);
        }
    }
}
