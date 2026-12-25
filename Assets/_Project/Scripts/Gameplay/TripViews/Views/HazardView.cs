using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Drifting debris, live cables and vents: where they hurt, and that they are about to.</summary>
    public sealed class HazardView : TripView
    {
        public const string Debris = "H01";
        public const string Cable = "H02";
        public const string Vent = "H03";

        private const int PicturesPerHazard = 2;
        private const float OutlineWidth = 0.05f;
        private const float FlickerRate = 12f;

        private const float DebrisLead = 1.5f;
        private const float DebrisLeadStep = 0.25f;
        private const float DebrisArtRadius = 1f;

        private const float CableGlow = 0.22f;
        private const float CableCore = 0.6f;
        private const float CableSpread = 0.95f;
        private const int CableBolts = 2;
        private const float BoltHeight = 0.45f;
        private const float BoltStepsPerUnit = 2.2f;
        private const float BoltRate = 14f;
        private const float BoltWidth = 0.075f;
        private const float BoltCoreWidth = 0.03f;
        private const float BoltHaloWidth = 0.17f;
        private const float BoltHaloAlpha = 0.35f;

        private const float GasSpeed = 7f;
        private const float GasStreakLength = 1.8f;
        private const float GasStreakWidth = 0.06f;
        private const float GasStreaksPerArea = 0.7f;
        private const float GasHeight = 0.2f;
        private const int MaxGasStreaks = 32;
        private const float GoldenShare = 0.618f;

        private readonly Vector2[] _outline = new Vector2[OutlineMath.MaxPoints];
        private readonly MarkerSet _pictures;

        public HazardView(TripViewKit kit)
            : base(kit)
        {
            _pictures = new MarkerSet(kit);
        }

        public override void Refresh(in TripFrame frame)
        {
            var hazards = Kit.Game.Hazards.Active;
            _pictures.Resize(hazards.Count * PicturesPerHazard);
            for (var i = 0; i < hazards.Count; i++)
            {
                var hazard = hazards[i];
                var middle = (hazard.Start + hazard.End) / 2f;
                var length = (hazard.End - hazard.Start).magnitude;
                var picture = i * PicturesPerHazard;
                if (!frame.Window.Contains(middle, length / 2f + hazard.HalfWidth))
                {
                    _pictures.Hide(picture);
                    _pictures.Hide(picture + 1);
                    continue;
                }
                switch (hazard.ProfileId)
                {
                    case Debris: DrawDebris(picture, hazard, frame); break;
                    case Cable: DrawCable(picture, hazard, frame); break;
                    case Vent: DrawVent(picture, hazard, length, frame); break;
                }
            }
        }

        protected override void OnLeave()
        {
            _pictures.Clear();
        }

        private bool Flickers(float time)
        {
            return Kit.Comfort.IsFlickerReduced || Mathf.FloorToInt(time * FlickerRate) % 2 == 0;
        }

        private void DrawDebris(int picture, IHazard hazard, in TripFrame frame)
        {
            var color = Kit.Settings.Colors.Danger;
            if (hazard.Phase == HazardPhase.Resting)
            {
                _pictures.Hide(picture);
                return;
            }
            var position = Vector2.LerpUnclamped(hazard.PreviousPosition, hazard.Position, frame.Alpha);
            if (hazard.Phase == HazardPhase.Warning)
            {
                _pictures.Hide(picture);
                color.a = Flickers(frame.Time) ? 0.8f : 0.4f;
                Kit.Shapes.AddTopRing(position, hazard.HalfWidth, OutlineWidth, color);
                return;
            }

            // Fading dust where it will be in the next moments.
            var velocity = (hazard.Position - hazard.PreviousPosition) / Kit.Game.Simulation.StepSeconds;
            for (var ahead = DebrisLeadStep; ahead <= DebrisLead; ahead += DebrisLeadStep)
            {
                color.a = 0.5f * (1f - ahead / (DebrisLead + DebrisLeadStep));
                Kit.Shapes.AddGroundRing(position + velocity * ahead, hazard.HalfWidth * (1f - 0.4f * ahead / DebrisLead), OutlineWidth, color);
            }
            var marker = Marker.Of(Debris, VisualStates.Default, position);
            marker.Scale = hazard.HalfWidth / DebrisArtRadius;
            _pictures.Draw(picture, marker, frame.Window);
            color.a = 1f;
            Kit.Shapes.AddTopRing(position, hazard.HalfWidth, OutlineWidth, color);
        }

        private void DrawCable(int picture, IHazard hazard, in TripFrame frame)
        {
            if (hazard.Phase == HazardPhase.Active)
            {
                // Lit exactly as wide as it hurts.
                var glow = Kit.Settings.Colors.Cable;
                glow.a = CableGlow;
                Kit.Shapes.AddGroundStrip(hazard.Start, hazard.End, hazard.HalfWidth * 2f, glow);
                Kit.Shapes.AddGroundStrip(hazard.Start, hazard.End, hazard.HalfWidth * 2f * CableCore, glow);
                for (var bolt = 0; bolt < CableBolts; bolt++)
                {
                    DrawBolt(hazard, bolt, hazard.HalfWidth * CableSpread, true, frame.Time);
                }
            }
            else if (hazard.Phase == HazardPhase.Warning)
            {
                var glow = Kit.Settings.Colors.Cable;
                var isBright = Flickers(frame.Time);
                glow.a = isBright ? CableGlow : CableGlow / 3f;
                Kit.Shapes.AddGroundStrip(hazard.Start, hazard.End, hazard.HalfWidth * 2f, glow);
                if (isBright)
                {
                    DrawBolt(hazard, 0, hazard.HalfWidth / 2f, false, frame.Time);
                }
            }
            _pictures.Draw(picture, Marker.Of(Cable, VisualStates.Default, hazard.Start), frame.Window);
            var end = Marker.Of(Cable, VisualStates.Default, hazard.End);
            end.IsFlipped = true;
            _pictures.Draw(picture + 1, end, frame.Window);
        }

        // A zigzag between the posts, in new places several times a second.
        private void DrawBolt(IHazard hazard, int bolt, float spread, bool isLive, float time)
        {
            var way = hazard.End - hazard.Start;
            var length = Mathf.Max(way.magnitude, 0.01f);
            var side = new Vector2(-way.y, way.x) / length;
            var steps = Mathf.Max(4, Mathf.RoundToInt(length * BoltStepsPerUnit));
            var beat = Kit.Comfort.IsFlickerReduced ? 0 : Mathf.FloorToInt(time * BoltRate);
            var color = Kit.Settings.Colors.Cable;
            var halo = color;
            halo.a = BoltHaloAlpha;
            var from = hazard.Start.ToWorld(BoltHeight);
            for (var i = 1; i <= steps; i++)
            {
                var shift = i == steps ? 0f : (StableHash.Share(beat, i, bolt) * 2f - 1f) * (i % 2 == 0 ? 0.55f : 1f) * spread;
                var to = (hazard.Start + way * (i / (float)steps) + side * shift).ToWorld(BoltHeight);
                if (isLive)
                {
                    Kit.Shapes.AddLine(from, to, BoltHaloWidth, halo);
                }
                Kit.Shapes.AddLine(from, to, isLive ? BoltWidth : BoltCoreWidth, color);
                if (isLive)
                {
                    Kit.Shapes.AddLine(from, to, BoltCoreWidth, Color.white);
                }
                from = to;
            }
        }

        private void DrawVent(int picture, IHazard hazard, float length, in TripFrame frame)
        {
            var isActive = hazard.Phase == HazardPhase.Active;
            var width = hazard.HalfWidth * 2f;
            var gas = Kit.Settings.Colors.Gas;
            gas.a = isActive ? 0.2f : 0.05f;
            // Denser towards the middle of the jet.
            Kit.Shapes.AddGroundStrip(hazard.Start, hazard.End, width, gas);
            Kit.Shapes.AddGroundStrip(hazard.Start, hazard.End, width * 0.6f, gas);
            gas.a = hazard.Phase == HazardPhase.Resting ? 0.22f : 0.6f;
            Kit.Shapes.AddOutline(_outline, OutlineMath.Strip(_outline, hazard.Start, hazard.End, width), true, OutlineWidth / 2f, gas);

            var direction = (hazard.End - hazard.Start) / Mathf.Max(length, 0.01f);
            if (isActive)
            {
                DrawGas(hazard, direction, length, width, Kit.Comfort.IsMotionReduced ? 0f : frame.Time);
            }
            else if (hazard.Phase == HazardPhase.Warning)
            {
                gas.a = 0.45f;
                Kit.Shapes.AddGlow((hazard.Start + direction * hazard.PhaseProgress).ToWorld(GasHeight), 0.4f + hazard.PhaseProgress, gas);
            }
            _pictures.Draw(picture, Marker.Of(Vent, VisualStates.OfVentDirection(direction), hazard.Start), frame.Window);
        }

        private void DrawGas(IHazard hazard, Vector2 direction, float length, float width, float time)
        {
            var across = new Vector2(-direction.y, direction.x);
            var count = Mathf.Min(MaxGasStreaks, Mathf.RoundToInt(length * width * GasStreaksPerArea));
            for (var i = 0; i < count; i++)
            {
                var side = (Mathf.Repeat(i * GoldenShare, 1f) - 0.5f) * width * 0.9f;
                var head = Mathf.Repeat(time * GasSpeed + i * GoldenShare * length, length);
                var tail = Mathf.Max(0f, head - GasStreakLength);
                var color = Kit.Settings.Colors.Gas;
                color.a = 0.55f * Mathf.Clamp01(Mathf.Min(head, (length - head) / 2f));
                Kit.Shapes.AddLine(
                    (hazard.Start + direction * tail + across * side).ToWorld(GasHeight),
                    (hazard.Start + direction * head + across * side).ToWorld(GasHeight),
                    0f, GasStreakWidth, new Color(color.r, color.g, color.b, 0f), color);
            }
        }
    }
}
