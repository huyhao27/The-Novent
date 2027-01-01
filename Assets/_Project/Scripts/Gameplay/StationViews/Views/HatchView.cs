using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// The lid in the roof of the airlock that someone leaves and comes home through (web 164, veTrongNap):
    /// a far rim, leaves, steam from the floor, a near rim and two lights.
    /// </summary>
    public sealed class HatchView : IDisposable
    {
        private const float PixelsPerUnit = 108f;
        private const int Frames = 12;
        private const float SteamRadius = 0.57f;

        // The standing place between lid and floor, station coordinates.
        private static readonly Vector2 s_floor = new(3.9f, 3.8f);

        private readonly IVisualCatalog _catalog;
        private readonly List<FlatPicture> _made = new();
        private readonly FlatPicture _roomGlow;
        private readonly FlatPicture _back;
        private readonly FlatPicture _leaves;
        private readonly FlatPicture _front;
        private readonly FlatPicture _lamps;
        private readonly SteamJets _steam;

        public HatchView(IVisualCatalog catalog, Transform parent, Shader shader)
        {
            _catalog = catalog;
            _roomGlow = Make("Hatch Room Glow", parent, shader, true, DrawOrder.Actors - 4);
            _back = Make("Hatch Back", parent, shader, false, DrawOrder.Actors - 3);
            _leaves = Make("Hatch Leaves", parent, shader, false, DrawOrder.Actors - 2);
            _steam = new SteamJets(catalog, parent, shader, SteamRadius, DrawOrder.Actors - 1, DrawOrder.Actors + 1);
            _front = Make("Hatch Front", parent, shader, false, DrawOrder.Actors + 2);
            _lamps = Make("Hatch Lamps", parent, shader, true, DrawOrder.Actors + 3);
        }

        /// <returns>How high the one going through stands, u; 0 outside a cut.</returns>
        public float Refresh()
        {
            if (!(TripCut.Playing is { } cut && cut.Hatch is { } hatch))
            {
                Hide();
                return 0f;
            }
            // Layers are placed around the station's own origin, as the web cuts them.
            var origin = -IsoView.ToScreen(s_floor);
            Show(_roomGlow, "HATCH_RoomGlow", origin, new Vector4(244f, 816f, 562f, 617f), hatch.Orange);
            Show(_back, "HATCH_Rim_Back", origin, new Vector4(166f, 738f, 346f, 123f), hatch.Lid);
            // Drawn at half the size of the sheet, its middle 7 px right of and 615 px above the origin.
            var half = FlatPicture.Around(188f - 14f, 133f + 1230f, 376f, 266f, PixelsPerUnit * 2f);
            half.position += origin;
            _leaves.Show(Picture("HATCH_Iris_Sheet"), s_floor, half,
                FlatPicture.DoorFrame(Mathf.RoundToInt(hatch.Open * (Frames - 1))), hatch.Lid);
            _steam.Show(s_floor, cut.Time, hatch.Steam);
            Show(_front, "HATCH_Rim_Front", origin, new Vector4(116f, 615f, 244f, 86f), hatch.Lid);
            Show(_lamps, "HATCH_Lamps", origin, new Vector4(104f, 697f, 222f, 159f), hatch.Orange * hatch.Lid);
            return hatch.Height;
        }

        public void Dispose()
        {
            foreach (var picture in _made)
            {
                picture.Dispose();
            }
            _steam.Dispose();
        }

        private void Hide()
        {
            foreach (var picture in _made)
            {
                picture.Hide();
            }
            _steam.Hide();
        }

        private void Show(FlatPicture picture, string id, Vector2 origin, Vector4 cut, float alpha)
        {
            var screen = FlatPicture.Around(cut.x, cut.y, cut.z, cut.w, PixelsPerUnit);
            screen.position += origin;
            picture.Show(Picture(id), s_floor, screen, alpha);
        }

        private Sprite Picture(string id)
        {
            return _catalog.TryGet(id, VisualStates.Default, out var entry) ? entry.Sprite : null;
        }

        private FlatPicture Make(string name, Transform parent, Shader shader, bool isAdded, int order)
        {
            var picture = new FlatPicture(name, parent, shader, isAdded, order, true);
            _made.Add(picture);
            return picture;
        }
    }
}
