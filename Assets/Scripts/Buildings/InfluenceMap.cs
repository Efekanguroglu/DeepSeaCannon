using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Takımların etki alanı: her yapı kendi çevresinde bir daire kadar alan sağlar,
    /// takımın alanı bu dairelerin birleşimidir. Yapılar yalnızca kendi alanına kurulabilir.
    /// Alanı takım renginde bir katman olarak çizer (Influence Overlay shader'ı).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Renderer))]
    public sealed class InfluenceMap : MonoBehaviour
    {
        const int MaxSources = 64;

        static readonly int SourcesId = Shader.PropertyToID("_Sources");
        static readonly int SourceCountId = Shader.PropertyToID("_SourceCount");
        static readonly int TeamColorsId = Shader.PropertyToID("_TeamColors");

        [SerializeField] Color leftColor = new Color(0.35f, 0.78f, 1f, 1f);
        [SerializeField] Color rightColor = new Color(1f, 0.45f, 0.42f, 1f);
        [SerializeField] Color thirdColor = new Color(0.45f, 0.92f, 0.55f, 1f);
        [SerializeField] Color fourthColor = new Color(1f, 0.80f, 0.32f, 1f);
        [SerializeField] Color fifthColor = new Color(0.78f, 0.58f, 1f, 1f);

        Renderer _renderer;
        MaterialPropertyBlock _block;
        readonly Vector4[] _sources = new Vector4[MaxSources];
        readonly Vector4[] _colors = new Vector4[Teams.Count];

        public Color ColorOf(Team team)
        {
            switch (team)
            {
                case Team.Left: return leftColor;
                case Team.Right: return rightColor;
                case Team.Third: return thirdColor;
                case Team.Fourth: return fourthColor;
                default: return fifthColor;
            }
        }

        /// <summary>Nokta, takımın etki alanının içinde mi?</summary>
        public bool Contains(Team team, Vector2 point)
        {
            foreach (Building building in Building.All)
            {
                float r = building.InfluenceRadius;
                if (building.Team != team || r <= 0f) continue;
                if ((building.Center - point).sqrMagnitude <= r * r) return true;
            }
            return false;
        }

        void LateUpdate()
        {
            if (_renderer == null) _renderer = GetComponent<Renderer>();
            if (_block == null) _block = new MaterialPropertyBlock();

            int count = 0;
            // Düzenleme modunda kayıt listesi boştur; sahnedeki yapıları doğrudan bul
            var buildings = Application.isPlaying
                ? Building.All
                : FindObjectsByType<Building>(FindObjectsInactive.Exclude);

            foreach (Building building in buildings)
            {
                float r = building.InfluenceRadius;
                if (r <= 0f || count >= MaxSources) continue;
                _sources[count++] = new Vector4(building.Center.x, building.Center.y, r, (int)building.Team);
            }
            for (int i = 0; i < Teams.Count; i++) _colors[i] = ColorOf((Team)i);

            _renderer.GetPropertyBlock(_block);
            _block.SetVectorArray(SourcesId, _sources);
            _block.SetFloat(SourceCountId, count);
            _block.SetVectorArray(TeamColorsId, _colors);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
