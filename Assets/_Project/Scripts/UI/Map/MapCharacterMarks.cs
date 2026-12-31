using Novent.Gameplay.Shared.Visuals;

namespace Novent.UI.Map
{
    public static class MapCharacterMarks
    {
        private static readonly string[] s_icons =
        {
            "UI_Map_Self_Viet", "UI_Map_Self_Niamh", "UI_Map_Self_Jonas", "UI_Map_Self_Mei"
        };

        public static string Icon(string character) => s_icons[CharacterRoster.IndexOf(character)];
    }
}
