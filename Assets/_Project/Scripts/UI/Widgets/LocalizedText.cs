using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Widgets
{
    /// <summary>A fixed label of a prefab, by text key.</summary>
    [RequireComponent(typeof(ThemedText))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string _key;

        private void Start()
        {
            if (Services.TryGet(out IGameText text))
            {
                GetComponent<ThemedText>().Set(text.Get(_key));
            }
        }
    }
}
