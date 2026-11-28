using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CannonDeepSea.Levels
{
    /// <summary>
    /// Test aracı: F1 bir sonraki haritaya, Shift+F1 bir öncekine geçer (Tab inşa çarkına ait).
    /// </summary>
    public sealed class DebugMapCycler : MonoBehaviour
    {
        [SerializeField] MapLoader loader;
        [SerializeField] MapCatalog catalog;

        void Update()
        {
            if (loader == null || catalog == null || catalog.maps.Count == 0) return;

#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f1Key.wasPressedThisFrame) return;
            bool backwards = keyboard.shiftKey.isPressed;
#else
            if (!Input.GetKeyDown(KeyCode.F1)) return;
            bool backwards = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            Step(backwards ? -1 : 1);
        }

        public void Step(int direction)
        {
            int count = catalog.maps.Count;
            int index = Mathf.Max(0, catalog.maps.IndexOf(loader.Current));
            index = ((index + direction) % count + count) % count;
            loader.Load(catalog.maps[index]);
        }
    }
}
