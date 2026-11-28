using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>Suda süzülme: parça yavaşça aşağı yukarı iner çıkar ve hafifçe yalpalar (yüzen yapılar için).</summary>
    public sealed class IdleBob : MonoBehaviour
    {
        [SerializeField, Min(0f)] float height = 0.08f;
        [SerializeField, Min(0.1f)] float period = 3.2f;
        [SerializeField, Min(0f)] float tilt = 4f;

        Vector3 _base;
        Quaternion _baseRotation;
        float _phase;

        void Awake()
        {
            _base = transform.localPosition;
            _baseRotation = transform.localRotation;
            _phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float t = Time.time * Mathf.PI * 2f / period + _phase;
            transform.localPosition = _base + Vector3.up * (Mathf.Sin(t) * height);
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f + 1f) * tilt);
        }
    }
}
