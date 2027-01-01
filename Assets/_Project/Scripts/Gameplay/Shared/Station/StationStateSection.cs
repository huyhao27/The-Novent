using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.Station
{
    public sealed class StationStateSection<TService>
    {
        private readonly Func<string> _capture;
        private readonly Action<string> _apply;

        private StationStateSection(Func<string> capture, Action<string> apply)
        {
            _capture = capture;
            _apply = apply;
        }

        public static StationStateSection<TService> Create<T>(Func<T> capture, Action<T> apply) where T : class
        {
            return new StationStateSection<TService>(() => JsonUtility.ToJson(capture()),
                json => apply(string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<T>(json)));
        }

        public string Capture() => _capture();

        public void Apply(string json) => _apply(json);
    }
}
