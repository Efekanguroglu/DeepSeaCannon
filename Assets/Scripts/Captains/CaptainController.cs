using System;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using CannonDeepSea.Effects;
using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using CannonDeepSea.Submarine;
using UnityEngine;

namespace CannonDeepSea.Captains
{
    /// <summary>
    /// Oyuncunun kaptanı: maç başında pasifini uygular, V ile yeteneğini kullandırır.
    /// Kaptan menüde seçilir (kayıtta); sahne doğrudan açılırsa katalogdaki ilk kaptan gelir.
    /// </summary>
    [RequireComponent(typeof(SubmarineController))]
    public sealed class CaptainController : MonoBehaviour
    {
        [SerializeField] GameCatalog catalog;
        [SerializeField] Team team = Team.Left;
        [SerializeField] TeamWallet wallet;
        [SerializeField] MatchController match;
        [Tooltip("Yetenek kullanılınca çıkan parıltı (isteğe bağlı).")]
        [SerializeField] ParticleSystem abilityBurst;
        [Tooltip("Maç başında yeteneğin dolu olma oranı.")]
        [SerializeField, Range(0f, 1f)] float startCharge = 0.5f;

        CaptainData _captain;
        SubmarineController _sub;
        float _cooldown;
        bool _passiveApplied;

        public CaptainData Captain => _captain;
        public float CooldownLeft => _cooldown;
        public bool Ready => _captain != null && _cooldown <= 0f && !_sub.IsStunned;
        public event Action<CaptainData> AbilityUsed;

        void Awake()
        {
            _sub = GetComponent<SubmarineController>();
            _captain = catalog != null ? catalog.SelectedCaptain : null;
        }

        void Start()
        {
            if (_captain == null) return;
            ApplyPassive();
            _cooldown = _captain.cooldown * (1f - startCharge);
        }

        void OnDestroy()
        {
            if (!_passiveApplied) return;
            if (wallet != null && _captain.incomeBonus > 0f) wallet.AddIncomeBonus(team, -_captain.incomeBonus);
            Arsenal.SetTeamDamageBonus(team, 0f);
        }

        void ApplyPassive()
        {
            _passiveApplied = true;
            if (wallet != null && _captain.incomeBonus > 0f) wallet.AddIncomeBonus(team, _captain.incomeBonus);
            Arsenal.SetTeamDamageBonus(team, _captain.damageBonus);
            _sub.SpeedMultiplier *= 1f + _captain.speedBonus;
            Parry parry = GetComponent<Parry>();
            if (parry != null) parry.RadiusMultiplier = 1f + _captain.parryRadiusBonus;
        }

        void Update()
        {
            if (_captain == null) return;
            if (match != null && match.State != MatchController.MatchState.Playing) return;
            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            if (_sub.PlayerControlled && KeyboardInput.AbilityPressedThisFrame && !UiFocus.Captured) TryUse();
        }

        public bool TryUse()
        {
            if (!Ready) return false;
            _cooldown = _captain.cooldown;
            Vector3 above = transform.position + Vector3.up * 0.9f;

            switch (_captain.ability)
            {
                case CaptainAbility.PearlRain:
                    if (wallet != null) wallet.Add(team, _captain.amount);
                    FloatingText.Spawn(above, "+" + Mathf.RoundToInt(_captain.amount) + " inci", new Color(1f, 0.92f, 0.6f, 1f), 1.2f);
                    break;

                case CaptainAbility.FireStorm:
                    ProjectileLauncher.BoostTeamFireRate(team, _captain.cooldownScale, _captain.duration);
                    FloatingText.Spawn(above, _captain.abilityName.ToUpperInvariant() + "!", new Color(1f, 0.6f, 0.5f, 1f), 1.1f);
                    break;

                case CaptainAbility.CoralArmor:
                    foreach (Building building in Building.All)
                    {
                        if (building == null || building.Team != team || building.Health == null) continue;
                        building.Health.Heal(_captain.amount);
                        ShieldDome dome = building.GetComponentInChildren<ShieldDome>();
                        if (dome != null) dome.Boost(_captain.duration, 1.2f);
                    }
                    FloatingText.Spawn(above, _captain.abilityName.ToUpperInvariant() + "!", new Color(0.7f, 0.85f, 1f, 1f), 1.1f);
                    break;
            }

            if (abilityBurst != null) abilityBurst.Play(true);
            CameraShake.Shake(0.2f);
            AbilityUsed?.Invoke(_captain);
            return true;
        }
    }
}
