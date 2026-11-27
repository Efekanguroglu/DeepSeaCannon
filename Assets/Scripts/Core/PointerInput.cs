using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CannonDeepSea.Core
{
    /// <summary>
    /// Fare girdisini tek bir yerden okur.
    /// Projede yeni Input System açık; eski Input Manager'a geçilirse de çalışır.
    /// </summary>
    public static class PointerInput
    {
        public static bool PrimaryPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        public static bool SecondaryPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(1);
#endif
            }
        }

        public static bool PrimaryHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
                return Input.GetMouseButton(0);
#endif
            }
        }

        public static bool PrimaryReleasedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#else
                return Input.GetMouseButtonUp(0);
#endif
            }
        }

        
public static Vector2 ScreenPosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }

        /// <summary>İmlecin dünya koordinatı (ortografik kamera için).</summary>
        public static Vector2 WorldPosition(Camera camera)
        {
            if (camera == null) camera = Camera.main;
            if (camera == null) return Vector2.zero;

            Vector3 screen = ScreenPosition;
            screen.z = Mathf.Abs(camera.transform.position.z);
            return camera.ScreenToWorldPoint(screen);
        }
    }
}
