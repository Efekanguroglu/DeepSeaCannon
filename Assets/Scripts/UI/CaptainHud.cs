using CannonDeepSea.Captains;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>Ekranın köşesinde kaptanın adı ve yeteneğinin durumu: "V: İnci Yağmuru — hazır" / "(23 sn)".</summary>
    public sealed class CaptainHud : MonoBehaviour
    {
        [SerializeField] CaptainController captain;
        [SerializeField] Text label;
        [SerializeField] Image emblem;
        [SerializeField] Image fill;

        void Start()
        {
            if (captain == null || captain.Captain == null)
            {
                gameObject.SetActive(false);
                return;
            }
            if (emblem != null)
            {
                emblem.sprite = captain.Captain.emblem;
                emblem.enabled = emblem.sprite != null;
            }
        }

        void Update()
        {
            if (captain == null || captain.Captain == null || label == null) return;
            var c = captain.Captain;
            string state = captain.Ready ? "<color=#9CF5B4>hazır</color>" : "<color=#FFB3A8>" + Mathf.CeilToInt(captain.CooldownLeft) + " sn</color>";
            label.text = "<b>" + c.displayName + "</b>  V: " + c.abilityName + " — " + state;
            if (fill != null) fill.fillAmount = c.cooldown <= 0f ? 1f : 1f - captain.CooldownLeft / c.cooldown;
        }
    }
}
