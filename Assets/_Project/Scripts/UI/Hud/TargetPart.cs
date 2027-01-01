using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>
    /// Ring around what the tool points at, why the tool does not work on it, and the words of a capture:
    /// held, slipping, lost.
    /// </summary>
    public sealed class TargetPart : HudPart
    {
        [SerializeField] private RectTransform _area;
        [SerializeField] private RectTransform _root;
        [SerializeField] private ThemedImage _ring;
        [SerializeField] private ThemedText _label;
        [SerializeField] private UiGauge _health;

        [Tooltip("During a capture the words and the health stand over the ring of the trip view.")]
        [SerializeField] private float _capturedLabelY = 130f;
        [SerializeField] private float _capturedHealthY = 158f;
        [Tooltip("Height of a held creature, u: the middle of its ring.")]
        [SerializeField] private float _captureHeight = 0.55f;

        [Tooltip("Seconds the ring keeps saying that the creature got away.")]
        [SerializeField] private float _escapeSeconds = 1.2f;

        private IGear _gear;
        private ICreatures _creatures;
        private ITripMap _map;
        private Shown<string> _labelKey;
        private Vector2 _escapedAt;
        private float _escapeLeft;
        private Vector2 _labelRest;
        private Vector2 _healthRest;

        protected override void OnBegin()
        {
            _gear = Services.Get<IGear>();
            _creatures = Services.Get<ICreatures>();
            _map = Services.Get<ITripMap>();
            _labelKey.Forget();
            _escapeLeft = 0f;
            if (_labelRest == Vector2.zero)
            {
                _labelRest = _label.transform.localPosition;
                _healthRest = _health.transform.localPosition;
            }
            EventBus<CreatureEscapedEvent>.Subscribe(HandleEscaped);
        }

        protected override void OnEnd()
        {
            EventBus<CreatureEscapedEvent>.Unsubscribe(HandleEscaped);
        }

        public override void Refresh(float deltaTime)
        {
            _escapeLeft -= deltaTime;
            var belt = _gear.Belt;
            var isHeld = belt != null && belt.BeamTargetId != null;
            var id = belt == null ? null : isHeld ? belt.BeamTargetId : belt.HoverTargetId;
            var isShown = TryFind(id, out var position, out var creature);
            var hasEscaped = !isHeld && _escapeLeft > 0f;
            if (hasEscaped)
            {
                position = _escapedAt;
                isShown = true;
            }
            isShown = isShown && ScreenAnchor.TryProject(_area, position, isHeld || hasEscaped ? _captureHeight : 0f, out var local) && Place(local);
            SetActive(_root, isShown);
            if (!isShown)
            {
                return;
            }
            var isCapturing = isHeld && creature != null && !hasEscaped;
            // The trip view draws the capture itself: one ring and four claws (web 164).
            var isRingDrawn = isCapturing || hasEscaped;
            SetActive(_ring, !isRingDrawn);
            _label.transform.localPosition = isRingDrawn ? new Vector2(0f, _capturedLabelY) : _labelRest;
            _health.transform.localPosition = isRingDrawn ? new Vector2(0f, _capturedHealthY) : _healthRest;
            // No bar on a boss or its parts (D-EXP-30).
            var isHurt = creature != null && creature.SpeciesId != GameIds.Boss && creature.MaxHp > 0f && creature.Hp < creature.MaxHp;
            _health.SetVisible(isHurt && !hasEscaped);
            if (isHurt)
            {
                _health.SetRatio(creature.Hp / creature.MaxHp);
            }
            ShowLabel(hasEscaped ? new TextRef("ui.hud.escaped") : LabelOf(belt, isCapturing), hasEscaped || !IsUseful(belt, isHeld));
        }

        private bool Place(Vector2 local)
        {
            _root.localPosition = local;
            return true;
        }

        private static bool IsUseful(IToolbelt belt, bool isHeld)
        {
            return isHeld ? !belt.IsBeamSlipping : belt.HoverVerdict.IsOk;
        }

        private static TextRef LabelOf(IToolbelt belt, bool isCapturing)
        {
            if (isCapturing)
            {
                return new TextRef(belt.IsBeamSlipping ? "ui.hud.hold-on" : "ui.hud.capturing");
            }
            return belt.BeamTargetId == null && !belt.HoverVerdict.IsOk ? belt.HoverVerdict.Reason : default;
        }

        private void ShowLabel(TextRef label, bool isProblem)
        {
            if (!_labelKey.Changes(label.Key))
            {
                return;
            }
            _label.SetOrHide(Text.Get(label));
            _label.SetColor(isProblem ? ColorRole.Warning : ColorRole.Text);
            _ring.SetColor(isProblem ? ColorRole.Locked : ColorRole.Accent);
        }

        private bool TryFind(string id, out Vector2 position, out ICreature creature)
        {
            position = default;
            creature = null;
            if (id == null)
            {
                return false;
            }
            if (_creatures.TryGet(id, out creature))
            {
                position = creature.Position;
                return true;
            }
            if (_map.TryFindNode(id, out var node))
            {
                position = node.Position;
                return true;
            }
            return false;
        }

        private void HandleEscaped(CreatureEscapedEvent e)
        {
            if (e.Player == Services.Get<INetSession>().LocalPlayer)
            {
                _escapedAt = e.Position;
                _escapeLeft = _escapeSeconds;
            }
        }
    }
}
