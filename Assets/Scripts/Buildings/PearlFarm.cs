using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Belirli aralıklarla takımına inci üretir. İstiridye görseli varsa üretim yaklaştıkça
    /// üst kabuk aralanır, inci çıkınca parlayıp büyür. Kale de bunu daha yavaş bir hızla kullanır.
    /// Her yükseltme seviyesi üretimi artırır; Hazine Sandığı takımın gelir çarpanını büyütür.
    /// </summary>
    [RequireComponent(typeof(Building))]
    public sealed class PearlFarm : MonoBehaviour, IPearlProducer, IUpgradeHandler
    {
        Building _stunSource;
        bool Stunned => (_stunSource != null ? _stunSource : (_stunSource = GetComponentInParent<Building>())) != null && _stunSource.IsStunned;

        [SerializeField, Min(1)] int pearlsPerCycle = 4;
        [SerializeField, Min(0.1f)] float cycleSeconds = 3f;
        [Tooltip("Her yükseltme seviyesinin üretime eklediği oran (0.5 = %50).")]
        [SerializeField, Min(0f)] float bonusPerLevel = 0.5f;

        [Header("Görsel (isteğe bağlı)")]
        [SerializeField] Transform topShell;
        [SerializeField] Transform pearl;
        [SerializeField] float openAngle = 35f;

        Building _building;
        TeamWallet _wallet;
        float _timer;
        float _pulse;
        int _level = 1;
        Vector3 _pearlScale;

        /// <summary>Her üretimde: çiftlik ve takıma geçen inci (yuvarlanmış).</summary>
        public event System.Action<PearlFarm, int> Produced;
        public event System.Action<int> PearlsProduced;

        /// <summary>Bir turda üretilen inci (gelir çarpanından önce).</summary>
        public float PearlsPerCycle => pearlsPerCycle * (1f + bonusPerLevel * (_level - 1));
        public float CycleSeconds => cycleSeconds;

        void Awake()
        {
            _building = GetComponent<Building>();
            _wallet = FindAnyObjectByType<TeamWallet>();
            if (pearl != null) _pearlScale = pearl.localScale;
        }

        public void ApplyLevel(int level) => _level = Mathf.Max(1, level);

        void Update()
        {
            if (!Stunned) _timer += Time.deltaTime;
            if (_timer >= cycleSeconds)
            {
                _timer -= cycleSeconds;
                float gained = _wallet != null ? _wallet.AddIncome(_building.Team, PearlsPerCycle) : PearlsPerCycle;
                int shown = Mathf.Max(1, Mathf.RoundToInt(gained));
                Produced?.Invoke(this, shown);
                PearlsProduced?.Invoke(shown);
                _pulse = 1f;
            }

            _pulse = Mathf.Max(0f, _pulse - Time.deltaTime * 3f);
            float t = _timer / cycleSeconds;

            if (topShell != null)
                topShell.localRotation = Quaternion.Euler(0f, 0f, openAngle * (t * t * t + _pulse));

            if (pearl != null)
                pearl.localScale = _pearlScale * (0.6f + 0.4f * t + 0.5f * _pulse);
        }
    }
}
