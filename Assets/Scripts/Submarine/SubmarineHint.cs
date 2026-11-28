using System.Text;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Denizaltının üstündeki kısa ipuçları ("E: Savuştur", "Q: Onar", "G: Kalkanı güçlendir", "F: Yükselt (16)"). Yalnız oyuncunun denizaltısında görünür.
    /// Satırları onarım ve yükseltme bileşenlerinden toplar; yapılabilecekler açık, yapılamayanlar kırmızımsı yazılır.
    /// </summary>
    public sealed class SubmarineHint : MonoBehaviour
    {
        [SerializeField] TextMesh text;
        [SerializeField] Color readyColor = new Color(0.85f, 1f, 0.9f, 1f);
        [SerializeField] Color blockedColor = new Color(1f, 0.62f, 0.55f, 1f);

        Repairer _repairer;
        Upgrader _upgrader;
        ArmoryVisitor _armory;
        Parry _parry;
        ShieldBooster _shield;
        readonly StringBuilder _builder = new StringBuilder();

        void Awake()
        {
            _repairer = GetComponent<Repairer>();
            _upgrader = GetComponent<Upgrader>();
            _armory = GetComponent<ArmoryVisitor>();
            _parry = GetComponent<Parry>();
            _shield = GetComponent<ShieldBooster>();
        }

        void LateUpdate()
        {
            if (text == null) return;
            _builder.Length = 0;
            if (_parry != null) Append(_parry.HintLine, _parry.HintReady);
            if (_repairer != null) Append(_repairer.HintLine, _repairer.HintReady);
            if (_shield != null) Append(_shield.HintLine, _shield.HintReady);
            if (_upgrader != null) Append(_upgrader.HintLine, _upgrader.HintReady);
            if (_armory != null) Append(_armory.HintLine, true);

            bool show = _builder.Length > 0;
            if (text.gameObject.activeSelf != show) text.gameObject.SetActive(show);
            if (!show) return;

            text.text = _builder.ToString();
            text.transform.rotation = Quaternion.identity;
        }

        void Append(string line, bool ready)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (_builder.Length > 0) _builder.Append('\n');
            _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(ready ? readyColor : blockedColor)).Append('>');
            _builder.Append(line).Append("</color>");
        }
    }
}
