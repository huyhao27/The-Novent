using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Loads painted places when a stage needs them. The pictures leave memory with the scene that drew them.
    /// </summary>
    public sealed class PaintedLibrary
    {
        private const string Folder = "Painted/";

        private readonly Dictionary<string, ResourceRequest> _requests = new();
        private readonly Dictionary<string, PaintedPlace> _places = new();

        /// <summary>Begins loading in the background.</summary>
        public void Request(string id)
        {
            if (!_places.ContainsKey(id) && !_requests.ContainsKey(id))
            {
                _requests[id] = Resources.LoadAsync<PaintedPlace>(Folder + id);
            }
        }

        /// <summary>Whether this painting's resource request has resolved, including an absent painting.</summary>
        public bool IsReady(string id)
        {
            Request(id);
            return _places.ContainsKey(id) || _requests[id].isDone;
        }

        /// <returns>False while loading and when the place has no painting.</returns>
        public bool TryGet(string id, out PaintedPlace place)
        {
            if (!_places.TryGetValue(id, out place))
            {
                Request(id);
                if (!_requests[id].isDone)
                {
                    return false;
                }

                place = (PaintedPlace)_requests[id].asset;
                _requests.Remove(id);
                _places[id] = place;
            }

            return place != null;
        }

        /// <summary>Waits for the place. Null when it has no painting.</summary>
        public PaintedPlace Load(string id)
        {
            if (!_places.TryGetValue(id, out var place))
            {
                place = Resources.Load<PaintedPlace>(Folder + id);
                _places[id] = place;
                _requests.Remove(id);
            }

            return place;
        }
    }
}
