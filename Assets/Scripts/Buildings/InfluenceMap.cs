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
        const int MaxSources = 32;

        static readonly int LeftSourcesId = Shader.PropertyToID("_LeftSources");
        static readonly int LeftCountId = Shader.PropertyToID("_LeftCount");
        static readonly int RightSourcesId = Shader.PropertyToID("_RightSources");
        static readonly int RightCountId = Shader.PropertyToID("_RightCount");
        static readonly int LeftColorId = Shader.PropertyToID("_LeftColor");
        static readonly int RightColorId = Shader.PropertyToID("_RightColor");

        [SerializeField] Color leftColor = new Color(0.35f, 0.78f, 1f, 1f);
        [SerializeField] Color rightColor = new Color(1f, 0.45f, 0.42f, 1f);

        Renderer _renderer;
        MaterialPropertyBlock _block;
        readonly Vector4[] _left = new Vector4[MaxSources];
        readonly Vector4[] _right = new Vector4[MaxSources];

        public Color ColorOf(Team team) => team == Team.Left ? leftColor : rightColor;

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

            int leftCount = 0, rightCount = 0;
            // Düzenleme modunda kayıt listesi boştur; sahnedeki yapıları doğrudan bul
            var buildings = Application.isPlaying
                ? Building.All
                : FindObjectsByType<Building>(FindObjectsInactive.Exclude);

            foreach (Building building in buildings)
            {
                float r = building.InfluenceRadius;
                if (r <= 0f) continue;
                var source = new Vector4(building.Center.x, building.Center.y, r, 0f);
                if (building.Team == Team.Left && leftCount < MaxSources) _left[leftCount++] = source;
                else if (building.Team == Team.Right && rightCount < MaxSources) _right[rightCount++] = source;
            }

            _renderer.GetPropertyBlock(_block);
            _block.SetVectorArray(LeftSourcesId, _left);
            _block.SetFloat(LeftCountId, leftCount);
            _block.SetVectorArray(RightSourcesId, _right);
            _block.SetFloat(RightCountId, rightCount);
            _block.SetColor(LeftColorId, leftColor);
            _block.SetColor(RightColorId, rightColor);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
