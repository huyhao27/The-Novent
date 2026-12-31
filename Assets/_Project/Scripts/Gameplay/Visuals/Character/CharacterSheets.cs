using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>The picture sheets of the player characters by name.</summary>
    public static class CharacterSheets
    {
        public static string IdOf(string characterId, CharacterSuit suit)
        {
            var name = CharacterRoster.IndexOf(characterId) switch
            {
                1 => "Niamh",
                2 => "Jonas",
                3 => "Mei",
                _ => "Viet"
            };
            return "CHR_" + name + (suit == CharacterSuit.Station ? "_StationSuit_Sheet" : "_SpaceSuit_Sheet");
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
