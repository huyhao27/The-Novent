// Written from the Art table of web 164 (anh/ui/tau-hong.json); not edited by hand.
using System.Collections.Generic;

namespace Novent.Gameplay.TradeViews
{
    public static partial class ShipDamage
    {
        private const float SheetWidth = 1024f;
        private const float SheetHeight = 712f;

        /// <summary>Place on the sheet, then the shift from the top left corner of the ship's picture.</summary>
        private static readonly Dictionary<string, Cell> s_cells = new()
        {
            ["keo-xac"] = new(0, 0, 226, 228, 22, -48),
            ["ca-nha"] = new(228, 0, 213, 227, 22, -47),
            ["deo-bang"] = new(443, 0, 213, 212, 22, 7),
            ["nhat-vun"] = new(658, 0, 226, 206, 15, 3),
            ["TA01-pin-hong"] = new(0, 230, 232, 183, 27, 9),
            ["TA02-pin-hong"] = new(234, 230, 213, 173, 22, 7),
            ["TA02-pin-lanh"] = new(449, 230, 114, 147, 33, 56),
            ["TA02-day-hong"] = new(565, 230, 176, 137, 167, -47),
            ["TA01-day-hong"] = new(743, 230, 174, 135, 193, -43),
            ["TA01-pin-lanh"] = new(0, 415, 134, 121, 36, 43),
            ["TA01-va-hong"] = new(136, 415, 158, 116, 152, 108),
            ["TA01-cap-lanh"] = new(296, 415, 153, 110, 231, -57),
            ["TA02-cap-lanh"] = new(451, 415, 153, 110, 207, -61),
            ["TA01-cap-hong"] = new(606, 415, 151, 109, 233, -57),
            ["TA02-cap-hong"] = new(759, 415, 151, 109, 209, -61),
            ["TA01-nhiet-hong"] = new(0, 538, 118, 108, 20, 82),
            ["TA02-va-hong"] = new(120, 538, 145, 106, 134, 100),
            ["TA01-nhiet-lanh"] = new(267, 538, 88, 93, 29, 92),
            ["TA02-nhiet-hong"] = new(357, 538, 107, 81, 21, 97),
            ["TA01-te-hong"] = new(466, 538, 159, 76, 46, 72),
            ["TA02-nhiet-lanh"] = new(627, 538, 91, 70, 23, 108),
            ["TA01-day-lanh"] = new(720, 538, 102, 67, 234, -7),
            ["TA02-day-lanh"] = new(824, 538, 102, 67, 210, -11),
            ["TA02-te-hong"] = new(0, 648, 125, 64, 59, 74),
            ["TA01-loc-hong"] = new(127, 648, 67, 55, 54, 85),
            ["TA01-loc-lanh"] = new(196, 648, 42, 48, 63, 87),
            ["TA01-va-lanh"] = new(240, 648, 56, 48, 155, 105),
            ["TA02-va-lanh"] = new(298, 648, 51, 46, 137, 95),
            ["TA02-loc-hong"] = new(351, 648, 55, 43, 68, 86),
            ["TA02-loc-lanh"] = new(408, 648, 36, 37, 74, 88),
        };
    }
}
