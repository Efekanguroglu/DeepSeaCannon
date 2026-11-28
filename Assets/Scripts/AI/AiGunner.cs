using System;
using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.Submarine;
using CannonDeepSea.TerrainSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CannonDeepSea.AI
{
    /// <summary>
    /// Rakibin topçusu. Kendi takımının kulelerini oyuncunun Fire() yolunun aynısıyla kullanır:
    /// hedef seçer, namluyu çevirir, ateş eder, merminin düştüğü yere bakıp bir sonraki atışı düzeltir.
    /// Ne kadar isabetli ve hızlı olduğu zorluk seviyesinden gelir. Zorluk gerektiriyorsa
    /// yalnızca denizaltısının yanındaki kuleyle ateş eder, tıpkı oyuncu gibi.
    /// </summary>
    public sealed class AiGunner : MonoBehaviour
    {
        [SerializeField] Team team = Team.Right;
        [SerializeField] DestructibleTerrain terrain;
        [Tooltip("Kaptan çalışınca kendi seçtiği zorluğu buraya verir.")]
        [SerializeField] AiDifficulty difficulty;

        [Header("Denizaltı")]
        [Tooltip("Rakibin denizaltısı. Zorluk gerektiriyorsa yalnızca bunun yanındaki kuleler ateş eder.")]
        [SerializeField] Transform submarine;
        [SerializeField] WeaponReach reach = new WeaponReach();

        [Header("Nişan")]
        [Tooltip("Aynı hedefe en fazla bu kadar atış, sonra hedef değiştirir.")]
        [SerializeField, Min(1)] int maxShotsPerTarget = 8;
        [Tooltip("Harita dışına çıkan atıştan sonra en fazla bu kadar düzeltir (birim).")]
        [SerializeField, Min(0f)] float maxExpiredCorrection = 3f;
        [SerializeField, Range(5f, 85f)] float minElevation = 15f;
        [SerializeField, Range(5f, 85f)] float maxElevation = 75f;
        [SerializeField, Range(1f, 15f)] float elevationStep = 5f;

        sealed class Gun
        {
            public Building Target;
            public float Correction;   // önceki ıskalardan öğrenilen yatay düzeltme
            public float Error;        // bilerek verilen sapma; her atışta küçülür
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
        readonly Dictionary<Building, float> _scores = new Dictionary<Building, float>();

        /// <summary>Her atışta: hangi kule, hangi hedefe.</summary>
        public event Action<ProjectileLauncher, Building> Fired;

        /// <summary>Her mermi düştüğünde: hedef, sonuç, ıska (birim, işaretli).</summary>
        public event Action<Building, ProjectileOutcome, float> Landed;

        public Team Team => team;
        public AiDifficulty Difficulty => difficulty;

        /// <summary>Kuleleri kullanmak için denizaltının yanlarına gitmesi gerekiyor mu?</summary>
        public bool MustVisitTowers => difficulty == null || difficulty.mustVisitTowerToFire;

        Repairer _repairer;

        /// <summary>Denizaltı onarımla meşgulse kuleler ateş etmez (oyuncuyla aynı kural).</summary>
        bool SubmarineBusy
        {
            get
            {
                if (_repairer == null && submarine != null) _repairer = submarine.GetComponent<Repairer>();
                return _repairer != null && _repairer.IsRepairing;
            }
        }

        public void SetDifficulty(AiDifficulty value) => difficulty = value;

        /// <summary>Bu kule şu an kullanılabilir mi (denizaltı yanında mı)?</summary>
public bool CanOperate(ProjectileLauncher launcher)
        {
            if (SubmarineBusy) return false;
            if (!MustVisitTowers) return true;
            return submarine != null && ProjectileLauncher.ClosestOperable(team, submarine.position, reach) == launcher;
        }

        /// <summary>
        /// Kaptan için: denizaltının başına geçip kullanabileceği en iyi kule.
        /// Ateşe hazır ve yakın olan önce gelir.
        /// </summary>
        public bool TryGetLauncherToMan(Vector2 from, out ProjectileLauncher best)
        {
            best = null;
            if (!HasEnemyBuilding()) return false;

            float bestScore = float.MaxValue;
            foreach (ProjectileLauncher launcher in ProjectileLauncher.All)
            {
                if (launcher.Team != team || launcher.PlayerControlled || launcher.ProjectileData == null) continue;
                float score = Vector2.Distance(launcher.Origin, from);
                if (!launcher.IsReady) score += 6f; // bekleme süresindeki kule biraz geride kalır
                if (score < bestScore)
                {
                    bestScore = score;
                    best = launcher;
                }
            }
            return best != null;
        }

void Update()
        {
            if (difficulty == null) return;

            // Oyuncu gibi: aynı anda yalnızca denizaltının en yakınındaki tek kule kullanılır
            ProjectileLauncher operated = MustVisitTowers && submarine != null
                ? ProjectileLauncher.ClosestOperable(team, submarine.position, reach)
                : null;
            bool busy = SubmarineBusy;

            foreach (ProjectileLauncher launcher in ProjectileLauncher.All)
            {
                if (launcher.Team != team || launcher.PlayerControlled) continue;
                Gun gun = GetGun(launcher);

                if (busy || (MustVisitTowers && launcher != operated))
                {
                    gun.Aiming = false; // denizaltı başında değil: bekler
                    continue;
                }
                Tick(launcher, gun);
            }

            // Yıkılan kulelerin kaydını sil
            foreach (var pair in _guns) if (pair.Key == null) _gone.Add(pair.Key);
            foreach (ProjectileLauncher key in _gone) _guns.Remove(key);
            _gone.Clear();
        }

        Gun GetGun(ProjectileLauncher launcher)
        {
            if (_guns.TryGetValue(launcher, out Gun gun)) return gun;

            gun = new Gun { Wait = RandomThinkTime() };
            Projectile prefab = launcher.ProjectilePrefab;
            if (launcher.ProjectileData != null) gun.Mass = launcher.ProjectileData.mass;
            else if (prefab != null && prefab.TryGetComponent(out Rigidbody2D body)) gun.Mass = body.mass;
            _guns.Add(launcher, gun);
            return gun;
        }

        float RandomThinkTime() => Random.Range(difficulty.thinkTime.x, difficulty.thinkTime.y);

        void Tick(ProjectileLauncher launcher, Gun gun)
        {
            if (gun.Aiming)
            {
                gun.AimTimer += Time.deltaTime;
                float t = difficulty.aimTime > 0f ? Mathf.Clamp01(gun.AimTimer / difficulty.aimTime) : 1f;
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

            if (launcher.Mode != AimMode.Ballistic) return TryPlanStraight(launcher, gun, origin);

            Vector2 force = launcher.Battlefield != null
                ? launcher.Battlefield.CurrentForce * difficulty.currentAwareness
                : Vector2.zero;
            Vector2 acceleration = TrajectorySolver.AccelerationFor(launcher.ProjectileData, force, gun.Mass);

            foreach (Building target in _candidates)
            {
                // Bilerek verilen sapma (her atışta küçülür) + rastgele dağılım
                float error = target == gun.Target ? gun.Error : difficulty.initialError;
                float sign = Random.value < 0.5f ? -1f : 1f;
                float offset = sign * error * Random.Range(0.6f, 1f) + Random.Range(-1f, 1f) * difficulty.scatter;

                Vector2 aimPoint = target.Center + new Vector2(gun.Correction + offset, 0f);
                float clearance = target.Size.x * 0.5f + 0.6f;

                if (TrajectorySolver.TrySolve(origin, launcher.MuzzleDistance, launcher.MinSpeed, launcher.MaxSpeed,
                        acceleration, aimPoint, terrain, clearance,
                        minElevation, maxElevation, elevationStep, out TrajectorySolver.Shot shot, launcher.ProjectileData.waterDrag))
                {
                    if (target != gun.Target)
                    {
                        // Yeni hedef: sapma baştan başlar, akıntıdan öğrenilen düzeltme kalır
                        gun.Target = target;
                        gun.Error = difficulty.initialError;
                        gun.Shots = 0;
                    }
                    gun.AimTo = shot.Direction;
                    gun.Power = launcher.PowerFor(shot.Speed);
                    gun.AimedX = aimPoint.x;
                    return true;
                }
            }
            return false;
        }

        // Atom: nişan yok, hazırsa ateş. Lazer: açık görüş hattı olan ilk hedefe düz nişan (sapma hedefin üstüne/altına)
        bool TryPlanStraight(ProjectileLauncher launcher, Gun gun, Vector2 origin)
        {
            foreach (Building target in _candidates)
            {
                if (target == null) continue;
                if (launcher.Mode == AimMode.Automatic)
                {
                    gun.Target = target;
                    gun.AimTo = Vector2.up;
                    gun.Power = 1f;
                    gun.AimedX = target.Center.x;
                    return true;
                }

                if (Vector2.Distance(origin, target.Center) > 13.5f || !ClearLine(origin, target.Center)) continue;
                if (target != gun.Target)
                {
                    gun.Target = target;
                    gun.Error = difficulty.initialError;
                    gun.Shots = 0;
                }
                float offset = (Random.value < 0.5f ? -1f : 1f) * gun.Error * Random.Range(0.3f, 0.6f) + Random.Range(-1f, 1f) * difficulty.scatter * 0.5f;
                Vector2 aimPoint = target.Center + new Vector2(0f, offset);
                gun.AimTo = (aimPoint - origin).normalized;
                gun.Power = 1f;
                gun.AimedX = aimPoint.x;
                return true;
            }
            return false;
        }

        bool ClearLine(Vector2 from, Vector2 to)
        {
            if (terrain == null) return true;
            Vector2 d = to - from;
            float length = d.magnitude;
            if (length < 0.01f) return true;
            d /= length;
            for (float s = 0.9f; s < length - 0.4f; s += 0.12f)
            {
                if (terrain.IsSolidAt(from + d * s)) return false;
            }
            return true;
        }

        // Öncelik: kale > silah kuleleri > diğerleri; yakın olan biraz önde, biraz da rastgele
        void AddCandidates(Vector2 from, Building skip)
        {
            int start = _candidates.Count;
            _scores.Clear();
            foreach (Building building in Building.All)
            {
                if (building.Team == team || building == skip) continue;

                float score = Random.value * 1.5f - Mathf.Abs(building.Center.x - from.x) * 0.06f;
                if (building.Definition != null && building.Definition.isHeadquarters) score += 3f;
                if (building.GetComponentInChildren<ProjectileLauncher>() != null) score += 2f;
                _scores[building] = score;
                _candidates.Add(building);
            }
            _candidates.Sort(start, _candidates.Count - start,
                Comparer<Building>.Create((a, b) => _scores[b].CompareTo(_scores[a])));
        }

        bool HasEnemyBuilding()
        {
            foreach (Building building in Building.All)
            {
                if (building.Team != team) return true;
            }
            return false;
        }

        void Shoot(ProjectileLauncher launcher, Gun gun)
        {
            gun.Aiming = false;
            gun.Wait = RandomThinkTime();

            Building target = gun.Target;
            if (target == null || !launcher.Fire(gun.AimTo, gun.Power, out Projectile projectile)) return;

            gun.Shots++;
            gun.Error *= difficulty.errorDecay;
            float aimedX = gun.AimedX;
            if (launcher.Mode == AimMode.Ballistic && projectile != null)
                projectile.Finished += (p, outcome, point) => Learn(gun, target, aimedX, outcome, point);
            Fired?.Invoke(launcher, target);
        }

        // Mermi nereye düştü? Model (akıntıyı tam bilmemek vb.) ne kadar yanıldıysa o kadar düzelt.
        void Learn(Gun gun, Building target, float aimedX, ProjectileOutcome outcome, Vector2 point)
        {
            float miss = target != null ? point.x - target.Center.x : 0f;
            Landed?.Invoke(target, outcome, miss);

            // Kubbe yuttuysa nereye düşeceğini bilemeyiz
            if (outcome == ProjectileOutcome.Absorbed || outcome == ProjectileOutcome.Parried || target == null || gun.Target != target || difficulty == null) return;

            float modelError = point.x - aimedX;

            // Harita dışına çıktıysa gerçek ıska daha da büyüktür ama ne kadar olduğunu bilmiyoruz:
            // yönü doğru, büyüklüğü sınırlı bir düzeltme yap
            if (outcome == ProjectileOutcome.Expired)
                modelError = Mathf.Clamp(modelError, -maxExpiredCorrection, maxExpiredCorrection);

            gun.Correction = Mathf.Lerp(gun.Correction, -modelError, difficulty.learnRate);
        }
    }
}
