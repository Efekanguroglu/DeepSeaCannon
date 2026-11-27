using System;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Bir kuleyi kullanabilmek için denizaltının ne kadar yakında olması gerektiği.
    /// Oyuncu da rakip de aynı kurala uyar.
    /// </summary>
    [Serializable]
    public sealed class WeaponReach
    {
        [Tooltip("Kulenin namlusundan yatayda en fazla bu kadar uzakta (birim).")]
        [Min(0f)] public float horizontal = 2.2f;

        [Tooltip("Namlunun en fazla bu kadar altında (birim).")]
        [Min(0f)] public float below = 1f;

        [Tooltip("Namlunun en fazla bu kadar üstünde (birim).")]
        [Min(0f)] public float above = 9f;

        /// <summary>Bu noktadaki denizaltı, namlusu launcherOrigin'de olan kuleyi kullanabilir mi?</summary>
        public bool Contains(Vector2 operatorPosition, Vector2 launcherOrigin)
        {
            float dx = Mathf.Abs(launcherOrigin.x - operatorPosition.x);
            float dy = operatorPosition.y - launcherOrigin.y;
            return dx <= horizontal && dy >= -below && dy <= above;
        }
    }
}
