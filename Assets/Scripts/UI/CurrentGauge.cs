using CannonDeepSea.EnvironmentSystem;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Akıntı göstergesi (arayüz): "AKINTI" başlığı, akıntının aktığı yönü gösteren büyük ok,
    /// beş çubukla şiddet ve "Sağa · Güçlü" gibi bir yazı. Akıntı yön değiştirirken ok yumuşakça döner,
    /// değişimden hemen önce gösterge yanıp sönerek uyarır.
    /// </summary>
    public sealed class CurrentGauge : MonoBehaviour
    {
        [SerializeField] WaterCurrent current;
        [SerializeField] RectTransform arrow;
        [SerializeField] Image arrowImage;
        [SerializeField] Image[] bars = new Image[5];
        [SerializeField] Text label;
        [SerializeField] Color calm = new Color(0.75f, 0.88f, 0.92f, 0.8f);
        [SerializeField] Color strong = new Color(0.4f, 1f, 0.88f, 1f);
        [SerializeField] Color off = new Color(1f, 1f, 1f, 0.15f);

        float _angle;
        float _last;
        float _flash;

        void Start()
        {
            if (current == null) current = FindAnyObjectByType<WaterCurrent>();
            if (current != null) _last = current.Strength;
        }

        void Update()
        {
            if (current == null) return;
            float s = current.Strength;
            float t = Mathf.Clamp01(Mathf.Abs(s) / Mathf.Max(0.01f, current.MaxStrength));
            if (Mathf.Sign(s) != Mathf.Sign(_last) && Mathf.Abs(s - _last) > 0.2f) _flash = 1f;
            _last = s;

            // Ok: sağa akıyorsa 0°, sola 180°; durgun suda yarı saydam, hafifçe salınır
            float target = s >= 0f ? 0f : 180f;
            _angle = Mathf.LerpAngle(_angle, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
            float sway = Mathf.Sin(Time.unscaledTime * (1.2f + t * 1.5f)) * 2f;
            if (arrow != null)
            {
                arrow.localRotation = Quaternion.Euler(0f, 0f, _angle + sway);
                arrow.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.05f, t) * (1f + _flash * 0.1f);
            }
            Color c = Color.Lerp(calm, strong, t);
            if (_flash > 0f) c = Color.Lerp(c, Color.white, _flash * 0.5f);
            if (arrowImage != null) arrowImage.color = t < 0.08f ? new Color(c.r, c.g, c.b, 0.35f) : c;

            int lit = Mathf.CeilToInt(t * bars.Length - 0.01f);
            for (int i = 0; i < bars.Length; i++)
                if (bars[i] != null) bars[i].color = i < lit ? c : off;

            if (label != null)
            {
                string power = t < 0.08f ? "Durgun" : t < 0.4f ? "Hafif" : t < 0.75f ? "Orta" : "Güçlü";
                label.text = t < 0.08f ? power : (s > 0f ? "Sağa · " : "Sola · ") + power;
            }
            _flash = Mathf.Max(0f, _flash - Time.unscaledDeltaTime * 1.5f);
        }
    }
}
