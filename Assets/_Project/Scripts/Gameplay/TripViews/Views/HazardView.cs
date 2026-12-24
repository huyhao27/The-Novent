using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Hazards;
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

        private const int CableSparks = 6;
        private const float CableSparkSize = 0.06f;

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

        private static bool Flickers(float time)
        {
            return Mathf.FloorToInt(time * FlickerRate) % 2 == 0;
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
            var isActive = hazard.Phase == HazardPhase.Active;
            var isWarning = hazard.Phase == HazardPhase.Warning;
            var fill = Kit.Settings.Colors.Cable;
            fill.a = isActive ? 0.9f : isWarning ? (Flickers(frame.Time) ? 0.45f : 0.15f) : 0.1f;
            Kit.Shapes.AddGroundStrip(hazard.Start, hazard.End, hazard.HalfWidth * 2f, fill);

            var edge = isActive ? Color.white : Kit.Settings.Colors.Cable;
            edge.a = isActive || isWarning ? 1f : 0.55f;
            var count = OutlineMath.Strip(_outline, hazard.Start, hazard.End, hazard.HalfWidth * 2f);
            Kit.Shapes.AddOutline(_outline, count, true, OutlineWidth, edge);
            if (isActive || isWarning)
            {
                var beat = Mathf.Floor(frame.Time * FlickerRate);
                for (var i = 0; i < CableSparks; i++)
                {
                    var along = Mathf.Repeat((i + beat * 0.6f) * GoldenShare, 1f);
                    var spark = Vector2.Lerp(hazard.Start, hazard.End, along).ToWorld(GasHeight + i % 3 * 0.15f);
                    Kit.Shapes.AddSquare(spark, CableSparkSize, Color.white);
                }
            }
            _pictures.Draw(picture, Marker.Of(Cable, VisualStates.Default, hazard.Start), frame.Window);
            var end = Marker.Of(Cable, VisualStates.Default, hazard.End);
            end.IsFlipped = true;
            _pictures.Draw(picture + 1, end, frame.Window);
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
                DrawGas(hazard, direction, length, width, frame.Time);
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
