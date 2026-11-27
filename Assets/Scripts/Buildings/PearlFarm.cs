using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Belirli aralıklarla takımına inci üretir. İstiridye görseli varsa üretim yaklaştıkça
    /// üst kabuk aralanır, inci çıkınca parlayıp büyür.
    /// Kale de bunu daha yavaş bir hızla kullanır.
    /// </summary>
    [RequireComponent(typeof(Building))]
    public sealed class PearlFarm : MonoBehaviour
    {
        [SerializeField, Min(1)] int pearlsPerCycle = 4;
        [SerializeField, Min(0.1f)] float cycleSeconds = 3f;

        [Header("Görsel (isteğe bağlı)")]
        [SerializeField] Transform topShell;
        [SerializeField] Transform pearl;
        [SerializeField] float openAngle = 35f;

        Building _building;
        TeamWallet _wallet;
        float _timer;
        float _pulse;
        Vector3 _pearlScale;

        void Awake()
        {
            _building = GetComponent<Building>();
            _wallet = FindAnyObjectByType<TeamWallet>();
            if (pearl != null) _pearlScale = pearl.localScale;
        }

        void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= cycleSeconds)
            {
                _timer -= cycleSeconds;
                if (_wallet != null) _wallet.Add(_building.Team, pearlsPerCycle);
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
