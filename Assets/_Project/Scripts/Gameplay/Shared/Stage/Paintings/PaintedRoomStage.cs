using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Painted places laid over one another. The caller names a slot for each and says every frame how much of it
    /// shows. When the painting of a slot changes, the old one fades away over the new one.
    /// </summary>
    public sealed class PaintedRoomStage : IDisposable
    {
        private const float FadeSeconds = 0.3f;
        // Sorting orders of one band of flat pictures; a place has fewer than half of this.
        private const int BandSize = 40;
        // Web 164 (tram/ve.mjs): these lie flat over the hub, half faded they read as a stripe.
        private static readonly string[] s_lateWalls = { "vách nam", "trụ và vách nam" };
        private const string BaseFloorMark = "nền";

        private readonly PaintedLibrary _library;
        private readonly Transform _parent;
        private readonly Dictionary<string, Slot> _slots = new();
        private readonly List<View> _views = new();

        public PaintedRoomStage(PaintedLibrary library, Transform parent)
        {
            _library = library;
            _parent = parent;
#if UNITY_EDITOR
            s_current = this;
#endif
        }

        /// <summary>Pieces of the places to leave out; set before the first Put. Null = all show.</summary>
        public Func<PaintedPiece, bool> Filter { get; set; }

        /// <summary>The painting of a slot; null = none.</summary>
        public PaintedPlace PlaceOf(string slot)
        {
            return _slots.TryGetValue(slot, out var found) ? found.Current?.Place : null;
        }

        /// <param name="order">Where the flat pictures of this slot lie among the others.</param>
        /// <param name="fades">False = a new painting replaces the old one at once.</param>
        public void Put(string slot, string placeId, in PaintedShares shares, in PaintedOrder order, bool fades)
        {
            if (!_slots.TryGetValue(slot, out var found))
            {
                _slots[slot] = found = new Slot();
            }

            if (found.PlaceId != placeId)
            {
                found.Leaving?.Picture.Hide();
                found.Leaving = fades ? found.Current : null;
                if (!fades)
                {
                    found.Current?.Picture.Hide();
                }

                found.PlaceId = placeId;
                found.Current = ViewOf(slot, placeId, order);
                found.Fade = 1f;
                // Over the new one while it goes.
                found.Leaving?.Lie(order, BandSize / 2);
                found.Current?.Lie(order, 0);
            }

            found.Shares = shares;
        }

        /// <summary>Every painting of which at least this much shows.</summary>
        public void CollectShown(List<PaintedPlace> into, float minShare)
        {
            into.Clear();
            foreach (var slot in _slots.Values)
            {
                if (slot.Current != null && slot.Shares.Inside >= minShare)
                {
                    into.Add(slot.Current.Place);
                }
            }
        }

        public void Refresh(in ViewWindow window, float time, float deltaTime, bool hasGlow, bool isCalm, bool isSteady)
        {
            foreach (var slot in _slots.Values)
            {
                slot.Current?.Refresh(window, time, slot.Shares, hasGlow, isCalm, isSteady);
                if (slot.Leaving == null)
                {
                    continue;
                }

                slot.Fade = isCalm ? 0f : slot.Fade - deltaTime / FadeSeconds;
                var shares = slot.Shares;
                var alpha = Mathf.Max(0f, slot.Fade);
                shares.Inside *= alpha;
                shares.SouthWalls *= alpha;
                shares.Outside *= alpha;
                slot.Leaving.Refresh(window, time, shares, hasGlow, isCalm, isSteady);
                slot.Leaving = slot.Fade > 0f ? slot.Leaving : null;
            }
        }

        public void Dispose()
        {
            foreach (var view in _views)
            {
                view.Picture.Dispose();
            }

            _views.Clear();
            _slots.Clear();
        }

        private View ViewOf(string slot, string placeId, in PaintedOrder order)
        {
            foreach (var view in _views)
            {
                if (view.Slot == slot && view.PlaceId == placeId)
                {
                    return view;
                }
            }

            var place = _library.Load(placeId);
            if (place == null)
            {
                return null;
            }

            var made = new View(slot, placeId, new PaintedView(place, _parent, 0) { Filter = Filter });
            _views.Add(made);
            return made;
        }

#if UNITY_EDITOR
        private static PaintedRoomStage s_current;

        // To read in Play mode with two rooms open.
        [UnityEditor.MenuItem("Novent/Debug/Log Painting Memory")]
        private static void LogMemory()
        {
            var textures = new HashSet<Texture2D>();
            var shown = new HashSet<Texture2D>();
            var names = new List<string>();
            foreach (var view in s_current?._views ?? new List<View>())
            {
                var isShown = view.Picture.IsShown;
                if (isShown)
                {
                    names.Add(view.PlaceId);
                }

                foreach (var piece in view.Picture.Place.Pieces)
                {
                    if (piece.Texture != null)
                    {
                        textures.Add(piece.Texture);
                        if (isShown)
                        {
                            shown.Add(piece.Texture);
                        }
                    }
                }
            }

            Debug.Log($"Paintings shown: {string.Join(", ", names)} = {Megabytes(shown):F1} MB; " +
                $"all built views: {Megabytes(textures):F1} MB.");
        }

        private static float Megabytes(HashSet<Texture2D> textures)
        {
            var bytes = 0L;
            foreach (var texture in textures)
            {
                bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture);
            }

            return bytes / (1024f * 1024f);
        }
#endif

        private sealed class Slot
        {
            public string PlaceId;
            public View Current;
            public View Leaving;
            public float Fade;
            public PaintedShares Shares;
        }

        private sealed class View
        {
            private PaintedShares _shares;

            public View(string slot, string placeId, PaintedView picture)
            {
                Slot = slot;
                PlaceId = placeId;
                Picture = picture;
                picture.Share = ShareOf;
            }

            public string Slot { get; }

            public string PlaceId { get; }

            public PaintedView Picture { get; }

            public PaintedPlace Place => Picture.Place;

            public void Lie(PaintedOrder order, int offset)
            {
                Picture.SetOrder(piece => piece.Layer == PaintedLayer.Outside ? order.OutsideBand
                    : piece.Key != null && piece.Key.EndsWith(BaseFloorMark, StringComparison.Ordinal) ? order.BaseBand
                    : order.FloorBand, BandSize, order.StandingBias);
                if (offset != 0)
                {
                    Picture.ShiftFlat(offset);
                }
            }

            public void Refresh(in ViewWindow window, float time, in PaintedShares shares, bool hasGlow, bool isCalm, bool isSteady)
            {
                _shares = shares;
                if (shares.Outside <= 0f && shares.Inside <= 0f)
                {
                    Picture.Hide();
                    return;
                }

                Picture.Refresh(window, time, 1f, hasGlow, isCalm, isSteady, null, Vector2.zero);
            }

            private float ShareOf(PaintedPiece piece)
            {
                if (piece.Layer == PaintedLayer.Outside)
                {
                    return _shares.Outside;
                }

                if (piece.Key != null)
                {
                    foreach (var wall in s_lateWalls)
                    {
                        if (piece.Key.StartsWith(wall, StringComparison.Ordinal))
                        {
                            return _shares.SouthWalls;
                        }
                    }
                }

                return _shares.Inside;
            }
        }
    }
}
