using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The fixed pictures of a space: hulls, posts, lamps, room furniture, props without a function.</summary>
    public sealed class SceneryView : TripView
    {
        private readonly List<ISpriteView> _pictures = new();

        public SceneryView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
        }

        protected override void OnEnter()
        {
            foreach (var piece in Kit.Settings.Scenery)
            {
                if (piece.SceneId == Scene.Id && Kit.TryGetArt(piece.ArtId, piece.State, out var art))
                {
                    var foot = art.HasAnchor ? art.Anchor : piece.Position;
                    var place = IsoView.PushBack(foot.ToWorld(piece.Height), piece.PushBack);
                    Add(piece.ArtId, piece.State, place, piece.IsLamp ? Color.white : Kit.SceneryTint(Scene.Id, piece.Position));
                }
            }
            foreach (var mark in Scene.Marks)
            {
                foreach (var look in Kit.Settings.Marks)
                {
                    if (look.Kind == mark.Kind)
                    {
                        var view = Add(look.ArtId, VisualStates.Default, mark.Position.ToWorld(), Kit.SceneryTint(Scene.Id, mark.Position));
                        view.SetFallbackSize(new Vector2(look.BoxSize.x, look.BoxSize.z), look.BoxSize.y);
                    }
                }
            }
        }

        protected override void OnLeave()
        {
            foreach (var picture in _pictures)
            {
                Kit.Scenery.Return(picture);
            }
            _pictures.Clear();
        }

        private ISpriteView Add(string artId, string state, Vector3 place, Color tint)
        {
            var view = Kit.Scenery.Rent();
            view.Show(artId, string.IsNullOrEmpty(state) ? VisualStates.Default : state);
            view.SetPosition(place.ToPlane(), place.y);
            view.SetTint(tint);
            _pictures.Add(view);
            return view;
        }
    }
}
