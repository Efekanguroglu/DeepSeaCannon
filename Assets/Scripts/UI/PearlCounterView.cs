using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Sol üstteki inci sayacı. İnci değişince sayı kısa bir an büyüyüp parlar.
    /// </summary>
    public sealed class PearlCounterView : MonoBehaviour
    {
        [SerializeField] TeamWallet wallet;
        [SerializeField] Team team = Team.Left;
        [SerializeField] Text label;
        [SerializeField] Transform pulseTarget;

        float _pulse;

        void Start()
        {
            if (wallet == null) return;
            wallet.Changed += OnChanged;
            Show(wallet.Get(team));
        }

        void OnDestroy()
        {
            if (wallet != null) wallet.Changed -= OnChanged;
        }

        void Update()
        {
            _pulse = Mathf.Max(0f, _pulse - Time.unscaledDeltaTime * 4f);
            if (pulseTarget != null) pulseTarget.localScale = Vector3.one * (1f + _pulse * 0.15f);
        }

        void OnChanged(Team changedTeam, int amount)
        {
            if (changedTeam != team) return;
            Show(amount);
            _pulse = 1f;
        }

        void Show(int amount)
        {
            if (label != null) label.text = amount.ToString();
        }
    }
}
