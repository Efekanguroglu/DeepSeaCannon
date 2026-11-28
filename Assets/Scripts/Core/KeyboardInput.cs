using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CannonDeepSea.Core
{
    /// <summary>
    /// Klavye girdisi tek yerden: hareket (WASD / oklar), inşa (Boşluk), savuşturma (E), kalkan (G), onarım (Q basılı),
    /// yükseltme (F), cephanelik (C), inşa çarkı (Tab), yapı seçimi (1–0).
    /// </summary>
    public static class KeyboardInput
    {
        public static Vector2 Move
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                if (k == null) return Vector2.zero;
                float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                        - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                        - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
                return new Vector2(x, y);
#else
                return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
            }
        }

        public static bool BuildPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.spaceKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Space);
#endif
            }
        }

        /// <summary>Savuşturma tuşu (E) bu karede basıldı mı?</summary>
        public static bool ParryPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.eKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.E);
#endif
            }
        }

        /// <summary>Kaptan yeteneği tuşu (V) bu karede basıldı mı?</summary>
        public static bool AbilityPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.vKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.V);
#endif
            }
        }

        /// <summary>Menüye dönüş tuşu (M) bu karede basıldı mı?</summary>
        public static bool MenuPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.mKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.M);
#endif
            }
        }

        /// <summary>Diyalogda ilerleme (Boşluk / Enter / sol tık) bu karede basıldı mı?</summary>
        public static bool AdvancePressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                Mouse m = Mouse.current;
                return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) || (m != null && m.leftButton.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
#endif
            }
        }

        /// <summary>Kalkan güçlendirme tuşu (G) bu karede basıldı mı?</summary>
        public static bool ShieldPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.gKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.G);
#endif
            }
        }

        /// <summary>İnşa çarkı tuşu (Tab) basılı mı?</summary>
        public static bool BuildMenuHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.tabKey.isPressed;
#else
                return Input.GetKey(KeyCode.Tab);
#endif
            }
        }

        /// <summary>Yükseltme tuşu (F) bu karede basıldı mı?</summary>
        public static bool UpgradePressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.fKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F);
#endif
            }
        }

        /// <summary>Cephanelik tuşu (C) bu karede basıldı mı?</summary>
        public static bool ArmoryPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.cKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.C);
#endif
            }
        }

        /// <summary>Vazgeç tuşu (Esc) bu karede basıldı mı?</summary>
        public static bool CancelPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        /// <summary>Onarım tuşu (Q) basılı mı?</summary>
        public static bool RepairHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.qKey.isPressed;
#else
                return Input.GetKey(KeyCode.Q);
#endif
            }
        }

        public static bool RestartPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                return k != null && k.rKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.R);
#endif
            }
        }

        /// <summary>1–6 tuşlarından biri bu karede basıldıysa 0 tabanlı sırasını, basılmadıysa -1 döner.</summary>
        public static int SlotPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                if (k == null) return -1;
                if (k.digit1Key.wasPressedThisFrame) return 0;
                if (k.digit2Key.wasPressedThisFrame) return 1;
                if (k.digit3Key.wasPressedThisFrame) return 2;
                if (k.digit4Key.wasPressedThisFrame) return 3;
                if (k.digit5Key.wasPressedThisFrame) return 4;
                if (k.digit6Key.wasPressedThisFrame) return 5;
                if (k.digit7Key.wasPressedThisFrame) return 6;
                if (k.digit8Key.wasPressedThisFrame) return 7;
                if (k.digit9Key.wasPressedThisFrame) return 8;
                if (k.digit0Key.wasPressedThisFrame) return 9;
                return -1;
#else
                if (Input.GetKeyDown(KeyCode.Alpha0)) return 9;
                for (int i = 0; i < 9; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
                return -1;
#endif
            }
        }
    }
}
