using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.UI;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Hasarın oyuncuya hissettirilmesi: kendi yapısı vurulunca ekran sarsılır ve kenarlardan kızarır,
    /// kalesi vurulursa daha sert. Rakibi vurunca hafif bir sarsıntı "isabet!" der.
    /// </summary>
    public sealed class DamageFeedback : MonoBehaviour
    {
        [SerializeField] Team playerTeam = Team.Left;
        [SerializeField] DamageVignette vignette;

        [Header("Kendi yapın vurulunca")]
        [Tooltip("Bu kadar hasar en sert tepkiyi verir.")]
        [SerializeField, Min(1f)] float heavyDamage = 40f;
        [SerializeField, Range(0f, 1f)] float minShake = 0.15f;
        [SerializeField, Range(0f, 1f)] float maxShake = 0.55f;
        [SerializeField, Range(0f, 1f)] float minRed = 0.25f;
        [SerializeField, Range(0f, 1f)] float maxRed = 0.55f;
        [Tooltip("Kale vurulunca tepki bu kadar katlanır.")]
        [SerializeField, Min(1f)] float headquartersMultiplier = 1.25f;

        [Header("Rakibi vurunca")]
        [SerializeField, Range(0f, 1f)] float hitConfirmShake = 0.08f;

        void OnEnable() => Building.AnyDamaged += OnDamaged;
        void OnDisable() => Building.AnyDamaged -= OnDamaged;

        void OnDamaged(Building building, float amount)
        {
            if (amount < 1f) return;

            float t = Mathf.Clamp01(amount / heavyDamage);
            if (building.Team == playerTeam)
            {
                bool headquarters = building.Definition != null && building.Definition.isHeadquarters;
                float k = headquarters ? headquartersMultiplier : 1f;
                CameraShake.Shake(Mathf.Lerp(minShake, maxShake, t) * k);
                if (vignette != null) vignette.Flash(Mathf.Min(1f, Mathf.Lerp(minRed, maxRed, t) * k));
            }
            else
            {
                CameraShake.Shake(hitConfirmShake);
            }
        }
    }
}
