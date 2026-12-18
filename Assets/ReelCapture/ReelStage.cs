using System.Collections;
using System.IO;
using SquashClash.Core.Court;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SquashClash.ReelCapture
{
    // Capture-only stage: the real court of the Main scene with every gameplay behaviour switched off.
    // Ball, players and effects are props posed by hand, so nothing here touches physics or the game.
    internal sealed class ReelStage
    {
        public const int Width = 1080, Height = 1920, Fps = 60;
        public UnityEngine.Camera Camera;
        public Transform Root, Ball, Halo;
        private RenderTexture target;
        private Texture2D image;
        private Material courtMaterial;
        private string directory, metrics;
        private int frame;
        private Vector3 gamePosition;
        private Quaternion gameRotation;
        private float gameFov;

        public IEnumerator Boot(string output)
        {
            directory = output;
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
            Directory.CreateDirectory(directory);
            Random.InitState(5);
            if (AppBootstrap.Instance != null) { Object.Destroy(AppBootstrap.Instance.gameObject); yield return null; }
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null; yield return null;
            var app = AppBootstrap.Instance;
            app.GetComponent<ResumeOverlay>().Continue();
            app.SetCourtTheme(CourtThemeId.Noche);
            yield return null; yield return null;
            metrics = app.Metrics?.CurrentFilePath;
            Camera = UnityEngine.Camera.main;
            gamePosition = Camera.transform.position; gameRotation = Camera.transform.rotation; gameFov = Camera.fieldOfView;
            var liveBall = Object.FindFirstObjectByType<BallView>();
            var ballMesh = liveBall.GetComponent<MeshFilter>().sharedMesh;
            var ballMaterial = liveBall.GetComponent<MeshRenderer>().sharedMaterial;
            var liveHalo = liveBall.transform.Find("Halo");
            var court = Object.FindFirstObjectByType<CourtView>();
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (behaviour.GetType().Namespace != null && behaviour.GetType().Namespace.StartsWith("SquashClash"))
                    behaviour.enabled = false;
            var geometry = court.transform.Find("Geometry");
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!renderer.transform.IsChildOf(geometry)) renderer.enabled = false;
                else if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_CrowdMotion"))
                    courtMaterial = renderer.sharedMaterial;
            }
            Root = new GameObject("Reel props").transform;
            Ball = VisualKit.Part("Reel ball", Root, ballMesh, ballMaterial).transform;
            if (liveHalo != null)
            {
                Halo = VisualKit.Part("Halo", Ball, liveHalo.GetComponent<MeshFilter>().sharedMesh,
                    liveHalo.GetComponent<MeshRenderer>().sharedMaterial).transform;
                Halo.localScale = Vector3.one * BallView.OutlineScale;
            }
            target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            target.Create();
            Camera.targetTexture = target;
            Camera.aspect = Width / (float)Height;
            image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        }

        public CharacterView Athlete(string name, bool human)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(Root, false);
            var view = new GameObject("Figure").AddComponent<CharacterView>();
            view.transform.SetParent(anchor, false);
            view.Initialize(human, human ? CharacterView.HumanPalette : CharacterView.RivalPalette);
            view.enabled = false;
            return view;
        }

        // The pose the game itself uses, behind the court.
        public void LookAsGame(float zoom, float pitch)
        {
            Camera.transform.SetPositionAndRotation(gamePosition, gameRotation * Quaternion.Euler(pitch, 0, 0));
            Camera.fieldOfView = gameFov * zoom;
        }

        public void Look(Vector3 from, Vector3 at, float fov)
        {
            Camera.transform.position = from;
            Camera.transform.LookAt(at);
            Camera.fieldOfView = fov;
        }

        // x: breathing clock, y: how much of the crowd reacts, z: age of the reaction, w: standing.
        public void Crowd(float time, float participation, float age) =>
            courtMaterial?.SetVector("_CrowdMotion", new Vector4(Mathf.Repeat(time, 2), participation, Mathf.Min(age, 4), 1));

        public IEnumerator Shoot()
        {
            if (Halo != null) Halo.rotation = Camera.transform.rotation;
            yield return null;
            var previous = RenderTexture.active;
            var resolved = RenderTexture.GetTemporary(Width, Height, 0);
            Graphics.Blit(target, resolved);
            RenderTexture.active = resolved;
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(resolved);
            File.WriteAllBytes(Path.Combine(directory, (frame++).ToString("0000") + ".jpg"), image.EncodeToJPG(97));
        }

        public IEnumerator Shutdown()
        {
            Camera.targetTexture = null;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(image);
            Object.Destroy(Root.gameObject);
            if (AppBootstrap.Instance != null) Object.Destroy(AppBootstrap.Instance.gameObject);
            yield return null;
            if (metrics != null && File.Exists(metrics)) File.Delete(metrics);
        }
    }
}
