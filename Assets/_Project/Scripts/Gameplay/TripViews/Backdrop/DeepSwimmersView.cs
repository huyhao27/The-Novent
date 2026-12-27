using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Outlines of schools passing behind the painted belt, and once in a trip of Scrapmaw near its portal. They
    /// fade wherever a real animal or an attack is, so nobody takes one for the other.
    /// </summary>
    public sealed class DeepSwimmersView : TripView
    {
        // Before the camera's nearest solid, as the front pieces of the paintings.
        private const float FrontDepth = -38f;
        private const float OverPainting = 0.5f;
        private const float FirstGain = 4f / 3f;
        private const string Moth = "DL-G01";
        private const string Ray = "DL-G02";
        private static readonly string s_calm = VisualStates.OfMood(CreatureMood.Calm);

        private readonly AmbientSettings _settings;
        private readonly DeepSchools _schools;
        private readonly BackdropLayer[] _layers;
        private readonly LayerCoverage _areas;
        private readonly List<Vector3> _real = new();
        private LayerPictures[] _pictures;
        private bool _hasBossPassed;
        private bool _isStartled;
        private float _time;

        public DeepSwimmersView(TripViewKit kit)
            : base(kit)
        {
            _settings = kit.Settings.Ambient;
            _schools = new DeepSchools(_settings.DeepSwimmers);
            _areas = kit.Layers.CoverageOf("L2");
            _layers = new BackdropLayer[_settings.DeepSwimmers.Length];
            for (var i = 0; i < _layers.Length; i++)
            {
                if (!_settings.DeepSwimmers[i].IsInFront)
                {
                    _layers[i] = new BackdropLayer(kit.Settings.Backdrop, kit.Layers, _settings.DeepSwimmers[i].LayerId == "L2" ? 0 : 1);
                }
            }

            EventBus<PlayerDashedEvent>.Subscribe(HandleDashed);
            EventBus<ToolFiredEvent>.Subscribe(HandleFired);
        }

        public override void Refresh(in TripFrame frame)
        {
            if (_pictures == null || Scene.Id != SceneIds.Belt)
            {
                return;
            }

            _time += frame.DeltaTime;
            var scene = new DeepScene
            {
                Focus = frame.Window.Focus, HalfView = frame.Window.HalfView, Area = Mathf.Max(0, _areas.AreaAt(frame.Window.Focus.x)),
                IsBusy = IsBusy(), IsCalm = Kit.Comfort.IsMotionReduced, Share = Mathf.Min(1f, Kit.Comfort.DustShare), Gaps = Kit.Gaps
            };
            _schools.Step(scene, frame.DeltaTime);
            SendBoss(scene);
            if (_isStartled && !scene.IsCalm)
            {
                _schools.Scatter(IsoView.ToScreen(Kit.LocalPosition - scene.Focus), scene.Focus, _settings.DeepScatterRange);
            }

            _isStartled = false;
            CollectReal(frame);
            for (var kind = 0; kind < _pictures.Length; kind++)
            {
                _pictures[kind].Begin();
                foreach (var school in _schools.Schools)
                {
                    if (school.Kind == kind)
                    {
                        Draw(school, frame);
                    }
                }

                _pictures[kind].End();
            }
        }

        public override void Dispose()
        {
            EventBus<PlayerDashedEvent>.Unsubscribe(HandleDashed);
            EventBus<ToolFiredEvent>.Unsubscribe(HandleFired);
            for (var i = 0; _pictures != null && i < _pictures.Length; i++)
            {
                _pictures[i].Dispose();
            }
        }

        protected override void OnEnter()
        {
            var place = Scene.Id == SceneIds.Belt ? Kit.Paintings.Load(PaintedIds.Channels) : null;
            if (_pictures != null || place == null)
            {
                return;
            }

            _pictures = new LayerPictures[_settings.DeepSwimmers.Length];
            for (var i = 0; i < _pictures.Length; i++)
            {
                var swimmer = _settings.DeepSwimmers[i];
                _pictures[i] = swimmer.IsInFront
                    ? new LayerPictures(Kit.Root, place.Shader, DrawOrder.Front, LayerPictureStyle.Shadow)
                    : new LayerPictures(Kit.Root, place.Shader,
                        new DrawSlot(swimmer.LayerId == "L2" ? DrawOrder.NearSwimmers : DrawOrder.FarSwimmers, DrawOrder.PaintedQueue),
                        LayerPictureStyle.Light);
            }
        }

        protected override void OnLeave()
        {
            _schools.Clear();
            for (var i = 0; _pictures != null && i < _pictures.Length; i++)
            {
                _pictures[i].Clear();
            }
        }

        private void Draw(DeepSchool school, in TripFrame frame)
        {
            if (!Kit.TryGetArt(school.SpeciesId, s_calm, out var art) || art.Sprite == null)
            {
                return;
            }

            var swimmer = _settings.DeepSwimmers[school.Kind];
            var focus = frame.Window.Focus;
            var half = frame.Window.HalfView;
            var origin = _schools.OriginOf(school, focus);
            var depth = swimmer.IsInFront ? FrontDepth : _layers[school.Kind].PaintingDepth(half.y) - OverPainting;
            var scale = school.Size / art.Sprite.bounds.size.x;
            for (var i = 0; i < school.Count; i++)
            {
                var place = school.PlaceOf(i, origin);
                if (Mathf.Abs(place.x) > half.x + school.Size || Mathf.Abs(place.y) > half.y + school.Size)
                {
                    continue;
                }

                var color = swimmer.Color;
                color.a *= ClarityAt(place) * (school.IsFirst ? FirstGain : 1f);
                if (color.a <= 0.01f)
                {
                    continue;
                }

                var stretch = StretchOf(school.SpeciesId, school.BeatOf(i)) * scale;
                stretch.x *= school.IsRight == Kit.Settings.Motion.CreatureArtFacesLeft ? -1f : 1f;
                _pictures[school.Kind].Draw(
                    _pictures[school.Kind].ShapeOf(art.Sprite, ParallaxMath.OnSheet(focus, place, depth), 0f, stretch), color);
            }
        }

        // Wings beat, or the whole body swells.
        private Vector2 StretchOf(string speciesId, float phase)
        {
            if (Kit.Comfort.IsMotionReduced)
            {
                return Vector2.one;
            }

            return speciesId == Moth ? new Vector2(1f - 0.4f * Mathf.Abs(Mathf.Sin(_time * 7f + phase)), 1f)
                : speciesId == Ray ? new Vector2(1f, 1f + 0.12f * Mathf.Sin(_time * 2.2f + phase))
                : Vector2.one;
        }

        private bool IsBusy()
        {
            var me = Kit.Game.Flyers.Local;
            if (Kit.Game.Gear.Belt.IsBeamActive || (me != null && !string.IsNullOrEmpty(me.TowedPodId)))
            {
                return true;
            }

            var animals = Kit.Game.Creatures.Active;
            for (var i = 0; i < animals.Count; i++)
            {
                if (animals[i].Attack is { } attack &&
                    (attack.Origin - Kit.LocalPosition).sqrMagnitude < _settings.DeepQuietRange * _settings.DeepQuietRange)
                {
                    return true;
                }
            }

            return false;
        }

        // Once in a trip, while it still lives.
        private void SendBoss(in DeepScene scene)
        {
            if (_hasBossPassed || scene.IsBusy || (Services.TryGet<IStory>(out var story) && story.HasFlag(StoryFlags.BossDefeated)))
            {
                return;
            }

            foreach (var portal in Scene.Portals)
            {
                if (portal.ToSceneId == SceneIds.Cinder &&
                    (portal.Area.center - Kit.LocalPosition).sqrMagnitude < _settings.DeepBossRange * _settings.DeepBossRange)
                {
                    _hasBossPassed = _schools.TrySend(_settings.DeepBossKind, GameIds.Boss, 1, _settings.DeepBossSize, _settings.DeepBossSpeed, scene);
                }
            }
        }

        private void CollectReal(in TripFrame frame)
        {
            _real.Clear();
            var animals = Kit.Game.Creatures.Active;
            var focus = frame.Window.Focus;
            for (var i = 0; i < animals.Count; i++)
            {
                Vector3 body = IsoView.ToScreen(animals[i].Position - focus, Kit.Settings.Motion.CreatureHeight);
                body.z = animals[i].HitRadius;
                _real.Add(body);
                if (animals[i].Attack is { } attack)
                {
                    Vector3 blow = IsoView.ToScreen(attack.Origin - focus);
                    blow.z = Mathf.Max(attack.Length, attack.Radius);
                    _real.Add(blow);
                }
            }
        }

        private float ClarityAt(Vector2 place)
        {
            var nearest = float.PositiveInfinity;
            foreach (var real in _real)
            {
                nearest = Mathf.Min(nearest, ((Vector2)real - place).magnitude - real.z);
            }

            return Mathf.Clamp01(nearest - _settings.DeepHideRange);
        }

        private void HandleDashed(PlayerDashedEvent e)
        {
            _isStartled = true;
        }

        private void HandleFired(ToolFiredEvent e)
        {
            _isStartled = true;
        }
    }
}
