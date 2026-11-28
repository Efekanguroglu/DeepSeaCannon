using System.Collections;
using System.IO;
using UnityEngine;

namespace CannonDeepSea.DebugTools
{
    /// <summary>
    /// Demo kaydı: oyun ekranını belli aralıklarla küçültüp JPG kare olarak yazar (proje kökünde Captures/…).
    /// Kareler sonradan videoya dönüştürülür. Yalnız geliştirme içindir; sahneye elle ya da koddan eklenir.
    /// </summary>
    public sealed class DemoRecorder : MonoBehaviour
    {
        [SerializeField] string folder = "Captures/Demo";
        [Tooltip("Gerçek zamanda kaç saniyede bir kare.")]
        [SerializeField, Min(0.05f)] float interval = 0.25f;
        [SerializeField, Min(160)] int width = 1280;

        int _frame;
        public int Frames => _frame;

        public void Configure(string targetFolder, float seconds, int pixels)
        {
            folder = targetFolder;
            interval = seconds;
            width = pixels;
        }

        IEnumerator Start()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, folder);
            Directory.CreateDirectory(path);
            var wait = new WaitForEndOfFrame();
            while (enabled)
            {
                yield return new WaitForSecondsRealtime(interval);
                yield return wait;
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                int height = Mathf.RoundToInt(width * shot.height / (float)shot.width);
                var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(shot, rt);
                var small = new Texture2D(width, height, TextureFormat.RGB24, false);
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                small.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                small.Apply();
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(Path.Combine(path, "kare_" + _frame.ToString("0000") + ".jpg"), small.EncodeToJPG(85));
                Destroy(shot);
                Destroy(small);
                _frame++;
            }
        }
    }
}
