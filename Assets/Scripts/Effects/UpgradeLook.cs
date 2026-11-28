using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Silah kulelerinin gelişimi görünür: kule ya da silahı güçlendikçe kule büyür ve namlusu irileşir;
    /// en üst seviyede namlu ve pirinç parçalar altına döner, tepesinde yıldızlar parlar.
    /// Kurulan her silah kulesine kendiliğinden eklenir.
    /// </summary>
    public sealed class UpgradeLook : MonoBehaviour
    {
        const float GrowPerStep = 0.08f;

        Building _building;
        Upgradable _upgradable;
        ProjectileLauncher _launcher;
        Transform _visual;
        Vector3 _visualScale;
        readonly List<Transform> _barrels = new List<Transform>();
        readonly List<Vector3> _barrelScales = new List<Vector3>();
        readonly List<SpriteRenderer> _goldParts = new List<SpriteRenderer>();
        readonly List<Sprite> _normalSprites = new List<Sprite>();
        readonly List<Transform> _stars = new List<Transform>();
        float _shown = -1f;
        float _pop;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            BuildController.AnyBuilt -= Attach;
            BuildController.AnyBuilt += Attach;
            foreach (Building b in Object.FindObjectsByType<Building>()) Attach(b);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            foreach (Building b in Object.FindObjectsByType<Building>()) Attach(b);
        }

        static void Attach(Building building)
        {
            if (building == null || building.GetComponent<UpgradeLook>() != null) return;
            if (building.GetComponentInChildren<ProjectileLauncher>(true) == null) return;
            building.gameObject.AddComponent<UpgradeLook>();
        }

        void Start()
        {
            _building = GetComponent<Building>();
            _upgradable = GetComponent<Upgradable>();
            _launcher = GetComponentInChildren<ProjectileLauncher>(true);
            _visual = transform.Find("Görsel");
            if (_visual == null) _visual = transform;
            _visualScale = _visual.localScale;

            // Namlu: atıcının altındaki çizimler büyür ve altına döner
            if (_launcher != null)
            {
                foreach (SpriteRenderer r in _launcher.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (r.transform == _launcher.transform) continue;
                    _barrels.Add(r.transform);
                    _barrelScales.Add(r.transform.localScale);
                }
            }
            // Altın çizimi olan bütün parçalar (namlu, rampa, matkap ucu…)
            foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.sortingOrder >= 25 || GoldVariants.GoldOf(r.sprite) == null) continue;
                _goldParts.Add(r);
                _normalSprites.Add(r.sprite);
            }
        }

        float Progress()
        {
            float p = 0f;
            if (_upgradable != null && _upgradable.MaxLevel > 1)
                p = Mathf.Max(p, (_upgradable.Level - 1f) / (_upgradable.MaxLevel - 1f));
            Arsenal arsenal = Arsenal.Instance;
            if (arsenal != null && _building != null && _building.Definition != null)
            {
                WeaponDefinition weapon = arsenal.WeaponFor(_building.Definition);
                if (weapon != null && weapon.MaxLevel > 1)
                    p = Mathf.Max(p, (arsenal.Level(_building.Team, weapon) - 1f) / (weapon.MaxLevel - 1f));
            }
            return Mathf.Clamp01(p);
        }

        void Update()
        {
            float progress = Progress();
            if (!Mathf.Approximately(progress, _shown))
            {
                if (_shown >= 0f && progress > _shown) _pop = 1f;
                _shown = progress;
                ApplyColors(progress >= 0.999f);
            }

            // Büyüme: seviyeyle kalıcı, güçlenince kısa bir zıplama
            _pop = Mathf.Max(0f, _pop - Time.deltaTime * 2.5f);
            float steps = _shown * 2f;
            float grow = 1f + GrowPerStep * steps + Mathf.Sin(_pop * Mathf.PI) * 0.12f;
            _visual.localScale = _visualScale * grow;
            for (int i = 0; i < _barrels.Count; i++)
                if (_barrels[i] != null) _barrels[i].localScale = _barrelScales[i] * (1f + 0.1f * steps);

            for (int i = 0; i < _stars.Count; i++)
            {
                float t = Time.time * 2.2f + i * 2.1f;
                float s = 0.5f + 0.5f * Mathf.Sin(t);
                _stars[i].localScale = Vector3.one * (0.25f + 0.35f * s);
                _stars[i].localRotation = Quaternion.Euler(0f, 0f, t * 30f);
            }
        }

        void ApplyColors(bool max)
        {
            for (int i = 0; i < _goldParts.Count; i++)
            {
                if (_goldParts[i] == null) continue;
                _goldParts[i].sprite = max ? GoldVariants.GoldOf(_normalSprites[i]) : _normalSprites[i];
            }
            if (max && _stars.Count == 0) SpawnStars();
            foreach (Transform s in _stars) if (s != null) s.gameObject.SetActive(max);
        }

        void SpawnStars()
        {
            var sprite = Resources.Load<Sprite>("Yildiz");
            SpriteRenderer source = null;
            foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>(true))
                if (r.sprite != null && r.sprite.name == "Yildiz") { source = r; break; }
            Vector2[] spots = { new Vector2(-0.35f, 1.5f), new Vector2(0.4f, 1.35f), new Vector2(0.05f, 1.75f) };
            foreach (Vector2 spot in spots)
            {
                var go = new GameObject("Altın Parıltı", typeof(SpriteRenderer));
                go.transform.SetParent(_visual, false);
                go.transform.localPosition = spot;
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = source != null ? source.sprite : sprite;
                if (source != null) sr.sharedMaterial = source.sharedMaterial;
                sr.color = new Color(1f, 0.9f, 0.5f, 0.9f);
                sr.sortingOrder = 20;
                _stars.Add(go.transform);
            }
        }
    }
}
