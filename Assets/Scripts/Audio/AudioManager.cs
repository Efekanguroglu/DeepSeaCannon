using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Captains;
using CannonDeepSea.Combat;
using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CannonDeepSea.Audio
{
    /// <summary>
    /// Bütün sesler tek yerden: savaş olaylarını (patlama, atış, inşa, savuşturma, şok...) dinler ve kütüphaneden çalar.
    /// Sahneler arası yaşar; müzik menüden maça kesilmeden geçer (sahneye göre parça değişir).
    /// Efektler hafif alçak geçiren süzgeçten geçer: su altında boğuk duyulsun.
    /// Ses düzeyleri kayıttaki ayarlardan gelir.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] SfxLibrary library;
        [SerializeField, Range(2, 24)] int voices = 10;
        [Tooltip("Efektlerin su altı süzgecinin kesim frekansı (Hz).")]
        [SerializeField, Min(200f)] float underwaterCutoff = 3200f;
        [SerializeField, Range(0f, 0.3f)] float pitchJitter = 0.08f;
        [SerializeField, Range(0f, 1f)] float musicLevel = 0.45f;

        static AudioManager s_instance;
        readonly List<AudioSource> _voices = new List<AudioSource>();
        readonly Dictionary<AudioClip, float> _lastPlayed = new Dictionary<AudioClip, float>();
        AudioSource _music;
        int _next;
        Battlefield _battlefield;
        MatchController _match;
        Arsenal _arsenal;

        public static AudioManager Instance => s_instance;

        void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instance = this;
            DontDestroyOnLoad(gameObject);

            for (int i = 0; i < voices; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _voices.Add(source);
            }
            var filter = gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = underwaterCutoff;

            var musicObject = new GameObject("Müzik");
            musicObject.transform.SetParent(transform, false);
            _music = musicObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;

            SceneManager.sceneLoaded += OnSceneLoaded;
            Subscribe();
            ApplySettings();
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        void OnDestroy()
        {
            if (s_instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Unsubscribe();
            UnbindScene();
            s_instance = null;
        }

        // ---------------- Ayarlar ----------------

        public static void ApplySettings()
        {
            SaveData d = SaveSystem.Data;
            AudioListener.volume = Mathf.Clamp01(d.masterVolume);
            if (s_instance == null) return;
            foreach (AudioSource v in s_instance._voices) v.volume = Mathf.Clamp01(d.sfxVolume);
            if (s_instance._music != null) s_instance._music.volume = Mathf.Clamp01(d.musicVolume) * s_instance.musicLevel;
        }

        // ---------------- Çalma ----------------

        public static void PlayClick() { if (s_instance != null) s_instance.Play(s_instance.library != null ? s_instance.library.click : null, 0.7f); }

        public static void PlayClip(AudioClip clip, float volume = 1f) { if (s_instance != null) s_instance.Play(clip, volume); }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f, float minInterval = 0.04f)
        {
            if (clip == null || _voices.Count == 0) return;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(clip, out float last) && now - last < minInterval) return;
            _lastPlayed[clip] = now;

            AudioSource source = _voices[_next];
            _next = (_next + 1) % _voices.Count;
            source.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
            source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        void PlayMusic(AudioClip clip)
        {
            if (_music == null || clip == null || _music.clip == clip) return;
            _music.clip = clip;
            _music.Play();
        }

        // ---------------- Olaylar ----------------

        void Subscribe()
        {
            ProjectileLauncher.AnyFired += OnFired;
            BuildController.AnyBuilt += OnBuilt;
            Upgradable.AnyUpgraded += OnUpgraded;
            Building.AnyDestroyed += OnBuildingDestroyed;
            Building.AnyStunned += OnStunned;
            Projectile.AnyDeflected += OnDeflected;
        }

        void Unsubscribe()
        {
            ProjectileLauncher.AnyFired -= OnFired;
            BuildController.AnyBuilt -= OnBuilt;
            Upgradable.AnyUpgraded -= OnUpgraded;
            Building.AnyDestroyed -= OnBuildingDestroyed;
            Building.AnyStunned -= OnStunned;
            Projectile.AnyDeflected -= OnDeflected;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UnbindScene();
            _battlefield = FindAnyObjectByType<Battlefield>();
            _match = FindAnyObjectByType<MatchController>();
            _arsenal = Arsenal.Instance != null ? Arsenal.Instance : FindAnyObjectByType<Arsenal>();
            if (_battlefield != null) _battlefield.Exploded += OnExploded;
            if (_match != null) _match.Ended += OnMatchEnded;
            if (_arsenal != null) _arsenal.Changed += OnArsenalChanged;
            foreach (CaptainController captain in FindObjectsByType<CaptainController>()) captain.AbilityUsed += OnAbility;

            // Sahnedeki sabit düğmeler de tıklama sesi çıkarsın
            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                button.onClick.RemoveListener(PlayClick);
                button.onClick.AddListener(PlayClick);
            }

            if (library != null) PlayMusic(_battlefield != null ? library.battleMusic : library.menuMusic);
            ApplySettings();
        }

        void UnbindScene()
        {
            if (_battlefield != null) _battlefield.Exploded -= OnExploded;
            if (_match != null) _match.Ended -= OnMatchEnded;
            if (_arsenal != null) _arsenal.Changed -= OnArsenalChanged;
            _battlefield = null;
            _match = null;
            _arsenal = null;
        }

        void OnExploded(Explosion e)
        {
            if (library == null) return;
            bool big = e.Radius >= 1.4f;
            float volume = Mathf.Clamp01(0.35f + e.Radius * 0.35f);
            float pitch = Mathf.Lerp(1.25f, 0.85f, Mathf.InverseLerp(0.2f, 1.4f, e.Radius));
            Play(big ? library.explosionBig : library.explosionSmall, volume, big ? 1f : pitch, 0.03f);
        }

        void OnFired(ProjectileLauncher launcher, Projectile projectile) { if (library != null) Play(library.fire, 0.6f); }
        void OnBuilt(Building building) { if (library != null) Play(library.build, 0.8f); }
        void OnUpgraded(Upgradable upgradable) { if (library != null) Play(library.upgrade, 0.8f); }
        void OnBuildingDestroyed(Building building) { if (library != null) Play(library.buildingDestroyed, 0.9f); }
        void OnStunned(Building building, float seconds) { if (library != null) Play(library.stun, 0.7f, 1f, 0.1f); }
        void OnDeflected(Projectile projectile, CannonDeepSea.Core.Team team) { if (library != null) Play(library.parry, 0.9f); }
        void OnArsenalChanged(CannonDeepSea.Core.Team team, WeaponDefinition weapon) { if (library != null && team == CannonDeepSea.Core.Team.Left) Play(library.purchase, 0.8f); }
        void OnAbility(CaptainData captain) { if (library != null) Play(captain.ability == CaptainAbility.PearlRain ? library.pearl : library.ability, 0.9f); }

        void OnMatchEnded(MatchController.MatchState result)
        {
            if (library == null) return;
            Play(result == MatchController.MatchState.Won ? library.win : library.lose, 1f, 1f, 0f);
        }
    }
}
