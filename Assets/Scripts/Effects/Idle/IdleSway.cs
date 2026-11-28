using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Boşta salınım: yosun ve bayrak gibi parçalar pivotlarının etrafında yavaşça sallanır.
    /// Her örnek farklı evreden başlar; hepsi aynı anda sallanıp yapay görünmesin.
    /// </summary>
    public sealed class IdleSway : MonoBehaviour
    {
        [Tooltip("En büyük dönme açısı (derece).")]
        [SerializeField] float angle = 6f;

        [Tooltip("Bir salınımın süresi (sn).")]
        [SerializeField, Min(0.1f)] float period = 2.6f;

        [Tooltip("Bayrak dalgalanması: yatayda esneme oranı (0: yok).")]
        [SerializeField, Range(0f, 0.5f)] float stretch;

        Quaternion _baseRotation;
        Vector3 _baseScale;
        float _phase;

        void Awake()
        {
            _baseRotation = transform.localRotation;
            _baseScale = transform.localScale;
            _phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float t = Time.time * Mathf.PI * 2f / period + _phase;
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t) * angle);
            if (stretch > 0f)
                transform.localScale = new Vector3(_baseScale.x * (1f + Mathf.Sin(t * 2f) * stretch), _baseScale.y, _baseScale.z);
        }
    }
}
