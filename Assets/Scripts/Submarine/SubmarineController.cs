using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Komuta denizaltısının hareketi: yumuşak hızlanma ve yavaşlama, ekran sınırında kalma,
    /// görselde hafif suda süzülme ve hareket yönüne eğilme.
    /// MoveInput herkese açıktır; rakip yapay zeka da aynı yolu kullanacak.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class SubmarineController : MonoBehaviour
    {
        [SerializeField] bool playerControlled = true;

        [Header("Hareket")]
        [SerializeField, Min(0f)] float maxSpeed = 6f;
        [SerializeField, Min(0f)] float acceleration = 20f;
        [SerializeField, Min(0f)] float deceleration = 12f;
        [SerializeField] Camera viewCamera;
        [Tooltip("Ekran kenarından en az bu kadar içeride kalır (birim).")]
        [SerializeField] Vector2 screenPadding = new Vector2(0.9f, 0.8f);

        [Header("Görsel")]
        [SerializeField] Transform visual;
        [SerializeField, Min(0f)] float bobAmplitude = 0.08f;
        [SerializeField, Min(0f)] float bobFrequency = 0.8f;
        [SerializeField, Min(0f)] float maxTilt = 8f;

        Rigidbody2D _body;
        Vector2 _input;
        float _facing = 1f;
        Vector3 _visualBasePosition;

        public bool PlayerControlled { get => playerControlled; set => playerControlled = value; }
        public Vector2 MoveInput { get => _input; set => _input = Vector2.ClampMagnitude(value, 1f); }
        public Vector2 Velocity => _body.linearVelocity;

        /// <summary>Hız çarpanı (örneğin rakibin zorluk seviyesi için). 1: normal hız.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            if (visual != null) _visualBasePosition = visual.localPosition;
        }

        void Update()
        {
            if (playerControlled) MoveInput = KeyboardInput.Move;
            AnimateVisual();
        }

        void FixedUpdate()
        {
            Vector2 target = _input * maxSpeed * SpeedMultiplier;
            float rate = _input.sqrMagnitude > 0.01f ? acceleration : deceleration;
            Vector2 velocity = Vector2.MoveTowards(_body.linearVelocity, target, rate * Time.fixedDeltaTime);
            _body.linearVelocity = KeepOnScreen(velocity);
        }

        Vector2 KeepOnScreen(Vector2 velocity)
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null || !viewCamera.orthographic) return velocity;

            float halfHeight = viewCamera.orthographicSize;
            float halfWidth = halfHeight * viewCamera.aspect;
            Vector2 c = viewCamera.transform.position;
            Vector2 p = _body.position;
            float minX = c.x - halfWidth + screenPadding.x, maxX = c.x + halfWidth - screenPadding.x;
            float minY = c.y - halfHeight + screenPadding.y, maxY = c.y + halfHeight - screenPadding.y;

            if ((p.x <= minX && velocity.x < 0f) || (p.x >= maxX && velocity.x > 0f)) velocity.x = 0f;
            if ((p.y <= minY && velocity.y < 0f) || (p.y >= maxY && velocity.y > 0f)) velocity.y = 0f;

            if (p.x < minX || p.x > maxX || p.y < minY || p.y > maxY)
                _body.position = new Vector2(Mathf.Clamp(p.x, minX, maxX), Mathf.Clamp(p.y, minY, maxY));

            return velocity;
        }

        void AnimateVisual()
        {
            if (visual == null) return;

            Vector2 v = _body.linearVelocity;
            if (Mathf.Abs(v.x) > 0.2f) _facing = Mathf.Sign(v.x);

            float bob = Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
            visual.localPosition = _visualBasePosition + new Vector3(0f, bob, 0f);

            // Öne doğru giderken burun hafifçe aşağı eğilir
            float tilt = -Mathf.Clamp(v.x / Mathf.Max(maxSpeed, 0.01f), -1f, 1f) * maxTilt;
            visual.localRotation = Quaternion.Euler(0f, 0f, tilt);

            Vector3 scale = visual.localScale;
            visual.localScale = new Vector3(_facing * Mathf.Abs(scale.x), scale.y, scale.z);
        }
    }
}
