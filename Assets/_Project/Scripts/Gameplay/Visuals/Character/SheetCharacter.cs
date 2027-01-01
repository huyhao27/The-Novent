using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>A player's body cut from picture sheets, one per suit, with the held tool as a picture of its own.</summary>
    public sealed class SheetCharacter : MonoBehaviour, ICharacterVisual
    {
        private readonly List<Ghost> _ghosts = new();
        private VisualFactory _factory;
        private CharacterSettings _settings;
        private string _characterId;
        private ISheetView _body;
        private ISheetView _faint;
        private ISpriteView _tool;
        private CharacterSuit _suit;
        private CharacterPose _pose;
        private Vector2 _plane;
        private float _height;
        private float _stride;
        private Vector2 _facing = new Vector2(-1f, -1f);
        private Vector2 _aim = Vector2.right;
        private bool _isToolInUse;
        private float _toolLevel;
        private string _toolId;
        private string _toolPictureId;
        private bool _isSeenThrough;
        private bool _isVisible = true;

        public Transform Root => transform;

        public void CollectShadowRenderers(List<Renderer> renderers) => _body.Root.GetComponentsInChildren(false, renderers);

        public Vector3 ToolTip => new ToolHold(_plane, _aim, _toolId, _toolLevel, _settings).Tip + Vector3.up * _height;

        public void Build(VisualFactory factory, string characterId)
        {
            _factory = factory;
            _settings = factory.Assets.Settings.Characters;
            _characterId = characterId;
            _body = factory.CreateSheet(transform);
            _tool = factory.CreateSprite(transform);
            _tool.SetVisible(false);
            _body.Bind(CharacterSheets.IdOf(characterId, _suit), GridOf(_suit));
        }

        public void SetSuit(CharacterSuit suit)
        {
            if (_suit == suit)
            {
                return;
            }

            _suit = suit;
            _body.Bind(CharacterSheets.IdOf(_characterId, suit), GridOf(suit));
            _faint?.Bind(CharacterSheets.IdOf(_characterId, suit), GridOf(suit));
        }

        public void SetPosition(Vector2 plane, float height = 0f)
        {
            _plane = plane;
            _height = height;
        }

        public void SetPose(CharacterPose pose)
        {
            _pose = pose;
        }

        public void SetStride(float phase)
        {
            _stride = phase;
        }

        public void SetFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0f)
            {
                _facing = direction;
            }
        }

        public void SetHeadTurn(float degrees)
        {
        }

        public void SetAim(Vector2 direction, bool isInUse)
        {
            _isToolInUse = isInUse;
            if (direction.sqrMagnitude > 0f)
            {
                _aim = direction;
            }
        }

        public void SetHeldTool(string toolId, int level)
        {
            _toolId = toolId;
            var picture = HeldToolArt.UpgradedOf(toolId, level) ?? toolId;
            if (_toolPictureId == picture)
            {
                return;
            }

            _toolPictureId = picture;
            _tool.SetVisible(_isVisible && picture != null);
            if (picture != null)
            {
                _tool.Show(picture, picture == toolId ? VisualStates.Held : VisualStates.Default);
                CopyLayer(_tool.Root);
            }
        }

        public void SetSeenThrough(bool isSeenThrough)
        {
            _isSeenThrough = isSeenThrough;
        }

        public void SetAlpha(float alpha)
        {
            _body.SetTint(new Color(1f, 1f, 1f, alpha));
        }

        public void LeaveGhost(Color color)
        {
            var ghost = FreeGhost();
            ghost.Left = _settings.GhostSeconds;
            ghost.Tint = Color.Lerp(Color.white, color, _settings.GhostColorShare);
            ghost.View.Bind(CharacterSheets.IdOf(_characterId, _suit), GridOf(_suit));
            ghost.View.SetVisible(true);
            ghost.View.SetPosition(_plane, _height);
            Pose(ghost.View);
            CopyLayer(ghost.View.Root);
        }

        public void SetVisible(bool isVisible)
        {
            // Only the figure: ghosts go on fading while a flyer that cannot be hurt blinks.
            _isVisible = isVisible;
            _body.SetVisible(isVisible);
            _tool.SetVisible(isVisible && _toolPictureId != null);
        }

        public void Release()
        {
            VisualAssets.Destroy(gameObject);
        }

        private void LateUpdate()
        {
            var delta = Time.deltaTime;
            Pose(_body);
            _body.SetPosition(_plane, _height + Bob());
            DrawTool(delta);
            DrawFaint();
            Fade(delta);
        }

        private void Pose(ISheetView view)
        {
            view.Show(SheetFrames.ColumnOf(_facing), SheetFrames.RowOf(_suit, _pose, _toolId != null, _stride));
        }

        private float Bob()
        {
            return _suit == CharacterSuit.Station || _pose != CharacterPose.Idle || ViewComfort.Current.IsMotionReduced
                ? 0f
                : Mathf.Sin(Time.time * _settings.BobRate) * _settings.BobDistance;
        }

        private void DrawTool(float delta)
        {
            _toolLevel = _isToolInUse ? 1f : Mathf.MoveTowards(_toolLevel, 0f, delta / _settings.LowerSeconds);
            if (_toolId == null)
            {
                return;
            }

            var hold = new ToolHold(_plane, _aim, _toolId, _toolLevel, _settings);
            _tool.SetFlip(hold.IsFlipped);
            _tool.SetTilt(hold.Tilt);
            _tool.Root.position = hold.Position + Vector3.up * _height;
        }

        private void DrawFaint()
        {
            if (_isSeenThrough && _faint == null)
            {
                _faint = _factory.CreateSheet(transform);
                _faint.Bind(CharacterSheets.IdOf(_characterId, _suit), GridOf(_suit));
                _faint.SetTint(new Color(1f, 1f, 1f, _settings.SeenThroughAlpha));
                CopyLayer(_faint.Root);
            }
            if (_faint == null)
            {
                return;
            }

            _faint.SetVisible(_isSeenThrough && _isVisible);
            if (_isSeenThrough)
            {
                Pose(_faint);
                _faint.SetPosition(_plane, _height, _settings.SeenThroughNearer);
            }
        }

        private void Fade(float delta)
        {
            foreach (var ghost in _ghosts)
            {
                if (ghost.Left <= 0f)
                {
                    continue;
                }

                ghost.Left -= delta;
                var tint = ghost.Tint;
                tint.a = _settings.GhostAlpha * Mathf.Clamp01(ghost.Left / _settings.GhostSeconds);
                ghost.View.SetTint(tint);
                ghost.View.SetVisible(ghost.Left > 0f);
            }
        }

        private Ghost FreeGhost()
        {
            foreach (var ghost in _ghosts)
            {
                if (ghost.Left <= 0f)
                {
                    return ghost;
                }
            }

            var added = new Ghost { View = _factory.CreateSheet(transform) };
            _ghosts.Add(added);
            return added;
        }

        // Whoever owns the body has put it in the drawing order; what is made later goes there too.
        private void CopyLayer(Transform part)
        {
            var order = _body.Root.GetComponentInChildren<Renderer>().sortingOrder;
            foreach (var renderer in part.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sortingOrder = order;
            }
        }

        private SheetGrid GridOf(CharacterSuit suit)
        {
            var size = _settings.CellSize;
            var foot = 0.5f - _settings.CellMiddle * Mathf.Cos(IsoProjection.PitchDegrees * Mathf.Deg2Rad) / size;
            return new SheetGrid(SheetFrames.Directions, SheetFrames.RowsOf(suit), new Vector2(size, size), new Vector2(0.5f, foot));
        }

        private sealed class Ghost
        {
            public ISheetView View;
            public float Left;
            public Color Tint;
        }
    }
}
