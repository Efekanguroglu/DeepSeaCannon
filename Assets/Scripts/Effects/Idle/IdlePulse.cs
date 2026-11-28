using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Boşta nabız: ışıklar ve çekirdekler yavaşça büyüyüp küçülür, parlaklıkları dalgalanır.
    /// Keskinlik artınca yumuşak nabız, yanıp sönen bir fenere dönüşür.
    /// </summary>
    public sealed class IdlePulse : MonoBehaviour
    {
        [SerializeField] SpriteRenderer target;

        [Tooltip("Ölçek dalgalanması (0.05 = %5).")]
        [SerializeField, Range(0f, 0.5f)] float scale = 0.04f;

        [Tooltip("Saydamlık aralığı: en az / en çok. Eşitse saydamlık değişmez.")]
        [SerializeField] Vector2 alpha = new Vector2(1f, 1f);

        [Tooltip("Bir nabzın süresi (sn).")]
        [SerializeField, Min(0.1f)] float period = 2f;

        [Tooltip("1: yumuşak nabız; büyüdükçe kısa ve keskin yanıp sönme.")]
        [SerializeField, Range(1f, 8f)] float sharpness = 1f;

        Vector3 _baseScale;
        float _phase;

        void Awake()
        {
            if (target == null) target = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
            _phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float s = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / period + _phase);
            s = Mathf.Pow(s, sharpness);
            transform.localScale = _baseScale * (1f + scale * (s * 2f - 1f));

            if (target != null && !Mathf.Approximately(alpha.x, alpha.y))
            {
                Color c = target.color;
                c.a = Mathf.Lerp(alpha.x, alpha.y, s);
                target.color = c;
            }
        }
    }
}
