using UnityEngine;
namespace SquashClash.Runtime.Tests
{
    // Test-only scope for a camera whose aspect a fixture overrides to match a render texture. Assigning Camera.aspect makes it a fixed
    // value: putting the old number back keeps it fixed, so the camera stops following its target and the next user of that camera
    // inherits the override. Restore returns an automatic aspect to automatic (ResetAspect) and a fixed one to its value.
    public readonly struct ZCameraAspect
    {
        private readonly UnityEngine.Camera camera;
        private readonly float previous;
        private readonly bool wasAutomatic;
        private ZCameraAspect(UnityEngine.Camera camera,float previous,bool wasAutomatic){this.camera=camera;this.previous=previous;this.wasAutomatic=wasAutomatic;}
        public static ZCameraAspect Override(UnityEngine.Camera camera,float aspect)
        {
            var scope=new ZCameraAspect(camera,camera.aspect,IsAutomatic(camera));
            camera.aspect=aspect;
            return scope;
        }
        public void Restore()
        {
            if(camera==null)return;
            if(wasAutomatic)camera.ResetAspect();else camera.aspect=previous;
        }
        private static bool IsAutomatic(UnityEngine.Camera camera)
        {
            var target=camera.targetTexture;
            float auto=target!=null?target.width/(float)target.height:camera.pixelWidth/(float)camera.pixelHeight;
            return Mathf.Approximately(camera.aspect,auto);
        }
    }
}
