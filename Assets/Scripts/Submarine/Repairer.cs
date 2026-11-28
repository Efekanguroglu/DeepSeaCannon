using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Denizaltının onarım yeteneği. Hasarlı kendi yapısının üstündeyken onarım istenirse
    /// (oyuncu Q'yu basılı tutar, rakipte yapay zeka ister) yapıyı onarır.
    /// Kurallar RepairRules'tadır: inci harcar, ateş altında durur, kalıcı hasarı onaramaz.
    /// Onarırken denizaltı meşguldür: kule kullanamaz, inşa edemez. Tek denizaltı, tek iş.
    /// </summary>
    public sealed class Repairer : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;
        [SerializeField] RepairRules rules;
        [Tooltip("Boşsa denizaltının inşa bileşenindeki cüzdan kullanılır.")]
        [SerializeField] TeamWallet wallet;

        [Tooltip("Yapının kenarından yatayda bu kadar uzaktayken de onarır (birim).")]
        [SerializeField, Min(0f)] float horizontalRange = 0.6f;

        [Tooltip("Yapının en fazla bu kadar üstündeyken onarır (birim).")]
        [SerializeField, Min(0f)] float verticalRange = 8f;

        [Header("Geri bildirim")]
        [SerializeField] LineRenderer beam;
        [SerializeField] Color healColor = new Color(0.45f, 1f, 0.6f, 0.9f);
        [SerializeField] Color blockedColor = new Color(1f, 0.4f, 0.35f, 0.85f);


        SubmarineController _submarine;
        BuildController _builder;
        WeaponControl _weapons;

        public Team Team => team;
        public RepairRules Rules => rules;

        /// <summary>Menzildeki hasarlı kendi yapısı (yoksa null).</summary>
        public Building Target { get; private set; }

        /// <summary>Onarım isteniyor mu? Oyuncunun denizaltısında Q tuşundan okunur, rakipte yapay zeka ayarlar.</summary>
        public bool Requested { get; set; }

        /// <summary>Denizaltı onarımla meşgul mü? Meşgulken kule ve inşa kapalıdır.</summary>
        public bool IsRepairing => Requested && Target != null;

        /// <summary>Bu karede gerçekten can eklendi mi?</summary>
        public bool IsHealing { get; private set; }

        /// <summary>Denizaltı üstündeki ipucu satırı (yalnız oyuncuda; SubmarineHint gösterir).</summary>
        public string HintLine { get; private set; }
        public bool HintReady { get; private set; }

        /// <summary>Hedef neden onarılamıyor (onarılabiliyorsa None).</summary>
        public RepairBlock Block { get; private set; } = RepairBlock.Full;

        void Awake()
        {
            _submarine = GetComponent<SubmarineController>();
            _builder = GetComponent<BuildController>();
            _weapons = GetComponent<WeaponControl>();
            if (wallet == null && _builder != null) wallet = _builder.Wallet;
        }

        void Update()
        {
            bool player = _submarine == null || _submarine.PlayerControlled;
            if (player) Requested = KeyboardInput.RepairHeld;

            Target = FindTarget();
            Block = Evaluate(Target);
            IsHealing = false;
            if (Requested && Target != null && Block == RepairBlock.None) Repair(Target);
            if (Requested && Target != null && Target.IsTilted) Target.Straighten(45f, Time.deltaTime);

            bool busy = IsRepairing;
            if (_builder != null) _builder.Locked = busy;
            if (_weapons != null) _weapons.Locked = busy;

            UpdateBeam();
            HintLine = player ? HintText() : null;
            HintReady = Block == RepairBlock.None || (Target != null && Target.IsTilted);
        }

        void OnDisable()
        {
            Requested = false;
            Target = null;
            IsHealing = false;
            if (_builder != null) _builder.Locked = false;
            if (_weapons != null) _weapons.Locked = false;
            if (beam != null) beam.enabled = false;
            HintLine = null;
        }

        /// <summary>Bir yapı şu an bu denizaltıyla onarılabilir mi; değilse neden? Yapay zeka da bunu sorar.</summary>
        public RepairBlock Evaluate(Building building)
        {
            if (building == null || !building.Health.IsDamaged) return RepairBlock.Full;
            if (rules == null) return building.Health.CanBeRepaired ? RepairBlock.None : RepairBlock.Scarred;
            return rules.Check(building, team, wallet);
        }

        void Repair(Building building)
        {
            Health health = building.Health;
            float rate = rules != null ? rules.RateFor(building) : 12f;
            float amount = Mathf.Min(rate * Time.deltaTime, health.RepairCap - health.Current);
            if (amount <= 0f) return;

            if (rules != null && wallet != null)
            {
                float price = amount * rules.PearlsPerHealth(building);
                float available = wallet.GetExact(team);
                if (price > available)
                {
                    // Elde kalan inci kadar onar
                    amount *= available / price;
                    price = available;
                }
                if (price > 0f && !wallet.TrySpendExact(team, price))
                {
                    Block = RepairBlock.NoPearls;
                    return;
                }
            }

            IsHealing = health.Heal(amount) > 0f;
        }

        // Menzildeki hasarlı kendi yapılarından onarılabilir olanı, sonra en yakını seçer
        Building FindTarget()
        {
            Vector2 p = transform.position;
            Building best = null;
            float bestScore = float.MaxValue;

            foreach (Building building in Building.All)
            {
                if (building.Team != team || (!building.Health.IsDamaged && !building.IsTilted)) continue;

                Vector2 top = building.Top;
                float dx = Mathf.Abs(top.x - p.x) - building.Size.x * 0.5f;
                float dy = p.y - top.y;
                if (dx > horizontalRange || dy < -0.3f || dy > verticalRange) continue;

                float score = dy + (building.Health.CanBeRepaired ? 0f : 1000f);
                if (score < bestScore)
                {
                    best = building;
                    bestScore = score;
                }
            }
            return best;
        }

        void UpdateBeam()
        {
            if (beam == null) return;
            bool show = IsRepairing;
            beam.enabled = show;
            if (!show) return;

            beam.positionCount = 2;
            beam.SetPosition(0, transform.position);
            beam.SetPosition(1, Target.Top);

            // Onarırken yeşil ve dolu; engellenince ince, kırmızı ve kesik kesik
            Color c = IsHealing ? healColor : blockedColor;
            if (!IsHealing) c.a *= 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 9f));
            beam.startColor = c;
            beam.endColor = new Color(c.r, c.g, c.b, c.a * 0.6f);
            beam.widthMultiplier = (IsHealing ? 0.08f : 0.05f) + Mathf.Sin(Time.time * 18f) * 0.02f;
        }

        // Onarılabilir yapının üstündeyken tuşu hatırlatır; tuşa basıldığı halde onaramıyorsa nedenini söyler
        string HintText()
        {
            if (Target == null) return null;
            if (!Requested) return Block == RepairBlock.None ? "Q: Onar" : (Target.IsTilted ? "Q: Doğrult" : null);

            switch (Block)
            {
                case RepairBlock.UnderFire:
                    return "Ateş altında: " + Mathf.CeilToInt(rules != null ? rules.UnderFireRemaining(Target) : 0f) + " sn";
                case RepairBlock.NoPearls:
                    return "İnci yok";
                case RepairBlock.Scarred:
                    return "Kalıcı hasar";
                default:
                    return null;
            }
        }
    }
}
