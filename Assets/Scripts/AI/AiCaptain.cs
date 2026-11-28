using System;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using CannonDeepSea.Submarine;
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
        public enum Job { Idle, Build, Repair, Gun, Upgrade, Shop }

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
        [Tooltip("Rakip denizaltısının onarım yeteneği (oyuncununkiyle aynı bileşen). Boşsa denizaltıdan bulunur.")]
        [SerializeField] Repairer repairer;
        [Tooltip("Rakip denizaltısının yükseltme yeteneği. Boşsa denizaltıdan bulunur.")]
        [SerializeField] Upgrader upgrader;
        [Tooltip("Rakip denizaltısının Cephanelik ziyareti. Boşsa denizaltıdan bulunur.")]
        [SerializeField] ArmoryVisitor armoryVisitor;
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
        [Tooltip("Onarıma gitmeye değmesi için kalıcı hasarın üstünde en az bu kadar onarılacak can olmalı (canın oranı).")]
        [SerializeField, Range(0f, 0.5f)] float minRepairGain = 0.1f;

        Job _job = Job.Idle;
        float _jobTime;
        float _decisionTimer;
        BuildingDefinition _buildDefinition;
        Vector2 _buildSpot;
        float _buildWait;
        Building _repairTarget;
        ProjectileLauncher _gunTarget;
        Upgradable _upgradeTarget;
        int _upgradeFrom;
        WeaponDefinition _shopItem;
        bool _shopDone;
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
            if (repairer == null && pilot != null && pilot.Submarine != null) repairer = pilot.Submarine.GetComponent<Repairer>();
            if (upgrader == null && pilot != null && pilot.Submarine != null) upgrader = pilot.Submarine.GetComponent<Upgrader>();
            if (armoryVisitor == null && pilot != null && pilot.Submarine != null) armoryVisitor = pilot.Submarine.GetComponent<ArmoryVisitor>();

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
            {
                pilot.Submarine.SpeedMultiplier = value != null ? value.submarineSpeed : 1f;
                var parry = pilot.Submarine.GetComponent<Parry>();
                if (parry != null) parry.AutoChance = value != null ? value.parryChance : 0f;
            }
            DifficultyChanged?.Invoke(value);
        }

        void Update()
        {
            if (difficulty == null || pilot == null) return;

            // Kale yoksa maç bitmiştir
            if (!AiQueries.TryGetHeadquarters(team, out Building home))
            {
                pilot.Stop();
                if (repairer != null) repairer.Requested = false;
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

            // Onarımı yalnız onarım işindeyken ister; meşgulken kule ve inşa kapalıdır (oyuncuyla aynı kural)
            if (repairer != null) repairer.Requested = _job == Job.Repair;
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

            // 4) Cephanelik: arta kalan inciyle yeni silah aç ya da kurulu silahı güçlendir
            if (current < 2 && TryFindPurchase(out WeaponDefinition purchase))
            {
                StartShop(purchase);
                return;
            }

            // 4b) Yükseltme: arta kalan inciyle önce ekonomi yapıları
            if (current < 2 && TryFindUpgrade(out Upgradable upgradable))
            {
                StartUpgrade(upgradable);
                return;
            }

            // 5) Bir kulenin başına geç (zorluk gerektiriyorsa; gerektirmiyorsa kuleler kendi kendine ateş eder)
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
                case Job.Upgrade: return 2;
                case Job.Shop: return 2;
                default: return 0;
            }
        }

        bool IsFinished()
        {
            switch (_job)
            {
                case Job.Build: return _buildDefinition == null;
                case Job.Repair: return _repairTarget == null || (!_repairTarget.IsTilted && !WorthRepairing(_repairTarget, 0.02f));
                case Job.Gun: return _gunTarget == null || _gunFired;
                case Job.Shop: return _shopItem == null || _shopDone;
                case Job.Upgrade: return _upgradeTarget == null || _upgradeTarget.IsMaxed || _upgradeTarget.Level != _upgradeFrom;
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
                bool toppled = building.IsToppled;
                if (!toppled && health >= difficulty.repairThreshold) continue;
                if (!toppled && !WorthRepairing(building, minRepairGain)) continue;

                bool isUrgent = IsUrgent(building);
                float score = health - (isUrgent ? 1f : 0f) - (toppled ? 0.6f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = building;
                    urgent = isUrgent;
                }
            }
            return best;
        }

        // Onarıma değer mi: kalıcı hasarın üstünde yeterli can kalmış, yapı ateş altında değil ve inci var
        bool WorthRepairing(Building building, float minGain)
        {
            if (building == null) return false;
            Health health = building.Health;
            if (health.RepairCap - health.Current < health.Max * minGain) return false;
            return repairer == null || repairer.Evaluate(building) == RepairBlock.None;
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
            if (job != Job.Upgrade) _upgradeTarget = null;
            if (job != Job.Shop) _shopItem = null;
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
                case Job.Upgrade:
                    RunUpgrade();
                    break;
                case Job.Shop:
                    RunShop();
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

        void StartShop(WeaponDefinition item)
        {
            _shopItem = item;
            _shopDone = false;
            SetJob(Job.Shop);
        }

        // Cephanelik'e git; varınca oyuncu gibi Bay Yengeç'ten al
        void RunShop()
        {
            Armory armory = Armory.Find(team);
            if (armory == null || _shopItem == null || armoryVisitor == null)
            {
                SetJob(Job.Idle);
                return;
            }
            Vector2 top = armory.Building.Top;
            pilot.GoTo(top + new Vector2(0f, workHeight));
            if (Mathf.Abs(pilot.Position.x - top.x) > 0.3f) return;
            armoryVisitor.TryBuy(_shopItem);
            _shopDone = true;
        }

        // Açılmamış ucuz silahlar önce; sonra kurulu silahların güçlendirmesi
        bool TryFindPurchase(out WeaponDefinition best)
        {
            best = null;
            Arsenal arsenal = Arsenal.Instance;
            if (arsenal == null || armoryVisitor == null || arsenal.Wallet == null || Armory.Find(team) == null) return false;
            int reserve = builder != null && builder.Planned != null ? builder.Planned.cost : 0;

            float bestScore = float.MinValue;
            foreach (WeaponDefinition weapon in arsenal.Weapons)
            {
                if (weapon == null) continue;
                int cost = arsenal.NextCost(team, weapon);
                if (cost < 0 || !arsenal.Wallet.CanAfford(team, cost + reserve + 10)) continue;
                int level = arsenal.Level(team, weapon);
                float score;
                if (level == 0) score = 2f - cost * 0.01f;
                else if (CountBuilt(weapon.building) > 0) score = 1.2f - level * 0.4f;
                else continue;
                score += UnityEngine.Random.value * 0.5f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = weapon;
                }
            }
            return best != null;
        }

        int CountBuilt(BuildingDefinition definition)
        {
            int count = 0;
            foreach (Building building in Building.All)
            {
                if (building.Team == team && building.Definition == definition) count++;
            }
            return count;
        }

        void StartUpgrade(Upgradable target)
        {
            _upgradeTarget = target;
            _upgradeFrom = target.Level;
            SetJob(Job.Upgrade);
        }

        // Yapının üstüne git; varınca oyuncu gibi yükselt
        void RunUpgrade()
        {
            if (_upgradeTarget == null) return;
            Vector2 top = _upgradeTarget.Building.Top;
            pilot.GoTo(top + new Vector2(0f, workHeight));
            if (upgrader == null || Mathf.Abs(pilot.Position.x - top.x) > 0.3f) return;
            if (!_upgradeTarget.CanAfford(upgrader.Wallet))
            {
                SetJob(Job.Idle);
                return;
            }
            upgrader.TryUpgrade(_upgradeTarget);
        }

        // Planlanan yapının parası ayrıldıktan sonra yetiyorsa, en değerli yükseltmeyi seçer
        bool TryFindUpgrade(out Upgradable best)
        {
            best = null;
            if (upgrader == null || upgrader.Wallet == null) return false;
            TeamWallet wallet = upgrader.Wallet;
            int reserve = builder != null && builder.Planned != null ? builder.Planned.cost : 0;

            float bestScore = float.MinValue;
            foreach (Upgradable candidate in Upgradable.All)
            {
                if (candidate == null || candidate.Building.Team != team || candidate.IsMaxed) continue;
                if (!wallet.CanAfford(team, candidate.NextCost + reserve)) continue;
                float score = UpgradeValue(candidate) - candidate.Level * 0.6f + UnityEngine.Random.value * 0.3f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best != null;
        }

        // Ekonomi önce: çiftlik ve şamandıra, sonra sandık, sonra kule, sonra diğerleri
        static float UpgradeValue(Upgradable upgradable)
        {
            var buoy = upgradable.GetComponent<Buoy>();
            if (buoy != null) return buoy.Stone != null ? 3f : -5f; // taşı kalmamış şamandırayı yükseltmek boşa para
            if (upgradable.GetComponent<PearlFarm>() != null) return 3f;
            if (upgradable.GetComponent<TreasureChest>() != null) return 2.5f;
            if (upgradable.GetComponent<ProjectileLauncher>() != null) return 2f;
            return 1f;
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
