using UnityEngine;

namespace CannonDeepSea.EnvironmentSystem
{
    /// <summary>
    /// Boyalı su arka planını akıntıya bağlar: fırça izleri akıntının yönünde ve hızında kayar.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class PaintedWaterBackground : MonoBehaviour
    {
        static readonly int FlowOffsetId = Shader.PropertyToID("_FlowOffset");

        [SerializeField] WaterCurrent current;

        [Tooltip("Akıntının her birimi için fırça izlerinin saniyedeki kayma hızı.")]
        [SerializeField] float flowSpeedPerStrength = 0.35f;

        [Tooltip("Akıntı hiç yokken bile suyun hafifçe kayması.")]
        [SerializeField] float idleDrift = 0.05f;

        Renderer _renderer;
        MaterialPropertyBlock _block;
        float _offset;
        float _smoothedStrength;

// OnEnable: kod yeniden yüklendiğinde (oyun açıkken derleme) de tekrar çalışır; Awake çalışmaz
        void OnEnable()
        {
            _renderer = GetComponent<Renderer>();
            if (_block == null) _block = new MaterialPropertyBlock();
        }

        void Update()
        {
            float target = current != null ? current.Strength : 0f;
            // Akıntı aniden değişse de su yumuşakça yön değiştirsin
            _smoothedStrength = Mathf.Lerp(_smoothedStrength, target, 1f - Mathf.Exp(-Time.deltaTime * 1.5f));
            _offset += (_smoothedStrength * flowSpeedPerStrength + idleDrift) * Time.deltaTime;

            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(FlowOffsetId, _offset);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
