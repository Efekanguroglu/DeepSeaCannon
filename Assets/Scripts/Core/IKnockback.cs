using UnityEngine;

namespace CannonDeepSea.Core
{
    /// <summary>Kendi hareketini kendisi süren ama patlamayla savrulabilen cisim (denizaltı).</summary>
    public interface IKnockback
    {
        /// <summary>Anlık savrulma hızı ekler; zamanla söner.</summary>
        void Knock(Vector2 velocity);
    }
}
