using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Kule ateş edince: namlu geri teper ve yerine yaylanır, ağızda kısa bir parlama ve kabarcık fışkırır.
    /// Oyuncunun kulesiyse kamera da hafifçe sarsılır.
    /// </summary>
    [RequireComponent(typeof(ProjectileLauncher))]
    public sealed class LauncherFeedback : MonoBehaviour
    {
        [Tooltip("Geri tepen namlu parçaları (namlu pivotunun içinde).")]
        [SerializeField] Transform[] barrel;
        [SerializeField, Min(0f)] float recoilDistance = 0.18f;
        [SerializeField, Min(0.01f)] float recoilTime = 0.22f;

        [Header("Ağız")]
        [SerializeField] ParticleSystem muzzleBubbles;
        [SerializeField, Min(0)] int muzzleBubbleCount = 10;
        [SerializeField] ParticleSystem muzzleFlash;

        [Header("Sarsıntı")]
        [SerializeField] Team playerTeam = Team.Left;
        [SerializeField, Range(0f, 1f)] float playerShake = 0.1f;

        ProjectileLauncher _launcher;
        Vector3[] _basePositions;
        float _recoil;

        /// <summary>Geri tepmenin kalan payı (1 → 0); test için.</summary>
        public float Recoil01 => _recoil;

        void Awake()
        {
            _launcher = GetComponent<ProjectileLauncher>();
            if (barrel == null) barrel = new Transform[0];
            _basePositions = new Vector3[barrel.Length];
            for (int i = 0; i < barrel.Length; i++)
            {
                if (barrel[i] != null) _basePositions[i] = barrel[i].localPosition;
            }
        }

        void OnEnable() => _launcher.Fired += OnFired;
        void OnDisable() => _launcher.Fired -= OnFired;

        void OnFired(ProjectileLauncher launcher, Projectile projectile)
        {
            _recoil = 1f;
            if (muzzleBubbles != null) muzzleBubbles.Emit(muzzleBubbleCount);
            if (muzzleFlash != null) muzzleFlash.Emit(1);
            if (launcher.Team == playerTeam) CameraShake.Shake(playerShake);
        }

        void LateUpdate()
        {
            if (_recoil <= 0f) return;

            _recoil = Mathf.Max(0f, _recoil - Time.deltaTime / recoilTime);
            float back = recoilDistance * _recoil * _recoil; // hızla geri, yumuşakça yerine
            for (int i = 0; i < barrel.Length; i++)
            {
                if (barrel[i] != null) barrel[i].localPosition = _basePositions[i] + Vector3.left * back;
            }
        }
    }
}
