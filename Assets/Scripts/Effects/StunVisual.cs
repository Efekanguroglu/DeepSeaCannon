using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Şok görüntüsü: hedefin üstünde titreyen, yer değiştiren mavi şimşekler. Süre bitince kendini siler.
    /// Denizanası silahı yapıları, gezen denizanaları denizaltıları şoklayınca kullanılır.
    /// </summary>
    public sealed class StunVisual : MonoBehaviour
    {
        [SerializeField] SpriteRenderer[] arcs;
        [SerializeField, Min(0.02f)] float flickerInterval = 0.06f;

        Transform _target;
        Vector3 _offset;
        float _left;
        float _flicker;
        float _size = 1f;

        /// <summary>Hedefe şok görüntüsü takar (aynı hedefte varsa süresini uzatır).</summary>
        public static StunVisual Attach(StunVisual prefab, Transform target, Vector3 offset, float size, float seconds)
        {
            if (prefab == null || target == null) return null;
            foreach (StunVisual existing in target.GetComponentsInChildren<StunVisual>())
            {
                existing._left = Mathf.Max(existing._left, seconds);
                return existing;
            }
            StunVisual v = Instantiate(prefab, target);
            v._target = target;
            v._offset = offset;
            v._size = size;
            v._left = seconds;
            v.transform.localPosition = offset;
            return v;
        }

        void Update()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f || _target == null)
            {
                Destroy(gameObject);
                return;
            }

            transform.rotation = Quaternion.identity;
            _flicker -= Time.deltaTime;
            if (_flicker > 0f) return;
            _flicker = flickerInterval;

            float fade = Mathf.Clamp01(_left / 0.4f);
            for (int i = 0; i < arcs.Length; i++)
            {
                SpriteRenderer arc = arcs[i];
                if (arc == null) continue;
                bool on = Random.value < 0.75f;
                arc.enabled = on;
                if (!on) continue;
                arc.transform.localPosition = (Vector3)(Random.insideUnitCircle * 0.25f * _size);
                arc.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                float s = _size * Random.Range(0.7f, 1.1f);
                arc.transform.localScale = new Vector3(Random.value < 0.5f ? -s : s, s, 1f);
                Color c = arc.color;
                c.a = Random.Range(0.6f, 1f) * fade;
                arc.color = c;
            }
        }
    }
}
