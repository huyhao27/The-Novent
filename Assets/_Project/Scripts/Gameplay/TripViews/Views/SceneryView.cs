using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Shared.Expedition;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The fixed pictures of a space: hulls, posts, lamps, room furniture, props without a function.</summary>
    public sealed class SceneryView : TripView
    {
        private const string MarkArtId = "ENV-20/Beacon";
        private const string WallLampArtId = "ENV-20/Wall";
        private const string RoomCoreArtId = VisualIds.BossPartPrefix + "Core";
        // Enough to bring a glow in front of the painted lamp it belongs to, u.
        private const float GlowNearer = 2f;
        private const string TrumboSignArtId = "PORT_Sign";
        private const float DoorRim = 2.2f;
        private const string TrumboSignState = "trumbo";
        // On the back wall of the berth: CHO_BANG in render/canh-vip.mjs of web 164.
        private static readonly Vector2 s_trumboSign = new(-0.2f, 41.2f);

        private readonly List<ISpriteView> _pictures = new();
        private readonly List<Lamp> _lamps = new();
        private ISpriteView _roomCore;
        private DoorNumbers _door;
        private string _roomCoreState;

        public SceneryView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            // The picture of the chained boss holds the pillar it is wound around.
            _roomCore?.SetVisible(!Kit.IsBossCoiled && !(Kit.Game.Creatures.Boss is { Phase: 1 } && Kit.Game.Creatures.TryGet(GameIds.Boss, out _)));
            ShowRoomCore();
            var settings = Kit.Settings.Ambient;
            for (var i = 0; i < _lamps.Count; i++)
            {
                var lamp = _lamps[i];
                var isOn = !lamp.IsBlinking || Kit.IsSteady || BlinkMath.IsMarkOn(frame.Time);
                if (lamp.IsBlinking)
                {
                    lamp.Picture.Show(MarkArtId, isOn ? VisualStates.On : VisualStates.Off);
                }

                if (isOn && Kit.Comfort.HasLights && frame.Window.Contains(lamp.Foot, lamp.Height, settings.LampGlowRadius))
                {
                    var glow = settings.WarmGlow;
                    glow.a = settings.GlowAlpha;
                    Kit.Shapes.AddGlow(lamp.Bulb, settings.LampGlowRadius, glow);
                }
            }
        }

        protected override void OnEnter()
        {
            foreach (var piece in Kit.Settings.Scenery)
            {
                if (piece.SceneId == Scene.Id && !IsInPainting(piece.ArtId) && !IsOnDoor(piece) && Kit.TryGetArt(piece.ArtId, piece.State, out var art))
                {
                    var foot = art.HasAnchor ? art.Anchor : piece.Position;
                    var place = IsoView.PushBack(foot.ToWorld(piece.Height), piece.PushBack);
                    var view = Add(piece.ArtId, piece.State, place, piece.IsLamp ? Color.white : Kit.SceneryTint(Scene.Id, piece.Position));
                    if (piece.ArtId == RoomCoreArtId)
                    {
                        _roomCore = view;
                    }

                    if (piece.IsLamp)
                    {
                        _lamps.Add(new Lamp
                        {
                            Picture = view, IsBlinking = piece.ArtId == MarkArtId, Foot = foot, Height = piece.Height,
                            Bulb = IsoView.PushBack(
                                foot.ToWorld(piece.Height + Kit.Settings.Ambient.LampGlowLift), piece.PushBack - GlowNearer)
                        });
                        AddDeadLamps(piece);
                    }
                }
            }
            if (Scene.Id == SceneIds.Belt && Kit.Game.VipTrade is { HasTrumboSign: true })
            {
                // Lit by its own warm lamp (DEN_BANG in web 164).
                _lamps.Add(new Lamp
                {
                    Picture = Add(TrumboSignArtId, TrumboSignState, s_trumboSign.ToWorld(), Color.white), Foot = s_trumboSign, Height = 1f,
                    Bulb = IsoView.PushBack(s_trumboSign.ToWorld(1f), -GlowNearer)
                });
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

        // The south post of the airlock stood where the round door now lies; web 164 took it away.
        private bool IsOnDoor(SceneryPiece piece)
        {
            _door ??= DoorNumbers.Load(Kit.Game.Files);
            return Scene.Id == SceneIds.Belt && Vector2.Distance(piece.Position, _door.Position) < DoorRim;
        }

        protected override void OnLeave()
        {
            _roomCore?.SetVisible(true);
            _roomCore = null;
            _roomCoreState = null;
            foreach (var picture in _pictures)
            {
                Kit.Scenery.Return(picture);
            }
            _pictures.Clear();
            _lamps.Clear();
        }

        private void ShowRoomCore()
        {
            var state = BossLook.RoomCoreState(Kit.Game.Creatures.Boss?.RoomCoreAttack);
            if (_roomCore != null && state != _roomCoreState)
            {
                _roomCoreState = state;
                _roomCore.Show(RoomCoreArtId, Kit.HasStateArt(RoomCoreArtId, state) ? state : VisualStates.Default);
            }
        }

        // The painting of a room holds its floor and furniture; a second picture would cut what stands on it.
        private bool IsInPainting(string artId)
        {
            foreach (var zone in Scene.Zones)
            {
                if (artId.Length > zone.Id.Length && artId[zone.Id.Length] == '_'
                    && artId.StartsWith(zone.Id, StringComparison.Ordinal))
                {
                    return Kit.Paintings.Load(zone.Id) != null;
                }
            }

            return false;
        }

        // They hang on the same hull as the mark, so they are as far back.
        private void AddDeadLamps(in SceneryPiece mark)
        {
            if (mark.ArtId != MarkArtId || !Kit.HasArt(WallLampArtId, VisualStates.Off))
            {
                return;
            }

            foreach (var lamp in Kit.Settings.Ambient.DeadLamps)
            {
                Add(WallLampArtId, VisualStates.Off, IsoView.PushBack(lamp, mark.PushBack), Kit.SceneryTint(Scene.Id, lamp.ToPlane()));
            }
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

        private struct Lamp
        {
            public ISpriteView Picture;
            public bool IsBlinking;
            public Vector2 Foot;
            public float Height;
            public Vector3 Bulb;
        }
    }
}
