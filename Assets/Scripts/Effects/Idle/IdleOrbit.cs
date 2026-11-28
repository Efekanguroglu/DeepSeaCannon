using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Alt nesneleri bir elips üzerinde döndürür (kubbenin çevresindeki kabarcıklar).
    /// Önden geçerken öne, arkadan geçerken arkaya çizilir ve biraz küçülür; derinlik hissi verir.
    /// </summary>
    public sealed class IdleOrbit : MonoBehaviour
    {
        [SerializeField] Vector2 radii = new Vector2(0.45f, 0.12f);
        [SerializeField, Min(0.1f)] float period = 3f;
        [SerializeField] int frontOrder = 9;
        [SerializeField] int backOrder = 4;

        Transform[] _items;
        SpriteRenderer[] _renderers;

        void Awake()
        {
            int n = transform.childCount;
            _items = new Transform[n];
            _renderers = new SpriteRenderer[n];
            for (int i = 0; i < n; i++)
            {
                _items[i] = transform.GetChild(i);
                _renderers[i] = _items[i].GetComponent<SpriteRenderer>();
            }
        }

        void Update()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                float a = Time.time * Mathf.PI * 2f / period + i * Mathf.PI * 2f / _items.Length;
                float sin = Mathf.Sin(a);
                _items[i].localPosition = new Vector3(Mathf.Cos(a) * radii.x, sin * radii.y, 0f);
                _items[i].localScale = Vector3.one * (0.85f - 0.15f * sin);
                if (_renderers[i] != null) _renderers[i].sortingOrder = sin < 0f ? frontOrder : backOrder;
            }
        }
    }
}
