using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Açı ve güçle mermi fırlatır (Torpido Kulesi'nin silahı).
    /// Oyuncu kontrolündeyken: fareyle nişan al, sol tuşa basılı tutarak güç topla, bırakınca ateşle.
    /// Hangi kulenin oyuncu kontrolünde olduğuna denizaltıdaki WeaponControl karar verir.
    /// Fire() herkese açıktır; rakip yapay zeka da aynı metodu kullanacak.
    /// </summary>
    public sealed class ProjectileLauncher : MonoBehaviour, CannonDeepSea.Buildings.IUpgradeHandler
    {
        static readonly List<ProjectileLauncher> s_all = new List<ProjectileLauncher>();

        /// <summary>Sahnedeki tüm atıcılar.</summary>
        public static IReadOnlyList<ProjectileLauncher> All => s_all;

        static readonly float[] s_rateScale = { 1f, 1f, 1f, 1f, 1f };
        static readonly float[] s_rateUntil = { -1f, -1f, -1f, -1f, -1f };

        /// <summary>Takımın kulelerinin dolma süresi çarpanı (kaptan yeteneği etkinken 1'den küçük).</summary>
        public static float TeamCooldownScale(Team team) => Time.time < s_rateUntil[(int)team] ? s_rateScale[(int)team] : 1f;

        /// <summary>Bir süre takımın tüm kulelerini hızlandırır; dolmakta olanların kalan süresi de kısalır.</summary>
        public static void BoostTeamFireRate(Team team, float scale, float seconds)
        {
            s_rateScale[(int)team] = Mathf.Clamp(scale, 0.05f, 1f);
            s_rateUntil[(int)team] = Time.time + seconds;
            foreach (ProjectileLauncher launcher in s_all)
                if (launcher != null && launcher.Team == team) launcher._cooldownTimer *= s_rateScale[(int)team];
        }

        /// <summary>
        /// Bu noktadaki denizaltının kullanabileceği, takımının en yakın kulesi (yoksa null).
        /// Aynı anda yalnızca bir kule kullanılır; oyuncu da rakip de bu kurala uyar.
        /// </summary>
        public static ProjectileLauncher ClosestOperable(Team team, Vector2 operatorPosition, WeaponReach reach)
        {
            ProjectileLauncher best = null;
            float bestDistance = float.MaxValue;
            foreach (ProjectileLauncher launcher in s_all)
            {
                if (launcher.IsToppled || launcher.IsStunned) continue; // devrik ya da şoklu kule kullanılamaz
                if (launcher.Team != team) continue;
                Vector2 origin = launcher.Origin;
                if (!reach.Contains(operatorPosition, origin)) continue;

                float distance = (origin - operatorPosition).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = launcher;
                    bestDistance = distance;
                }
            }
            return best;
        }

        [Header("Bağlantılar")]
        [Tooltip("Boş bırakılırsa sahnedeki savaş alanı kullanılır.")]
        [SerializeField] Battlefield battlefield;
        [SerializeField] Projectile projectilePrefab;
        [SerializeField] ProjectileData projectileData;
        [SerializeField] Transform barrelPivot;
        [SerializeField] LineRenderer aimLine;
        [SerializeField] Camera viewCamera;

        [Header("Takım")]
        [Tooltip("Atıcı bir yapının parçasıysa takım o yapıdan alınır.")]
        [SerializeField] Team team = Team.Left;

        [Header("Atış")]
        [SerializeField, Min(0f)] float minSpeed = 4f;
        [SerializeField, Min(0f)] float maxSpeed = 16f;
        [Tooltip("Gücün sıfırdan tama dolma süresi (sn).")]
        [SerializeField, Min(0.05f)] float chargeTime = 1.2f;
        [Tooltip("İki atış arası bekleme (sn).")]
        [SerializeField, Min(0f)] float cooldown = 0.6f;
        [Tooltip("Merminin çıktığı noktanın namlu merkezine uzaklığı.")]
        [SerializeField, Min(0f)] float muzzleDistance = 0.9f;

        [Header("Oyuncu kontrolü")]
        [SerializeField] bool playerControlled;
        [SerializeField, Min(0f)] float aimLineMinLength = 0.6f;
        [SerializeField, Min(0f)] float aimLineMaxLength = 3f;

        Building _building;
        Vector2 _aim = new Vector2(1f, 1f).normalized;
        float _charge;
        bool _charging;
        float _cooldownTimer;

        public Team Team => _building != null ? _building.Team : team;
        public Vector2 AimDirection => _aim;
        public float Charge01 => _charge;
        /// <summary>Kule devrilmiş mi (yan yatmış kuleler ateş edemez).</summary>
        public bool IsToppled => _building != null && _building.IsToppled;

        /// <summary>Ateşe hazır mı: bekleme bitti ve kule devrik değil.</summary>
        public bool IsStunned => _building != null && _building.IsStunned;
        public bool IsReady => _cooldownTimer <= 0f && (_building == null || (!_building.IsToppled && !_building.IsStunned));

        float _baseCooldown = -1f;

        /// <summary>Yükseltme: her seviye atışlar arası bekleme %20 kısalır.</summary>
        public void ApplyLevel(int level)
        {
            if (_baseCooldown < 0f) _baseCooldown = cooldown;
            cooldown = _baseCooldown * Mathf.Pow(0.8f, Mathf.Max(0, level - 1));
        }
        public Vector2 Origin => barrelPivot != null ? (Vector2)barrelPivot.position : (Vector2)transform.position;
        public float MinSpeed => minSpeed;
        public float MaxSpeed => maxSpeed;
        public float MuzzleDistance => muzzleDistance;

        [Tooltip("Nişan biçimi: kavisli (açı + güç), düz (lazer) ya da kendiliğinden (atom).")]
        [SerializeField] AimMode aimMode = AimMode.Ballistic;

        public AimMode Mode => aimMode;
        public ProjectileData ProjectileData => projectileData;
        public Projectile ProjectilePrefab => projectilePrefab;

        /// <summary>Merminin çıktığı nokta (namlu ağzı).</summary>
        public Vector2 MuzzlePosition => Muzzle;

        /// <summary>Her atışta: kule ve fırlattığı mermi (geri tepme, ağız efekti bunu dinler).</summary>
        public event System.Action<ProjectileLauncher, Projectile> Fired;

        /// <summary>Herhangi bir kule ateş edince (ses için).</summary>
        public static event System.Action<ProjectileLauncher, Projectile> AnyFired;
        public Battlefield Battlefield => battlefield;

        /// <summary>Gücün (0–1) karşılık geldiği çıkış hızı.</summary>
        public float SpeedFor(float power01) => Mathf.Lerp(minSpeed, maxSpeed, Mathf.Clamp01(power01));

        /// <summary>Çıkış hızının karşılık geldiği güç (0–1).</summary>
        public float PowerFor(float speed) => Mathf.InverseLerp(minSpeed, maxSpeed, speed);

        /// <summary>Namluyu bir yöne çevirir (ateş etmeden). Rakip nişan alırken kullanır.</summary>
        public void Aim(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f) _aim = direction.normalized;
        }

        public bool PlayerControlled
        {
            get => playerControlled;
            set
            {
                playerControlled = value;
                if (!value) { _charging = false; _charge = 0f; }
            }
        }

        Vector2 Muzzle => Origin + _aim * muzzleDistance;

        void Awake()
        {
            _building = GetComponentInParent<Building>();
            if (battlefield == null) battlefield = FindAnyObjectByType<Battlefield>();
            // Namlu başta haritanın ortasına doğru bakar
            if (battlefield != null && transform.position.x > battlefield.Bounds.center.x) _aim = new Vector2(-1f, 1f).normalized;
            if (aimMode == AimMode.Automatic) _aim = Vector2.up;
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
            if (playerControlled) HandlePlayerInput();
            UpdateVisuals();
        }

        void HandlePlayerInput()
        {
            // Atom: nişan yok; tıklayınca fırlar ve kendi başına bir yere düşer
            if (aimMode == AimMode.Automatic)
            {
                _aim = Vector2.up;
                if (IsReady && PointerInput.PrimaryPressedThisFrame) Fire(Vector2.up, 1f);
                return;
            }

            Vector2 toPointer = PointerInput.WorldPosition(viewCamera) - Origin;
            if (toPointer.sqrMagnitude > 0.0001f) _aim = toPointer.normalized;

            // Lazer: güç yok, tıklayınca imlecin yönüne
            if (aimMode == AimMode.Direct)
            {
                _charge = 1f;
                if (IsReady && PointerInput.PrimaryPressedThisFrame) Fire(_aim, 1f);
                return;
            }

            if (!_charging && IsReady && PointerInput.PrimaryPressedThisFrame)
            {
                _charging = true;
                _charge = 0f;
            }

            if (!_charging) return;

            _charge = Mathf.Min(1f, _charge + Time.deltaTime / chargeTime);
            if (PointerInput.PrimaryReleasedThisFrame || !PointerInput.PrimaryHeld)
            {
                _charging = false;
                Fire(_aim, _charge);
            }
        }

        /// <summary>Verilen yön ve güçle (0–1) bir mermi fırlatır. Bekleme süresindeyse false döner.</summary>
