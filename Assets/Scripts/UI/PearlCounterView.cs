using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Sol üstteki inci sayacı. İnci değişince sayı zıplamaz, hızla sayarak yeni değere varar;
    /// simge de kısa bir an büyüyüp parlar.
    /// </summary>
    public sealed class PearlCounterView : MonoBehaviour
    {
        [SerializeField] TeamWallet wallet;
        [SerializeField] Team team = Team.Left;
        [SerializeField] Text label;
        [SerializeField] Transform pulseTarget;

        [Tooltip("Sayacın yeni değere varma süresi (sn).")]
        [SerializeField, Min(0.01f)] float countTime = 0.3f;

        float _pulse;
        float _displayed;
        int _target;
        float _speed;

        void Start()
        {
            if (wallet == null) return;
            wallet.Changed += OnChanged;
            _target = wallet.Get(team);
            _displayed = _target;
            Show();
        }

        void OnDestroy()
        {
            if (wallet != null) wallet.Changed -= OnChanged;
        }

        void Update()
        {
            _pulse = Mathf.Max(0f, _pulse - Time.unscaledDeltaTime * 4f);
            if (pulseTarget != null) pulseTarget.localScale = Vector3.one * (1f + _pulse * 0.15f);

            if (!Mathf.Approximately(_displayed, _target))
            {
                _displayed = Mathf.MoveTowards(_displayed, _target, _speed * Time.unscaledDeltaTime);
                Show();
            }
        }

        void OnChanged(Team changedTeam, int amount)
        {
            if (changedTeam != team) return;
            _target = amount;
            _speed = Mathf.Max(10f, Mathf.Abs(_target - _displayed) / countTime);
            _pulse = 1f;
        }

        void Show()
        {
            if (label != null) label.text = Mathf.RoundToInt(_displayed).ToString();
        }
    }
}
