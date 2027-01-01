using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>One dock: its frame, the ship in it and everything that ship asks for.</summary>
    public sealed class DockView
    {
        public const string ShipIdPrefix = "PORT_Ship_";
        public const string TurnedState = "vertical";

        private const string FrameId = "PORT_Dock";

        // The ship lies between the two halves of the frame.
        private const float ShipLift = 0.15f;
        private const float FrontLift = 0.3f;

        // Half length in u of the cross over a jammed dock.
        private const float CrossReach = 0.5f;

        private readonly PortKit _kit;
        private readonly PortMark _blocked;
        private readonly string _speech;
        private readonly bool _hasInterpreter;
        private readonly DockSide _side;
        private readonly Vector2 _spot;
        private readonly Vector2 _berth;
        private readonly int _number;
        private readonly ShipMotion _motion = new();
        private readonly ISpriteView _ship;
        private readonly ISpriteView _portrait;
        private readonly ShipDamageView _damage;
        private readonly IWorldLabel _speechLabel;
        private readonly NumberLabel _state;
        private string _shownType;
        private Vector2 _shipPlace;

        /// <param name="speech">Line of a trader leaving after the tutorial order.</param>
        public DockView(PortKit kit, IPortLayout layout, int index, string speech, bool hasInterpreter, PortMark blocked,
            ShipDamageView damage)
        {
            _kit = kit;
            _blocked = blocked;
            _damage = damage;
            _speech = speech;
            _hasInterpreter = hasInterpreter;
            var settings = kit.Settings;
            _number = index + 1;
            _side = DockSide.Of(layout, index);
            _spot = layout.Dock(index);
            _berth = BerthOf(layout, index, settings);

            var footprint = _side.IsShipTurned ? new Vector2(1.2f, 2.4f) : new Vector2(2.4f, 1.2f);
            AddFrame(_side.FrameState, 0f);
            AddFrame(_side.FrontState, FrontLift);
            _ship = kit.CreateSprite(footprint, 0.7f);
            _portrait = kit.CreateSprite(Vector2.one, 1f);
            _portrait.SetScale(settings.PortraitScale);
            var card = CardOf(layout, index, settings);
            PortPlacement.PlaceCard(_portrait, card, settings.PortraitAt);
            _speechLabel = kit.CreateLabel(card, settings.SpeechHeight);
            _speechLabel.SetText(speech);
            _speechLabel.SetVisible(false);
            // On the side of the ring away from the ship's own picture.
            var textSide = _side.IsNear ? IsoView.PlaneAway : -IsoView.PlaneAway;
            _state = new NumberLabel(kit.CreateLabel(_spot + textSide * settings.DockTextShift, 0f), kit.Texts);
        }

        /// <summary>Out of the room.</summary>
        public Vector2 Outward => _side.Outward;

        /// <summary>Where the ship was drawn last.</summary>
        public Vector2 ShipPlace => _shipPlace;

        /// <summary>Where a docked ship lies.</summary>
        public static Vector2 BerthOf(IPortLayout layout, int index, PortViewsSettings settings)
        {
            return layout.Dock(index) + DockSide.Of(layout, index).Outward * settings.ShipOffset;
        }

        /// <summary>The ground point the cards about a docked ship hang over.</summary>
        public static Vector2 CardOf(IPortLayout layout, int index, PortViewsSettings settings)
        {
            var berth = BerthOf(layout, index, settings);
            return DockSide.Of(layout, index).IsNear ? PortPlacement.Beside(berth, settings.NearCardShift) : berth;
        }

        public void Refresh(ITradeSession session, ITradeDock dock, bool isCalm)
        {
            var settings = _kit.Settings;
            var state = TradeCardReadings.DockTextKey(dock);
            if (state == null)
            {
                _state.Hide();
            }
            else
            {
                _state.Show(state, _number);
                _state.SetColor(!dock.IsClosed && dock.NeedsReset ? settings.Danger : settings.Text);
            }

            var ship = dock.Ship;
            ShowShip(ship, isCalm);
            _speechLabel.SetVisible(!string.IsNullOrEmpty(_speech) && PortReadings.IsSayingGoodbye(session, ship, _hasInterpreter));
        }

        /// <summary>Marks where the dock is worked; a painting shows that itself unless the dock is jammed.</summary>
        public void DrawSpot(ShapeBatch batch, ITradeDock dock, float pulse)
        {
            var settings = _kit.Settings;
            if (_blocked.Draw(dock.NeedsReset, _spot, pulse))
            {
                return;
            }
            if (_kit.IsPainted && !dock.NeedsReset)
            {
                return;
            }
            var color = dock.NeedsReset ? settings.Danger : settings.Dim;
            batch.AddGroundRing(_spot, settings.DockRingRadius, settings.DockRingWidth, color);
            if (dock.NeedsReset)
            {
                var reach = new Vector2(CrossReach, CrossReach);
                batch.AddGroundStrip(_spot - reach, _spot + reach, settings.DockRingWidth * 2f, color);
            }
        }

        /// <summary>A jammed dock has its own mark, so the prompt does not add one.</summary>
        public bool IsJammedAt(ITradeDock dock, Vector2 place)
        {
            return dock.NeedsReset && (_spot - place).sqrMagnitude < 0.04f;
        }

        private void AddFrame(string state, float nearer)
        {
            // Without art there is nothing sensible to draw in front of a ship.
            var frame = _kit.CreateScenery(new Vector2(0.1f, 0.1f), 0.1f);
            frame.Show(FrameId, state);
            PortPlacement.Place(frame, _berth, 0f, nearer);
        }

        private void ShowShip(ITradeShip ship, bool isCalm)
        {
            _ship.SetVisible(ship != null);
            var portrait = ship != null && ship.State != ShipState.Docking && ship.State != ShipState.Undocking
                ? _kit.Settings.PortraitOf(ship.TypeId)
                : null;
            _portrait.SetVisible(portrait != null);
            if (portrait != null)
            {
                _portrait.Show(portrait, VisualStates.Default);
            }
            if (ship == null)
            {
                _damage.Hide();
                return;
            }
            if (_shownType != ship.TypeId)
            {
                _shownType = ship.TypeId;
                _ship.Show(ShipIdPrefix + ship.TypeId, _side.IsShipTurned ? TurnedState : VisualStates.Default);
            }
            _shipPlace = _berth + _side.Outward * (_kit.Settings.ShipSlide * Mathf.Clamp01(_motion.Read(ship)));
            var state = _side.IsShipTurned ? TurnedState : VisualStates.Default;
            var (tilt, jolt) = ShipDamage.PoseOf(ship.ProductId, ship.IsRepaired, ship.State, Time.time, isCalm);
            var place = PortPlacement.Beside(_shipPlace, jolt);
            PortPlacement.Place(_ship, place, 0f, ShipLift);
            _ship.SetTilt(tilt);
            var foot = IsoView.PushBack(place.ToWorld(0f), -ShipLift);
            if (_damage.Draw(ship, foot, _side.IsShipTurned, state, tilt, Time.time, isCalm))
            {
                _ship.SetVisible(false);
            }
        }
    }
}
