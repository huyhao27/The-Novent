using System.Collections.Generic;
using System.Text;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Player;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>What one trip cost and brought, for the balance report.</summary>
    internal sealed class TripLog
    {
        private readonly List<string> _notes = new();

        public float LowestOxygen { get; private set; } = float.MaxValue;

        public float LastOxygen { get; private set; }

        public float OxygenLostToHits { get; set; }

        public int Hits { get; set; }

        public int Caches { get; set; }

        public int Mined { get; set; }

        public TripResult Result { get; set; }

        public int CargoGrams { get; set; }

        public void Watch(IFlyer flyer)
        {
            LastOxygen = flyer.Oxygen;
            if (flyer.Oxygen < LowestOxygen)
            {
                LowestOxygen = flyer.Oxygen;
            }
        }

        public void Note(string text)
        {
            _notes.Add(text);
        }

        public string Describe()
        {
            var text = new StringBuilder();
            text.Append($"{Result.Outcome} after {Result.Seconds:0}s, Oxy left {LastOxygen:0} (lowest {LowestOxygen:0}), ");
            text.Append($"{Hits} hits -{OxygenLostToHits:0}, caches {Caches}, nodes {Mined}, cargo {CargoGrams / 1000f:0.0}kg: ");
            foreach (var item in Result.Items)
            {
                text.Append($"{item.ItemId}x{item.Quantity} ");
            }
            foreach (var specimen in Result.Specimens)
            {
                text.Append($"{specimen.SpeciesId}*{(specimen.IsLive ? specimen.Stars : 0)} ");
            }
            foreach (var note in _notes)
            {
                text.Append("| ").Append(note).Append(' ');
            }
            return text.ToString();
        }
    }
}
