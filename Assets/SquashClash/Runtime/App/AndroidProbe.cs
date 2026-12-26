#if SQUASH_ANDROID_PROBE
using UnityEngine;
using UnityEngine.Rendering;
namespace SquashClash.Runtime.App
{
    // TEMPORARY: the game runs at full speed and only one frame in 120 is drawn, to know whether the rival's faults come from the
    // emulator drawing 4 frames per second.
    internal sealed class AndroidProbe : MonoBehaviour
    {
        private float since;private int frames;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("probe").AddComponent<AndroidProbe>();
        private void Update()
        {
            OnDemandRendering.renderFrameInterval = 120;
            frames++;since+=Time.unscaledDeltaTime;
            if(since<10f)return;
            Debug.Log($"[probe] updates/s={frames/since:0.0}");since=0;frames=0;
        }
    }
}
#endif
