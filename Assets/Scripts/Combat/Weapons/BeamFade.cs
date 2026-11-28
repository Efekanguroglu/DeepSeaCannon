using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>Çizgi efektini inceltip söndürür, sonra siler.</summary>
    public sealed class BeamFade : MonoBehaviour
    {
        LineRenderer _line;
        float _time = 0.4f;
        float _t;
        float _width;
        Color _start;
        Color _end;

        public void Begin(float time)
        {
            _line = GetComponent<LineRenderer>();
            _time = Mathf.Max(0.05f, time);
            _width = _line.widthMultiplier;
            _start = _line.startColor;
            _end = _line.endColor;
        }

        void Update()
        {
            if (_line == null) { Destroy(gameObject); return; }
            _t += Time.deltaTime / _time;
            float k = 1f - _t;
            _line.widthMultiplier = _width * (0.4f + 0.6f * k);
            _line.startColor = new Color(_start.r, _start.g, _start.b, _start.a * k);
            _line.endColor = new Color(_end.r, _end.g, _end.b, _end.a * k);
            if (_t >= 1f) Destroy(gameObject);
        }
    }
}
