using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>Lets any feature's views draw without referencing the Visuals assembly.</summary>
    public interface IVisualFactory
    {
        ISpriteView CreateSprite(Transform parent);

        ISheetView CreateSheet(Transform parent);

        IShapeDecal CreateDecal(Transform parent);

        /// <param name="characterId">A VisualIds character id; its prefab override wins over the built-in body.</param>
        /// <param name="accent">Suit stripe colour that tells players apart.</param>
        ICharacterVisual CreateCharacter(Transform parent, string characterId, Color accent);

        /// <summary>
        /// Builds every static solid under one object, merged by chunk and texture. Doors are
        /// skipped because they open: build each with CreateSolid.
        /// </summary>
        GameObject CreateSolids(IReadOnlyList<MapSolid> solids, Transform parent);

        /// <summary>One solid on its own, so it can be hidden later.</summary>
        GameObject CreateSolid(MapSolid solid, Transform parent);
    }
}
