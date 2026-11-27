using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CannonDeepSea.Levels
{
    /// <summary>
    /// Test aracı: Tab bir sonraki haritaya, Shift+Tab bir öncekine geçer.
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
            if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame) return;
            bool backwards = keyboard.shiftKey.isPressed;
#else
            if (!Input.GetKeyDown(KeyCode.Tab)) return;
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
