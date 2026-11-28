using System.Collections.Generic;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Vurulan yapı bir an beyaz parlar ve sarsılır. Yalnızca görsel parçalar oynar;
    /// fizik gövdesi yerinden kıpırdamaz, can çubuğu ve kubbe etkilenmez.
    /// </summary>
    public sealed class HitFlash : MonoBehaviour
    {
        [Tooltip("Parlayıp sarsılacak görsel kökler (ör. Görsel, Namlu Pivot, Bayrak).")]
        [SerializeField] Transform[] visuals;

        [SerializeField] Color flashColor = Color.white;
        [SerializeField, Min(0.01f)] float flashTime = 0.12f;

        [Tooltip("En sert vuruşta görselin kayması (birim).")]
        [SerializeField, Min(0f)] float shakeAmplitude = 0.08f;
        [SerializeField, Min(0.01f)] float shakeTime = 0.25f;

        [Tooltip("Bu kadar hasar en sert sarsıntıyı verir.")]
        [SerializeField, Min(1f)] float heavyDamage = 30f;

        readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        readonly List<Color> _baseColors = new List<Color>();
        Vector3[] _basePositions;
        Health _health;
        float _flash;
        float _shake;
        float _strength;

        /// <summary>Parlamanın kalan payı (1 → 0); test için.</summary>
        public float Flash01 => _flash;

        void Awake()
        {
            _health = GetComponentInParent<Health>();
            if (visuals == null) visuals = new Transform[0];

            _basePositions = new Vector3[visuals.Length];
            var found = new List<SpriteRenderer>();
            for (int i = 0; i < visuals.Length; i++)
            {
                if (visuals[i] == null) continue;
                _basePositions[i] = visuals[i].localPosition;
                visuals[i].GetComponentsInChildren(true, found);
                foreach (SpriteRenderer r in found)
                {
                    if (_renderers.Contains(r)) continue;
                    _renderers.Add(r);
                    _baseColors.Add(r.color);
                }
            }
        }

        void OnEnable()
        {
            if (_health != null) _health.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            if (_health != null) _health.Damaged -= OnDamaged;
        }

void OnDamaged(Health health, float amount)
        {
            if (amount <= 0f) return;

            // Renkleri vuruş anında kaydet: takım rengi gibi sonradan verilen renkler de korunur
            if (_flash <= 0f)
            {
                for (int i = 0; i < _renderers.Count; i++)
                {
                    if (_renderers[i] != null) _baseColors[i] = _renderers[i].color;
                }
            }

            _flash = 1f;
            _shake = 1f;
            _strength = Mathf.Clamp(amount / heavyDamage, 0.35f, 1f);
        }

        void LateUpdate()
        {
            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - Time.deltaTime / flashTime);
                float f = _flash * _flash;
                for (int i = 0; i < _renderers.Count; i++)
                {
                    if (_renderers[i] == null) continue;
                    Color c = Color.Lerp(_baseColors[i], flashColor, f);
                    c.a = _baseColors[i].a; // saydam parçalar (ışık, parıltı) saydam kalsın
                    _renderers[i].color = c;
                }
            }

            if (_shake > 0f)
            {
                _shake = Mathf.Max(0f, _shake - Time.deltaTime / shakeTime);
                float amplitude = shakeAmplitude * _strength * _shake * _shake;
                for (int i = 0; i < visuals.Length; i++)
                {
                    if (visuals[i] == null) continue;
                    Vector3 offset = new Vector3(
                        Mathf.Sin(Time.time * 71f + i * 1.7f),
                        Mathf.Cos(Time.time * 57f + i * 2.3f),
                        0f) * amplitude;
                    visuals[i].localPosition = _basePositions[i] + offset;
                }
            }
        }
    }
}
