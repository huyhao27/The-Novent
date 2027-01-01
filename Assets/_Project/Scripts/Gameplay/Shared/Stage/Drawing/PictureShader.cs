using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The shader of pictures laid over the scene; in Resources, so that builds have it.</summary>
    public static class PictureShader
    {
        private static Shader s_shader;

        public static Shader Get()
        {
            return s_shader != null ? s_shader : s_shader = Resources.Load<Shader>("PictureOverlay");
        }
    }
}
