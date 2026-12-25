using UnityEngine;
using UnityEngine.Rendering;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Makes the pieces painted pictures are drawn with.</summary>
    public static class PaintedRenderer
    {
        private const string DepthPass = "SRPDefaultUnlit";

        private static readonly int s_sourceBlend = Shader.PropertyToID("_SourceBlend");
        private static readonly int s_targetBlend = Shader.PropertyToID("_TargetBlend");
        private static readonly int s_isGlow = Shader.PropertyToID("_IsGlow");

        /// <param name="writesDepth">What is drawn later is hidden behind it.</param>
        public static Material CreateMaterial(Shader shader, BlendMode source, BlendMode target, bool writesDepth, bool isGlow, int queue)
        {
            var material = new Material(shader) { renderQueue = queue };
            material.SetFloat(s_sourceBlend, (float)source);
            material.SetFloat(s_targetBlend, (float)target);
            material.SetFloat(s_isGlow, isGlow ? 1f : 0f);
            material.SetShaderPassEnabled(DepthPass, writesDepth);
            return material;
        }

        public static MeshRenderer Create(string name, Transform parent, Mesh mesh)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }
    }
}
