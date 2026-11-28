using CannonDeepSea.Audio;
using CannonDeepSea.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>Ayarlar: ana ses, müzik, efekt sesleri, ekran sarsıntısı ve tam ekran. Değişiklik hemen uygulanır ve kaydedilir.</summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] Slider master;
        [SerializeField] Slider music;
        [SerializeField] Slider sfx;
        [SerializeField] Toggle shake;
        [SerializeField] Toggle fullscreen;
        [SerializeField] Button resetProgress;
        [SerializeField] Text resetLabel;

        bool _confirmReset;
        bool _binding;

        void OnEnable()
        {
            _binding = true;
            SaveData d = SaveSystem.Data;
            if (master != null) master.value = d.masterVolume;
            if (music != null) music.value = d.musicVolume;
            if (sfx != null) sfx.value = d.sfxVolume;
            if (shake != null) shake.isOn = d.screenShake;
            if (fullscreen != null) fullscreen.isOn = d.fullscreen;
            _binding = false;

            if (master != null) { master.onValueChanged.RemoveAllListeners(); master.onValueChanged.AddListener(v => Change(() => SaveSystem.Data.masterVolume = v)); }
            if (music != null) { music.onValueChanged.RemoveAllListeners(); music.onValueChanged.AddListener(v => Change(() => SaveSystem.Data.musicVolume = v)); }
            if (sfx != null) { sfx.onValueChanged.RemoveAllListeners(); sfx.onValueChanged.AddListener(v => Change(() => SaveSystem.Data.sfxVolume = v)); }
            if (shake != null) { shake.onValueChanged.RemoveAllListeners(); shake.onValueChanged.AddListener(v => Change(() => SaveSystem.Data.screenShake = v)); }
            if (fullscreen != null)
            {
                fullscreen.onValueChanged.RemoveAllListeners();
                fullscreen.onValueChanged.AddListener(v => Change(() =>
                {
                    SaveSystem.Data.fullscreen = v;
                    Screen.fullScreen = v;
                }));
            }

            _confirmReset = false;
            if (resetLabel != null) resetLabel.text = "İlerlemeyi sıfırla";
            if (resetProgress != null) MenuWidgets.OnClick(resetProgress, ResetClicked);
        }

        void Change(System.Action apply)
        {
            if (_binding) return;
            apply();
            SaveSystem.Save();
            AudioManager.ApplySettings();
        }

        void ResetClicked()
        {
            if (!_confirmReset)
            {
                _confirmReset = true;
                if (resetLabel != null) resetLabel.text = "Emin misin? Tekrar bas";
                return;
            }
            SaveSystem.ResetProgress();
            _confirmReset = false;
            if (resetLabel != null) resetLabel.text = "Sıfırlandı";
        }
    }
}
