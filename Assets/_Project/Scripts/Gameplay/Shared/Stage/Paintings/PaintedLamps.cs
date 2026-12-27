using System;
using System.Text.RegularExpressions;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>A lamp is painted apart from the piece of furniture it hangs on, and goes dark together with it.</summary>
    public static class PaintedLamps
    {
        private static readonly Regex s_lampPrefix = new Regex("^Đèn (và màn )?");
        private static readonly Regex s_roomPrefix = new Regex("^ph-[^_]+_", RegexOptions.IgnoreCase);

        /// <summary>What a lamp and its furniture have in common in their names. For the builder.</summary>
        public static string KeyOf(string name)
        {
            var key = name.Substring(name.LastIndexOf('|') + 1);
            return s_roomPrefix.Replace(s_lampPrefix.Replace(key, ""), "").ToLowerInvariant();
        }

        /// <summary>For every piece that is a lamp: the pieces it hangs on. Null = always lit.</summary>
        public static int[][] HoldersOf(PaintedPiece[] pieces)
        {
            var holders = new int[pieces.Length][];
            for (var i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].Layer != PaintedLayer.Glow || string.IsNullOrEmpty(pieces[i].Key))
                {
                    continue;
                }

                var key = pieces[i].Key;
                var found = Array.FindAll(Numbers(pieces.Length), j => pieces[j].Layer == PaintedLayer.Standing && pieces[j].Key == key);
                holders[i] = found.Length > 0 ? found : null;
            }

            return holders;
        }

        public static bool IsLit(int[] holders, PaintedPiece[] pieces, Func<PaintedPiece, bool> filter)
        {
            if (holders == null || filter == null)
            {
                return true;
            }

            foreach (var holder in holders)
            {
                if (filter(pieces[holder]))
                {
                    return true;
                }
            }

            return false;
        }

        private static int[] Numbers(int count)
        {
            var numbers = new int[count];
            for (var i = 0; i < count; i++)
            {
                numbers[i] = i;
            }

            return numbers;
        }
    }
}
