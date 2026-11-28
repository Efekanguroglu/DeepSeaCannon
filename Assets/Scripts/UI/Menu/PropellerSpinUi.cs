using UnityEngine;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>Arayüzdeki denizaltı pervanesi: yandan bakınca dönüyormuş gibi enine daralıp genişler.</summary>
    public sealed class PropellerSpinUi : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float speed = 14f;
        Vector3 _scale;

        void Awake() => _scale = transform.localScale;

        void Update()
        {
            float s = Mathf.Abs(Mathf.Sin(Time.unscaledTime * speed));
            transform.localScale = new Vector3(_scale.x, _scale.y * Mathf.Lerp(0.25f, 1f, s), _scale.z);
        }
    }
}
