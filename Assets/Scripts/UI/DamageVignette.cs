using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Ekran kenarlarında kırmızı kızarma: oyuncu hasar alınca parlar, hızla söner.
    /// Üst üste gelen vuruşlar birikir ama ekranı hiçbir zaman tamamen kapatmaz.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class DamageVignette : MonoBehaviour
    {
        [SerializeField] Color color = new Color(0.92f, 0.1f, 0.14f, 1f);

        [Tooltip("Sönme hızı: büyüdükçe kızarma daha çabuk kaybolur.")]
        [SerializeField, Min(0.1f)] float fadeRate = 5f;

        [Tooltip("Üst üste vuruşlarda en fazla bu kadar koyulaşır.")]
        [SerializeField, Range(0f, 1f)] float maxAlpha = 0.7f;

        Image _image;
        float _strength;

        /// <summary>Şu anki kızarma (0–1).</summary>
        public float Strength => _strength;

        void Awake()
        {
            _image = GetComponent<Image>();
            _image.raycastTarget = false;
            Apply();
        }

        /// <summary>Kızarmayı başlatır; strength 0–1.</summary>
        public void Flash(float strength)
        {
            _strength = Mathf.Min(maxAlpha, Mathf.Max(_strength, strength) + strength * 0.2f);
            Apply();
        }

        void Update()
        {
            if (_strength <= 0f) return;
            _strength *= Mathf.Exp(-fadeRate * Time.unscaledDeltaTime);
            if (_strength < 0.01f) _strength = 0f;
            Apply();
        }

        void Apply()
        {
            if (_image == null) return;
            Color c = color;
            c.a = _strength;
            _image.color = c;
            _image.enabled = _strength > 0f;
        }
    }
}
