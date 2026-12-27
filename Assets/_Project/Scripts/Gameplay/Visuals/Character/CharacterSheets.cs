using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>The picture sheets of the player characters by name.</summary>
    public static class CharacterSheets
    {
        public static string IdOf(string characterId, CharacterSuit suit)
        {
            var isNiamh = characterId == VisualIds.CharacterNiamh;
            return suit == CharacterSuit.Station
                ? isNiamh ? "CHR_Niamh_StationSuit_Sheet" : "CHR_Viet_StationSuit_Sheet"
                : isNiamh ? "CHR_Niamh_SpaceSuit_Sheet" : "CHR_Viet_SpaceSuit_Sheet";
        }

        /// <summary>False when a sheet is missing; the caller then builds the stand-in body.</summary>
        public static bool TryCreate(VisualFactory factory, Transform parent, string characterId, out SheetCharacter figure)
        {
            figure = null;
            if (!factory.HasPicture(IdOf(characterId, CharacterSuit.Space)) || !factory.HasPicture(IdOf(characterId, CharacterSuit.Station)))
            {
                return false;
            }

            var go = new GameObject("Character");
            go.transform.SetParent(parent, false);
            figure = go.AddComponent<SheetCharacter>();
            figure.Build(factory, characterId);
            return true;
        }
    }
}
