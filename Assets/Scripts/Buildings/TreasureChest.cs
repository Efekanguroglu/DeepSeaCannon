using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Hazine Sandığı: durdukça takımın bütün inci geliri artar (çiftlik, kale, şamandıra).
    /// Birden çok sandığın etkisi toplanır ama cüzdandaki üst sınırı geçemez; yıkılınca etkisi kalkar.
    /// Kapak yavaşça aralanıp kapanır, içinden sıcak bir ışık sızar.
    /// </summary>
    [RequireComponent(typeof(Building))]
    public sealed class TreasureChest : MonoBehaviour, IUpgradeHandler
    {
        [Tooltip("Takımın gelirine eklenen oran (0.25 = %25).")]
        [SerializeField, Min(0f)] float bonus = 0.25f;
        [Tooltip("Her yükseltme seviyesinin ekstra oranı.")]
        [SerializeField, Min(0f)] float bonusPerLevel = 0.1f;

        [Header("Görsel")]
        [Tooltip("Menteşeden dönen kapak.")]
        [SerializeField] Transform lid;
        [SerializeField] float openAngle = 24f;
        [SerializeField, Min(0.5f)] float breathPeriod = 3.4f;
        [SerializeField] SpriteRenderer glow;

        Building _building;
        TeamWallet _wallet;
        float _applied;
        int _level = 1;
        float _phase;
        bool _started;

        public float CurrentBonus => bonus + bonusPerLevel * (_level - 1);

        void Awake()
        {
            _building = GetComponent<Building>();
            _wallet = FindAnyObjectByType<TeamWallet>();
            _phase = Random.value * 10f;
        }

        // Takım, kurulumdan (Initialize) sonra belli olur; bu yüzden Start'ta uygulanır
        void Start()
        {
            _started = true;
            Refresh();
        }

        void OnEnable()
        {
            if (_started) Refresh();
        }

        void OnDisable()
        {
            if (_wallet != null && _applied != 0f) _wallet.AddIncomeBonus(_building.Team, -_applied);
            _applied = 0f;
        }

        public void ApplyLevel(int level)
        {
            _level = Mathf.Max(1, level);
            Refresh();
        }

        void Refresh()
        {
            if (_wallet == null || !isActiveAndEnabled) return;
            float target = CurrentBonus;
            _wallet.AddIncomeBonus(_building.Team, target - _applied);
            _applied = target;
        }

        void Update()
        {
            float t = 0.5f + 0.5f * Mathf.Sin((Time.time + _phase) * Mathf.PI * 2f / breathPeriod);
            t *= t;
            if (lid != null) lid.localRotation = Quaternion.Euler(0f, 0f, openAngle * t);
            if (glow != null)
            {
                Color c = glow.color;
                c.a = 0.3f + 0.7f * t;
                glow.color = c;
            }
        }
    }
}
