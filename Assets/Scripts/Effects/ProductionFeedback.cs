using CannonDeepSea.Buildings;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Üretim anı: inci çıkınca kısa bir parıltı ve yukarı süzülüp sönen "+4" yazısı.
    /// Yazı tek bir nesnedir, her üretimde baştan oynatılır; yeni nesne yaratılmaz.
    /// </summary>
    public sealed class ProductionFeedback : MonoBehaviour
    {
        [SerializeField] ParticleSystem sparkle;
        [SerializeField, Min(0)] int sparkleCount = 8;
        [SerializeField] TextMesh label;

        [Tooltip("Yazının yükselme miktarı (birim).")]
        [SerializeField, Min(0f)] float rise = 0.7f;

        [Tooltip("Yazının görünme süresi (sn).")]
        [SerializeField, Min(0.1f)] float duration = 0.9f;

        IPearlProducer _producer;
        Vector3 _labelBase;
        Color _labelColor;
        float _t = -1f;

        void Awake()
        {
            _producer = GetComponent<IPearlProducer>();
            if (label != null)
            {
                _labelBase = label.transform.localPosition;
                _labelColor = label.color;
                label.gameObject.SetActive(false);
            }
        }

        void OnEnable() { if (_producer != null) _producer.PearlsProduced += OnProduced; }
        void OnDisable() { if (_producer != null) _producer.PearlsProduced -= OnProduced; }

        void OnProduced(int amount)
        {
            if (sparkle != null) sparkle.Emit(sparkleCount);
            if (label == null) return;
            label.text = "+" + amount;
            label.gameObject.SetActive(true);
            _t = 0f;
        }

        void Update()
        {
            if (_t < 0f || label == null) return;

            _t += Time.deltaTime / duration;
            float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(_t), 3f); // hızlı çık, yavaşla
            label.transform.localPosition = _labelBase + Vector3.up * rise * ease;
            label.transform.rotation = Quaternion.identity;

            Color c = _labelColor;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, _t));
            label.color = c;

            if (_t >= 1f)
            {
                label.gameObject.SetActive(false);
                _t = -1f;
            }
        }
    }
}
