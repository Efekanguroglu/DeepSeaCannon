using System;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.AI
{
    /// <summary>
    /// Rakibin beyni. Denizaltısıyla şu an ne yapacağına karar verir:
    /// hasarlı yapısını onarmak, yapı kurmak, bir kulenin başına geçip ateş etmek ya da cephede beklemek.
    /// Oyuncunun yaptığı her şeyi aynı kurallarla yapar; zorluk seviyesi ne kadar hızlı karar verdiğini,
    /// ne zaman onardığını ve ne kadar isabetli olduğunu belirler.
    /// </summary>
    public sealed class AiCaptain : MonoBehaviour
    {
        public enum Job { Idle, Build, Repair, Gun }

        [SerializeField] Team team = Team.Right;

        [Header("Zorluk")]
        [SerializeField] AiDifficultySet difficulties;
        [Tooltip("Boşsa oyuncunun kayıtlı seçimi kullanılır.")]
        [SerializeField] AiDifficulty difficulty;

        [Header("Parçalar")]
        [SerializeField] AiPilot pilot;
        [SerializeField] AiBuilder builder;
        [SerializeField] AiGunner gunner;
        [Tooltip("Rakip denizaltısının inşa yeteneği (oyuncununkiyle aynı bileşen).")]
        [SerializeField] BuildController buildController;
        [SerializeField] DestructibleTerrain terrain;

        [Header("Davranış")]
        [Tooltip("İnşa ve onarım sırasında zeminin ya da yapının ne kadar üstünde durur (birim).")]
        [SerializeField, Min(0.5f)] float workHeight = 2.2f;
        [Tooltip("Kule başında namlunun ne kadar üstünde durur (birim).")]
        [SerializeField, Min(0.5f)] float gunnerHeight = 2.4f;
        [Tooltip("Boşta beklerken kalesinin bu kadar önünde durur (birim).")]
        [SerializeField] float idleForward = 4f;
        [Tooltip("Bir işi en fazla bu kadar sürdürür; takılırsa bırakır (sn).")]
        [SerializeField, Min(1f)] float jobTimeout = 10f;
        [Tooltip("İnşa yerinin üstüne vardığı halde kuramazsa bu kadar sonra başka yer arar (sn).")]
        [SerializeField, Min(0.2f)] float buildPatience = 1.5f;

        Job _job = Job.Idle;
        float _jobTime;
        float _decisionTimer;
        BuildingDefinition _buildDefinition;
        Vector2 _buildSpot;
        float _buildWait;
        Building _repairTarget;
        ProjectileLauncher _gunTarget;
        bool _gunFired;

        public Team Team => team;
        public Job CurrentJob => _job;
        public AiDifficulty Difficulty => difficulty;

        public event Action<Job> JobChanged;
        public event Action<AiDifficulty> DifficultyChanged;

        void Start()
        {
            if (difficulty == null && difficulties != null) difficulty = difficulties.Saved;
            SetDifficulty(difficulty);

            if (buildController != null) buildController.Built += OnBuilt;
            if (gunner != null) gunner.Fired += OnFired;
        }

        void OnDestroy()
        {
            if (buildController != null) buildController.Built -= OnBuilt;
            if (gunner != null) gunner.Fired -= OnFired;
        }

        /// <summary>Zorluğu değiştirir; topçuya, inşaatçıya ve denizaltıya hemen yansır.</summary>
        public void SetDifficulty(AiDifficulty value)
        {
            difficulty = value;
            if (builder != null) builder.SetDifficulty(value);
            if (gunner != null) gunner.SetDifficulty(value);
            if (pilot != null && pilot.Submarine != null)
                pilot.Submarine.SpeedMultiplier = value != null ? value.submarineSpeed : 1f;
            DifficultyChanged?.Invoke(value);
        }

        void Update()
        {
            if (difficulty == null || pilot == null) return;

            // Kale yoksa maç bitmiştir
            if (!AiQueries.TryGetHeadquarters(team, out Building home))
            {
                pilot.Stop();
                return;
            }

            _jobTime += Time.deltaTime;
            _decisionTimer -= Time.deltaTime;
            if (_decisionTimer <= 0f)
            {
                _decisionTimer = difficulty.decisionInterval;
                Decide();
            }

            Run(home);
        }

        // ---------------- Karar ----------------

        void Decide()
        {
            if (_job != Job.Idle && (IsFinished() || _jobTime > jobTimeout))
            {
                // İnşa takıldıysa o yeri bırak, başka yer denesin
                if (_job == Job.Build && _buildDefinition != null && builder != null) builder.RejectSpot();
                SetJob(Job.Idle);
            }

            int current = Priority(_job, _repairTarget);
            Building damaged = FindDamaged(out bool urgent);

            // 1) Acil onarım: kale yarı canın altında ya da bir yapı çökmek üzere
            if (damaged != null && urgent && current < 4)
            {
                if (_job != Job.Repair || _repairTarget != damaged) StartRepair(damaged);
                return;
            }

            // 2) İnşa: plan hazır, inci yetiyor ve yer bulundu
            if (current < 3 && builder != null && buildController != null &&
                builder.TryGetOrder(out BuildingDefinition definition, out Vector2 spot))
            {
                StartBuild(definition, spot);
                return;
            }

            // 3) Onarım
            if (damaged != null && current < 2)
            {
                StartRepair(damaged);
                return;
            }

            // 4) Bir kulenin başına geç (zorluk gerektiriyorsa; gerektirmiyorsa kuleler kendi kendine ateş eder)
            if (current < 1 && gunner != null && gunner.MustVisitTowers &&
                gunner.TryGetLauncherToMan(pilot.Position, out ProjectileLauncher launcher))
            {
                StartGun(launcher);
            }
        }

        static int Priority(Job job, Building repairTarget)
        {
            switch (job)
            {
                case Job.Repair: return IsUrgent(repairTarget) ? 4 : 2;
                case Job.Build: return 3;
                case Job.Gun: return 1;
                default: return 0;
            }
        }

        bool IsFinished()
        {
            switch (_job)
            {
                case Job.Build: return _buildDefinition == null;
                case Job.Repair: return _repairTarget == null || !_repairTarget.Health.IsDamaged;
                case Job.Gun: return _gunTarget == null || _gunFired;
                default: return true;
            }
        }

        // Canı eşiğin altındaki yapılardan acil olanı, yoksa en hasarlıyı seçer
        Building FindDamaged(out bool urgent)
        {
            urgent = false;
            Building best = null;
            float bestScore = float.MaxValue;

            foreach (Building building in Building.All)
            {
                if (building.Team != team) continue;
                float health = building.Health.Normalized;
                if (health >= difficulty.repairThreshold) continue;

                bool isUrgent = IsUrgent(building);
                float score = health - (isUrgent ? 1f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = building;
                    urgent = isUrgent;
                }
            }
            return best;
        }

        static bool IsUrgent(Building building)
        {
            if (building == null) return false;
            float health = building.Health.Normalized;
            bool headquarters = building.Definition != null && building.Definition.isHeadquarters;
            return health < 0.35f || (headquarters && health < 0.5f);
        }

        void StartBuild(BuildingDefinition definition, Vector2 spot)
        {
            _buildDefinition = definition;
            _buildSpot = spot;
            _buildWait = 0f;
            SetJob(Job.Build);
        }

        void StartRepair(Building target)
        {
            _repairTarget = target;
            SetJob(Job.Repair);
        }

        void StartGun(ProjectileLauncher launcher)
        {
            _gunTarget = launcher;
            _gunFired = false;
            SetJob(Job.Gun);
        }

        void SetJob(Job job)
        {
            bool changed = job != _job;
            _job = job;
            _jobTime = 0f;
            if (job != Job.Build) _buildDefinition = null;
            if (job != Job.Repair) _repairTarget = null;
            if (job != Job.Gun) _gunTarget = null;
            if (changed) JobChanged?.Invoke(job);
        }

        // ---------------- Uygulama ----------------

        void Run(Building home)
        {
            switch (_job)
            {
                case Job.Build:
                    RunBuild();
                    break;
                case Job.Repair:
                    if (_repairTarget != null) pilot.GoTo(_repairTarget.Top + new Vector2(0f, workHeight));
                    break;
                case Job.Gun:
                    if (_gunTarget != null) pilot.GoTo(GunPost(_gunTarget, home));
                    break;
                default:
                    pilot.GoTo(IdlePost(home));
                    break;
            }
        }

        void RunBuild()
        {
            pilot.GoTo(_buildSpot + new Vector2(0f, workHeight));

            // Oyuncu gibi: yapı denizaltının tam altına kurulur, önce üstüne var
            if (Mathf.Abs(pilot.Position.x - _buildSpot.x) > 0.12f) return;

            int slot = IndexOfSlot(_buildDefinition);
            if (slot < 0)
            {
                builder.RejectSpot();
                SetJob(Job.Idle);
                return;
            }

            buildController.Select(slot);
            if (buildController.TryBuild()) return; // işi OnBuilt bitirir

            _buildWait += Time.deltaTime;
            if (_buildWait > buildPatience)
            {
                builder.RejectSpot();
                SetJob(Job.Idle);
            }
        }

        void OnBuilt(Building building)
        {
            if (_job != Job.Build) return;
            if (builder != null) builder.OrderCompleted(building);
            SetJob(Job.Idle);
            _decisionTimer = 0f; // hemen sıradaki işe bak
        }

void OnFired(ProjectileLauncher launcher, Building target)
        {
            // Kule başındayken bir atış yapıldıysa iş tamam; sıradaki işe yeniden karar verilir
            if (_job == Job.Gun) _gunFired = true;
        }

        int IndexOfSlot(BuildingDefinition definition)
        {
            for (int i = 0; i < buildController.Slots.Count; i++)
            {
                if (buildController.Slots[i] == definition) return i;
            }
            return -1;
        }

        // Kulenin biraz arkasında ve üstünde durur ki atış yolu açık görünsün
Vector2 GunPost(ProjectileLauncher launcher, Building home)
        {
            // Kulenin hemen üstünde, çok az arkasında: hedef kule en yakın kule olsun, atış yolu da görünsün
            float front = AiQueries.FrontDirection(team, home);
            return launcher.Origin + new Vector2(-front * 0.35f, gunnerHeight);
        }

        Vector2 IdlePost(Building home)
        {
            float front = AiQueries.FrontDirection(team, home);
            float x = home.Center.x + front * idleForward;
            if (terrain != null && terrain.Grid != null)
            {
                Rect bounds = terrain.WorldBounds;
                x = Mathf.Clamp(x, bounds.xMin + 1.5f, bounds.xMax - 1.5f);
                if (terrain.TryGetSurfaceY(x, out float surface)) return new Vector2(x, surface + 3.2f);
            }
            return new Vector2(x, home.Top.y + 3f);
        }
    }
}