public bool Fire(Vector2 direction, float power01) => Fire(direction, power01, out _);

        /// <summary>Verilen yön ve güçle (0–1) bir mermi fırlatır ve mermiyi verir. Bekleme süresindeyse false döner.</summary>
        public bool Fire(Vector2 direction, float power01, out Projectile projectile)
        {
            projectile = null;
            if (!IsReady || projectilePrefab == null || projectileData == null) return false;
            if (direction.sqrMagnitude < 0.0001f) return false;

            _aim = direction.normalized;
            projectile = Instantiate(projectilePrefab, Muzzle, Quaternion.identity);
            if (Arsenal.Instance != null && _building != null)
            {
                projectile.DamageMultiplier = Arsenal.Instance.DamageMultiplier(Team, _building.Definition);
                projectile.Level = Arsenal.Instance.LevelFor(Team, _building.Definition);
            }
            projectile.Launch(_aim * SpeedFor(power01), projectileData, battlefield, Team);
            _cooldownTimer = cooldown * TeamCooldownScale(Team);
            _charge = 0f;
            Fired?.Invoke(this, projectile);
            AnyFired?.Invoke(this, projectile);
            return true;
        }

        void UpdateVisuals()
        {
            float angle = Mathf.Atan2(_aim.y, _aim.x) * Mathf.Rad2Deg;
            if (barrelPivot != null) barrelPivot.rotation = Quaternion.Euler(0f, 0f, angle);

            if (aimLine == null) return;
            aimLine.enabled = playerControlled;
            if (!playerControlled) return;

            float length = Mathf.Lerp(aimLineMinLength, aimLineMaxLength, _charge);
            aimLine.positionCount = 2;
            aimLine.SetPosition(0, Muzzle);
            aimLine.SetPosition(1, Muzzle + _aim * length);

            // Dolum sırasında beyazdan turuncuya; beklemedeyken soluk gri
            Color c = IsReady
                ? Color.Lerp(new Color(1f, 1f, 1f, 0.7f), new Color(1f, 0.45f, 0.2f, 1f), _charge)
                : new Color(0.7f, 0.7f, 0.75f, 0.3f);
            aimLine.startColor = c;
            aimLine.endColor = new Color(c.r, c.g, c.b, 0f);
        }
    }
}
