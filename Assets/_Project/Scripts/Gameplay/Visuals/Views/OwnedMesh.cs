using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Destroys a generated mesh together with its object; Unity does not.</summary>
    public sealed class OwnedMesh : MonoBehaviour
    {
        public Mesh Mesh { get; set; }

        private void OnDestroy()
        {
            VisualAssets.Destroy(Mesh);
        }
    }
}
