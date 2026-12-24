#if SQUASH_ANDROID_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.TextCore.Text;
namespace SquashClash.Runtime.App
{
    // TEMPORARY: is the font atlas on the GPU, or does the interface sample something else?
    internal sealed class AndroidProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("probe").AddComponent<AndroidProbe>();
        private IEnumerator Start()
        {
            Debug.Log($"[probe] api={SystemInfo.graphicsDeviceType} device={SystemInfo.graphicsDeviceName} version={SystemInfo.graphicsDeviceVersion} alpha8={SystemInfo.SupportsTextureFormat(TextureFormat.Alpha8)} slice={QualitySettings.asyncUploadTimeSlice}");
            foreach (var wait in new[] { 40f })
            {
                yield return new WaitForSecondsRealtime(wait);
                foreach (var font in System.Linq.Enumerable.Where(Resources.FindObjectsOfTypeAll<FontAsset>(), f => f.name.Contains("SDF")))
                {
                    var atlas = font.atlasTextures != null && font.atlasTextures.Length > 0 ? font.atlasTextures[0] : null;
                    if (atlas == null) { Debug.Log("[probe] " + font.name + " atlas=null"); continue; }
                    var target = RenderTexture.GetTemporary(256, 256, 0, RenderTextureFormat.ARGB32);
                    Graphics.Blit(atlas, target);
                    var before = RenderTexture.active; RenderTexture.active = target;
                    var copy = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                    copy.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); RenderTexture.active = before; RenderTexture.ReleaseTemporary(target);
                    int min = 255, max = 0; foreach (var p in copy.GetPixels32()) { min = Mathf.Min(min, p.a); max = Mathf.Max(max, p.a); }
                    Destroy(copy);
                    Debug.Log($"[probe] frame={Time.frameCount} t={Time.realtimeSinceStartup:0} {font.name} {atlas.width}x{atlas.height} {atlas.graphicsFormat} alpha={min}..{max} pending={Texture.streamingTexturePendingLoadCount}");
                }
            }
        }
    }
}
#endif
