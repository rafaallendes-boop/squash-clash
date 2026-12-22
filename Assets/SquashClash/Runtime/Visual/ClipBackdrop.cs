using System;
using SquashClash.Core.Court;
using SquashClash.Runtime.Court;
using UnityEngine;
using UnityEngine.Rendering;

namespace SquashClash.Runtime.Visual
{
    // RAL-212: the scenery around the panorama, only drawn in the clip (view only): the clip's low 9:16 camera sees below, above and beside it.
    // A separate piece, not part of the court, so the live court's mesh and draw calls do not change.
    internal sealed class ClipBackdrop : IDisposable
    {
        private readonly GameObject item;
        private readonly Mesh mesh;

        public ClipBackdrop(CourtView court, CourtDimensions d)
        {
            mesh = new CobreClub(CourtPalette.For(court.Theme)).Backdrop(d);
            item = new GameObject("Clip backdrop", typeof(MeshFilter), typeof(MeshRenderer));
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = court.SceneryMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        public void Dispose()
        {
            if (item != null) UnityEngine.Object.Destroy(item);
            if (mesh != null) UnityEngine.Object.Destroy(mesh);
        }
    }
}
