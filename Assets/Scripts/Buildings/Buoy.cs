using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Şamandıra: zincirini erişimindeki en yakın boş inci taşına bağlar ve onu kırdıkça inci üretir.
    /// Kopan her inci, zincir boyunca taştan şamandıraya akan bir ışık olarak görünür ve vardığında takıma geçer.
    /// Taş bitince zinciri çözer ve sıradakini arar; erişiminde taş kalmadıysa bekler.
    /// </summary>
    [RequireComponent(typeof(Building))]
    public sealed class Buoy : MonoBehaviour, IPearlProducer, IUpgradeHandler
    {
        Building _stunSource;
        bool Stunned => (_stunSource != null ? _stunSource : (_stunSource = GetComponentInParent<Building>())) != null && _stunSource.IsStunned;

        [SerializeField, Min(0.1f)] float pearlsPerCycle = 3f;
        [SerializeField, Min(0.1f)] float cycleSeconds = 2.5f;
        [Tooltip("Her yükseltme seviyesinin kırma hızına eklediği oran.")]
        [SerializeField, Min(0f)] float bonusPerLevel = 0.4f;
        [Tooltip("Taşa erişim (birim). 0 ise yapı tanımındaki değer kullanılır.")]
        [SerializeField, Min(0f)] float reach;

        [Header("Görsel")]
        [Tooltip("Zincirin şamandıradaki ucu.")]
        [SerializeField] Transform anchor;
        [SerializeField] LineRenderer chain;
        [Tooltip("Zincir boyunca taştan şamandıraya akan inci ışığı.")]
        [SerializeField] SpriteRenderer flow;
        [SerializeField, Min(0.05f)] float flowTime = 0.6f;
        [Tooltip("Taşa bağlıyken parlayan, boştayken sönükleşen ışık.")]
        [SerializeField] SpriteRenderer statusLight;

        Building _building;
        TeamWallet _wallet;
        OreStone _stone;
        Vector3 _stonePosition;
        float _timer;
        float _search;
        float _flowT = -1f;
        float _pending;
        int _level = 1;

        public event System.Action<int> PearlsProduced;

        public OreStone Stone => _stone;
        public float Reach => reach > 0f ? reach : (_building != null && _building.Definition != null && _building.Definition.stoneReach > 0f ? _building.Definition.stoneReach : 5f);
        Vector2 AnchorPoint => anchor != null ? (Vector2)anchor.position : (Vector2)transform.position;

        void Awake()
        {
            _building = GetComponent<Building>();
            _wallet = FindAnyObjectByType<TeamWallet>();
            if (flow != null) flow.enabled = false;
            if (chain != null) chain.enabled = false;
        }

        void OnDisable() => Detach();

        public void ApplyLevel(int level) => _level = Mathf.Max(1, level);

        void Update()
        {
            if (_stone == null || _stone.IsDepleted)
            {
                if (_stone != null || _search <= 0f) Attach();
                _search -= Time.deltaTime;
            }

            if (_stone != null)
            {
                _stonePosition = _stone.transform.position;
                if (!Stunned) _timer += Time.deltaTime * (1f + bonusPerLevel * (_level - 1));
                if (_timer >= cycleSeconds)
                {
                    _timer -= cycleSeconds;
                    _pending += _stone.Extract(pearlsPerCycle);
                    _flowT = 0f;
                }
            }

            UpdateFlow();
            UpdateChain();
            UpdateLight();
        }

        void Attach()
        {
            Detach();
            _search = 0.5f;
            OreStone stone = OreStone.FindFree(AnchorPoint, Reach, this);
            if (stone == null || !stone.TryClaim(this)) return;
            _stone = stone;
            _stonePosition = stone.transform.position;
            _timer = 0f;
        }

        void Detach()
        {
            if (_stone != null) _stone.Release(this);
            _stone = null;
        }

        void UpdateFlow()
        {
            if (_flowT < 0f) return;
            _flowT += Time.deltaTime / flowTime;
            if (flow != null)
            {
                flow.enabled = _flowT < 1f;
                float e = _flowT * _flowT * (3f - 2f * _flowT);
                flow.transform.position = Vector3.Lerp(_stonePosition, AnchorPoint, e);
                flow.transform.localScale = Vector3.one * (0.8f + 0.4f * Mathf.Sin(_flowT * Mathf.PI));
            }
            if (_flowT >= 1f)
            {
                _flowT = -1f;
                if (_pending > 0f)
                {
                    float gained = _wallet != null ? _wallet.AddIncome(_building.Team, _pending) : _pending;
                    _pending = 0f;
                    PearlsProduced?.Invoke(Mathf.Max(1, Mathf.RoundToInt(gained)));
                }
            }
        }

        void UpdateChain()
        {
            if (chain == null) return;
            bool show = _stone != null;
            chain.enabled = show;
            if (!show) return;
            chain.positionCount = 2;
            chain.SetPosition(0, AnchorPoint);
            chain.SetPosition(1, _stonePosition);
        }

        void UpdateLight()
        {
            if (statusLight == null) return;
            Color c = statusLight.color;
            c.a = _stone != null ? 0.85f + 0.15f * Mathf.Sin(Time.time * 4f) : 0.18f + 0.12f * Mathf.Sin(Time.time * 1.5f);
            statusLight.color = c;
        }
    }
}
