using System;
using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.TerrainSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CannonDeepSea.AI
{
    /// <summary>
    /// Rakibin topçusu. Kendi takımının kulelerini kullanır (oyuncunun Fire() yolunun aynısı):
    /// hedef seçer, namluyu çevirir, ateş eder, merminin düştüğü yere bakıp bir sonraki atışı düzeltir.
    /// İlk atışlar bilerek biraz dağınıktır; birkaç atışta isabet eder.
    /// </summary>
    public sealed class AiGunner : MonoBehaviour
    {
        [SerializeField] Team team = Team.Right;
        [SerializeField] DestructibleTerrain terrain;

        [Header("Zorluk")]
        [Tooltip("0: ilk atışlar çok dağınık, 1: neredeyse ilk atışta isabet.")]
        [SerializeField, Range(0f, 1f)] float accuracy = 0.55f;
        [Tooltip("En dağınık ilk atışta hedeften sapma (birim).")]
        [SerializeField, Min(0f)] float maxInitialError = 4f;
        [Tooltip("Akıntıyı hesaba ne kadar katar. 1'in altında kalırsa farkı atış atış düzeltir.")]
        [SerializeField, Range(0f, 1f)] float currentAwareness = 0.5f;
        [Tooltip("Iskanın ne kadarını bir sonraki atışta düzeltir.")]
        [SerializeField, Range(0f, 1f)] float learnRate = 0.8f;
        [Tooltip("Harita dışına çıkan atıştan sonra en fazla bu kadar düzeltir (birim).")]
        [SerializeField, Min(0f)] float maxExpiredCorrection = 3f;

        [Header("Tempo")]
        [Tooltip("Kule hazır olduktan sonra ateş etmeden önce düşünme süresi (sn): en az / en çok.")]
        [SerializeField] Vector2 thinkTime = new Vector2(0.8f, 2.2f);
        [Tooltip("Namluyu hedefe çevirme süresi (sn). Oyuncu atışın geldiğini görebilsin.")]
        [SerializeField, Min(0f)] float aimTime = 0.7f;
        [Tooltip("Aynı hedefe en fazla bu kadar atış, sonra hedef değiştirir.")]
        [SerializeField, Min(1)] int maxShotsPerTarget = 8;

        [Header("Nişan")]
        [SerializeField, Range(5f, 85f)] float minElevation = 15f;
        [SerializeField, Range(5f, 85f)] float maxElevation = 75f;
        [SerializeField, Range(1f, 15f)] float elevationStep = 5f;

        sealed class Gun
        {
            public Building Target;
            public float Correction;   // önceki ıskalardan öğrenilen yatay düzeltme
            public float Error;        // bilerek verilen sapma; her atışta yarıya iner
            public int Shots;
            public float Wait;
            public bool Aiming;
            public float AimTimer;
            public Vector2 AimFrom;
            public Vector2 AimTo;
            public float Power;
            public float AimedX;       // ateş edilen noktanın x'i (hedef + düzeltme + sapma)
            public float Mass = 1f;
        }

        readonly Dictionary<ProjectileLauncher, Gun> _guns = new Dictionary<ProjectileLauncher, Gun>();
        readonly List<ProjectileLauncher> _gone = new List<ProjectileLauncher>();
        readonly List<Building> _candidates = new List<Building>();

        /// <summary>Her atışta: hangi kule, hangi hedefe.</summary>
        public event Action<ProjectileLauncher, Building> Fired;

        /// <summary>Her mermi düştüğünde: hedef, sonuç, ıska (birim, işaretli).</summary>
        public event Action<Building, ProjectileOutcome, float> Landed;

        public Team Team => team;

        void Update()
        {
            foreach (ProjectileLauncher launcher in ProjectileLauncher.All)
            {
                if (launcher.Team != team || launcher.PlayerControlled) continue;
                if (!_guns.TryGetValue(launcher, out Gun gun))
                {
                    gun = new Gun { Wait = Random.Range(thinkTime.x, thinkTime.y) };
                    Projectile prefab = launcher.ProjectilePrefab;
                    if (prefab != null && prefab.TryGetComponent(out Rigidbody2D body)) gun.Mass = body.mass;
                    _guns.Add(launcher, gun);
                }
                Tick(launcher, gun);
            }

            // Yıkılan kulelerin kaydını sil
            foreach (var pair in _guns) if (pair.Key == null) _gone.Add(pair.Key);
            foreach (ProjectileLauncher key in _gone) _guns.Remove(key);
            _gone.Clear();
        }

        void Tick(ProjectileLauncher launcher, Gun gun)
        {
            if (gun.Aiming)
            {
                gun.AimTimer += Time.deltaTime;
                float t = aimTime > 0f ? Mathf.Clamp01(gun.AimTimer / aimTime) : 1f;
                launcher.Aim(Vector3.Slerp(gun.AimFrom, gun.AimTo, Mathf.SmoothStep(0f, 1f, t)));
                if (t >= 1f) Shoot(launcher, gun);
                return;
            }

            if (!launcher.IsReady) return;
            gun.Wait -= Time.deltaTime;
            if (gun.Wait > 0f) return;

            if (!TryPlan(launcher, gun))
            {
                gun.Wait = 1.5f; // vurulacak bir şey yok ya da yol kapalı; biraz sonra tekrar bak
                return;
            }

            gun.Aiming = true;
            gun.AimTimer = 0f;
            gun.AimFrom = launcher.AimDirection;
        }

        bool TryPlan(ProjectileLauncher launcher, Gun gun)
        {
            if (launcher.ProjectileData == null) return false;

            Vector2 origin = launcher.Origin;
            bool keep = gun.Target != null && gun.Target.Team != team && gun.Shots < maxShotsPerTarget;

            // Önce mevcut hedef, olmazsa öncelik sırasıyla diğerleri
            _candidates.Clear();
            if (keep) _candidates.Add(gun.Target);
            AddCandidates(origin, keep ? gun.Target : null);

            Vector2 force = launcher.Battlefield != null ? launcher.Battlefield.CurrentForce * currentAwareness : Vector2.zero;
            Vector2 acceleration = TrajectorySolver.AccelerationFor(launcher.ProjectileData, force, gun.Mass);

            foreach (Building target in _candidates)
            {
                if (target != gun.Target)
                {
                    // Yeni hedef: dağınıklık baştan, akıntıdan öğrenilen düzeltme kalsın
                    gun.Error = maxInitialError * (1f - accuracy);
                    gun.Shots = 0;
                }

                float sign = Random.value < 0.5f ? -1f : 1f;
                float error = gun.Error * sign * Random.Range(0.6f, 1f);
                Vector2 aimPoint = target.Center + new Vector2(gun.Correction + error, 0f);
                float clearance = target.Size.x * 0.5f + 0.6f;

                if (TrajectorySolver.TrySolve(origin, launcher.MuzzleDistance, launcher.MinSpeed, launcher.MaxSpeed,
                        acceleration, aimPoint, terrain, clearance,
                        minElevation, maxElevation, elevationStep, out TrajectorySolver.Shot shot))
                {
                    gun.Target = target;
                    gun.AimTo = shot.Direction;
                    gun.Power = launcher.PowerFor(shot.Speed);
                    gun.AimedX = aimPoint.x;
                    return true;
                }
            }
            return false;
        }

        // Öncelik: kale > silah kuleleri > diğerleri; yakın olan biraz önde, biraz da rastgele
        void AddCandidates(Vector2 from, Building skip)
        {
            int start = _candidates.Count;
            foreach (Building building in Building.All)
            {
                if (building.Team == team || building == skip) continue;
                _candidates.Add(building);
            }

            var scores = new Dictionary<Building, float>();
            for (int i = start; i < _candidates.Count; i++)
            {
                Building b = _candidates[i];
                float score = Random.value * 1.5f - Mathf.Abs(b.Center.x - from.x) * 0.06f;
                if (b.Definition != null && b.Definition.isHeadquarters) score += 3f;
                if (b.GetComponentInChildren<ProjectileLauncher>() != null) score += 2f;
                scores[b] = score;
            }
            _candidates.Sort(start, _candidates.Count - start, Comparer<Building>.Create((a, b) => scores[b].CompareTo(scores[a])));
        }

        void Shoot(ProjectileLauncher launcher, Gun gun)
        {
            gun.Aiming = false;
            gun.Wait = Random.Range(thinkTime.x, thinkTime.y);

            Building target = gun.Target;
            if (target == null || !launcher.Fire(gun.AimTo, gun.Power, out Projectile projectile)) return;

            gun.Shots++;
            gun.Error *= 0.5f;
            float aimedX = gun.AimedX;
            projectile.Finished += (p, outcome, point) => Learn(gun, target, aimedX, outcome, point);
            Fired?.Invoke(launcher, target);
        }

        // Mermi nereye düştü? Model (akıntıyı tam bilmemek vb.) ne kadar yanıldıysa o kadar düzelt.
void Learn(Gun gun, Building target, float aimedX, ProjectileOutcome outcome, Vector2 point)
        {
            float miss = target != null ? point.x - target.Center.x : 0f;
            Landed?.Invoke(target, outcome, miss);

            // Kubbe yuttuysa nereye düşeceğini bilemeyiz
            if (outcome == ProjectileOutcome.Absorbed || target == null || gun.Target != target) return;

            float modelError = point.x - aimedX;

            // Harita dışına çıktıysa gerçek ıska daha da büyüktür ama ne kadar olduğunu bilmiyoruz:
            // yönü doğru, büyüklüğü sınırlı bir düzeltme yap
            if (outcome == ProjectileOutcome.Expired) modelError = Mathf.Clamp(modelError, -maxExpiredCorrection, maxExpiredCorrection);

            gun.Correction = Mathf.Lerp(gun.Correction, -modelError, learnRate);
        }
    }
}
