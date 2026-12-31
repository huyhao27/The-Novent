using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    public static class CharacterRoster
    {
        public const int Count = 4;

        public static string At(int index) => index switch
        {
            1 => VisualIds.CharacterNiamh,
            2 => VisualIds.CharacterJonas,
            3 => VisualIds.CharacterMei,
            _ => VisualIds.CharacterViet
        };

        public static byte IndexOf(string id) => id switch
        {
            VisualIds.CharacterNiamh => 1,
            VisualIds.CharacterJonas => 2,
            VisualIds.CharacterMei => 3,
            _ => 0
        };

        public static string OfPlayer(INetSession session, ICharacterChoice choice, PlayerId player)
        {
            if (session is ICharacterAssignments assignments && assignments.TryGetCharacter(player, out var id))
            {
                return id;
            }
            return session != null && player == session.LocalPlayer && choice != null
                ? choice.LocalCharacterId : VisualIds.CharacterViet;
        }

        public static Color32 AccentOf(string id) => IndexOf(id) switch
        {
            1 => new Color32(0xD6, 0x30, 0x9B, 255),
            2 => new Color32(0x1F, 0xB5, 0xD6, 255),
            3 => new Color32(0xD8, 0xE2, 0x1F, 255),
            _ => new Color32(0xF2, 0x6B, 0x1D, 255)
        };
    }
}
