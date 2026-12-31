using System;
using System.Globalization;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.UI.Screens
{
    /// <summary>Game text plus the way this game writes names, weights, numbers and times.</summary>
    public sealed class UiText
    {
        private const float GramsPerKilogram = 1000f;
        private const int SecondsPerMinute = 60;

        // Vietnamese decimals use a comma whatever the machine's language is.
        private static readonly NumberFormatInfo s_numbers = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };

        private static readonly StringComparer s_order = StringComparer.Create(new CultureInfo("vi-VN"), true);

        private readonly IGameText _text;

        public UiText(IGameText text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string Get(string key, params object[] args)
        {
            return _text.Get(key, args);
        }

        public string Get(TextRef text)
        {
            return _text.Get(text);
        }

        public bool Has(string key)
        {
            return _text.Has(key);
        }

        /// <summary>Why the answer is no; empty when it is yes.</summary>
        public string Reason(Verdict verdict)
        {
            return verdict.IsOk ? string.Empty : _text.Get(verdict.Reason);
        }

        /// <summary>Name of an item, tool, species or trade product (with its stars).</summary>
        public string Name(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return string.Empty;
            }
            var star = id.IndexOf(':');
            if (star >= 0)
            {
                var product = Name(id.Substring(0, star));
                var stars = id.Substring(star + 1);
                return stars == "0" ? Get("trade.product.dead", product) : Get("trade.product.stars", product, stars);
            }
            if (id.StartsWith(GameIds.ToolPrefix, StringComparison.Ordinal))
            {
                return Get("tool." + id);
            }
            if (id.StartsWith(GameIds.SpeciesPrefix, StringComparison.Ordinal) || id == GameIds.Boss)
            {
                return Get("creature." + id);
            }
            return Get("item." + id);
        }

        public string Name(in Specimen specimen)
        {
            return Get(specimen.IsLive ? "ui.specimen.live" : "ui.specimen.dead", Name(specimen.SpeciesId));
        }

        public string Room(string roomId)
        {
            return Get("room." + roomId);
        }

        /// <summary>At most two decimals: 1,25 kg.</summary>
        public string Weight(int grams)
        {
            return Get("ui.kg", Kilograms(grams));
        }

        public string Kilograms(int grams)
        {
            return Number(grams / GramsPerKilogram);
        }

        public string Number(float value)
        {
            return value.ToString("0.##", s_numbers);
        }

        public string Tally(int amount)
        {
            return Get("ui.tally", amount);
        }

        /// <summary>Whole seconds, rounded up so 0:00 only shows when the time is really over.</summary>
        public string Clock(float seconds)
        {
            return ClockMinutes(seconds) + ":" + ClockSeconds(seconds);
        }

        public int ClockMinutes(float seconds) => Mathf.Max(0, Mathf.CeilToInt(seconds)) / SecondsPerMinute;

        public string ClockSeconds(float seconds) => (Mathf.Max(0, Mathf.CeilToInt(seconds)) % SecondsPerMinute).ToString("00", s_numbers);

        /// <summary>Alphabetical order a Vietnamese reader expects, whatever the machine's language is.</summary>
        public static int Compare(string left, string right)
        {
            return s_order.Compare(left, right);
        }

        public string HaveNeed(int have, int need)
        {
            return Get("ui.have-need", have, need);
        }
    }
}
