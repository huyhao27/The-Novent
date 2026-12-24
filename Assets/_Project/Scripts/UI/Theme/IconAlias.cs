using System;
using UnityEngine;

namespace Novent.UI.Theme
{
    /// <summary>Shows one content id with the art of another, e.g. a live specimen of a species.</summary>
    [Serializable]
    public struct IconAlias
    {
        public string Id;

        [Tooltip("Id to look up in the visual catalog instead.")]
        public string ArtId;

        public IconAlias(string id, string artId)
        {
            Id = id;
            ArtId = artId;
        }
    }
}
