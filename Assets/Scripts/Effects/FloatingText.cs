using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>Dünyada yükselip sönen kısa yazı ("+40", "İNCİ YAĞMURU!"). Kendi kendini siler.</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        TextMesh _text;
        float _time;
        float _life = 1.3f;
        Vector3 _start;
        Color _color;
        Vector3 _scale;

        static Font s_font;

        public static FloatingText Spawn(Vector3 position, string message, Color color, float size = 1f, float life = 1.3f)
        {
            if (s_font == null) s_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Uçan Yazı");
            go.transform.position = position;
            var text = go.AddComponent<TextMesh>();
            text.font = s_font;
            text.text = message;
            text.color = color;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 64;
            text.characterSize = 0.05f * size;
            text.fontStyle = FontStyle.Bold;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = s_font.material;
            renderer.sortingOrder = 28;
            var floating = go.AddComponent<FloatingText>();
            floating._text = text;
            floating._start = position;
            floating._color = color;
            floating._life = life;
            floating._scale = go.transform.localScale;
            return floating;
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            float t = _time / _life;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            transform.position = _start + Vector3.up * (0.9f * (1f - (1f - t) * (1f - t)));
            float pop = 1f + Mathf.Max(0f, 0.25f - t) * 2f;
            transform.localScale = _scale * pop;
            Color c = _color;
            c.a = 1f - t * t;
            _text.color = c;
        }
    }
}
