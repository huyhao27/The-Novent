using Novent.Core;
using Novent.Core.Pooling;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Visuals.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Shows the catalog art of an id in a state: the override prefab, else the sprite, else a gray
    /// box. Placed in a scene by hand it shows its serialized id; code creates it through IVisualFactory.
    /// </summary>
    public sealed class SpriteStateView : MonoBehaviour, ISpriteView, IPoolable
    {
        [SerializeField] private string _id;
        [SerializeField] private string _state = VisualStates.Default;

        private IVisualCatalog _catalog;
        private VisualAssets _assets;
        private BillboardSprite _billboard;
        private GameObject _instance;
        private GameObject _instancePrefab;
        private GameObject _fallback;
        private IVisualStateReceiver _receiver;
        private VisualEntry _entry;
        private VisualEntry _jointEntry;
        private DriftlifePicture _jointPicture;
        private bool _isJointed;
        private Vector2 _fallbackFootprint;
        private float _fallbackHeight;
        private bool _isFlipped;
        private Color _tint = Color.white;
        private float _tilt;

        public Transform Root => transform;

        public void Bind(IVisualCatalog catalog, VisualAssets assets)
        {
            _catalog = catalog;
            _assets = assets;
            var size = assets.Settings.FallbackSize;
            _fallbackFootprint = new Vector2(size.x, size.z);
            _fallbackHeight = size.y;
        }

        public void Show(string id, string state)
        {
            if (!_isJointed && _entry != null && _id == id && _state == state)
            {
                return;
            }
            if (_isJointed)
            {
                _jointPicture.Reset();
                _isJointed = false;
            }
            _id = id;
            _state = state;
            if (_catalog.TryGet(id, state, out var entry) && entry.Prefab != null)
            {
                ShowPrefab(entry);
            }
            else if (entry != null && entry.Sprite != null)
            {
                ShowSprite(entry);
            }
            else
            {
                ShowFallback(entry);
            }
        }

        public bool HasJoints(string id) => JointRig(id, out _) != null;

        public bool ShowJoints(string id, CreatureMood mood, float time, float sinceHit, float phaseOffset,
            bool isReduced, in ViewWindow window)
        {
            var rig = JointRig(id, out var entry);
            if (rig == null || mood == CreatureMood.Dead)
            {
                return false;
            }
            if (_jointEntry != entry)
            {
                _jointPicture?.Dispose();
                _jointPicture = _assets.CreateJointPicture(rig, entry);
                _jointEntry = entry;
                _isJointed = false;
            }
            if (!_isJointed)
            {
                HidePrefab();
                DestroyFallback();
                _billboard ??= gameObject.AddComponent<BillboardSprite>();
                _billboard.ShowJoints(_assets, _jointPicture, _isFlipped);
                _billboard.SetTint(_tint);
                _billboard.SetTilt(_tilt);
                _isJointed = true;
            }

            var position = transform.position;
            var scale = transform.lossyScale;
            var radius = _jointPicture.Radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)))
                + BillboardMeshMath.GroundLift;
            var screen = new ViewWindow(window.Focus, window.HalfView, 0f);
            if (!screen.Contains(new Vector2(position.x, position.z), position.y, radius))
            {
                _billboard.Clear();
                _jointPicture.Reset();
                return true;
            }
            if (!_jointPicture.Draw(mood, time, sinceHit, phaseOffset, isReduced))
            {
                return false;
            }
            _billboard.ShowJoints(_assets, _jointPicture, _isFlipped);
            return true;
        }

        public void SetPosition(Vector2 plane, float height = 0f)
        {
            transform.position = new Vector3(plane.x, height, plane.y);
        }

        public void SetFlip(bool isFlipped)
        {
            if (_isFlipped == isFlipped)
            {
                return;
            }
            _isFlipped = isFlipped;
            if (!_isJointed && _entry != null && _entry.Prefab == null && _entry.Sprite != null)
            {
                ShowSprite(_entry);
            }
        }

        public void SetScale(float scale)
        {
            transform.localScale = new Vector3(scale, scale, scale);
        }

        public void SetTilt(float degrees)
        {
            _tilt = degrees;
            if (_billboard != null)
            {
                _billboard.SetTilt(degrees);
            }
            if (_instance != null)
            {
                _instance.transform.rotation = BillboardSprite.TiltRotation(degrees);
            }
        }

        public void SetTint(Color tint)
        {
            if (_tint == tint)
            {
                return;
            }
            _tint = tint;
            if (_billboard != null)
            {
                _billboard.SetTint(tint);
            }
        }

        public void SetFallbackSize(Vector2 footprint, float height)
        {
            _fallbackFootprint = footprint;
            _fallbackHeight = height;
            if (_fallback != null)
            {
                DestroyFallback();
                ShowFallback(_entry);
            }
        }

        public void SetVisible(bool isVisible)
        {
            if (!isVisible)
            {
                _jointPicture?.Reset();
            }
            gameObject.SetActive(isVisible);
        }

        public void Release()
        {
            VisualAssets.Destroy(gameObject);
        }

        public void OnSpawned()
        {
            gameObject.SetActive(true);
        }

        public void OnDespawned()
        {
            SetTint(Color.white);
            SetScale(1f);
            SetTilt(0f);
            _isFlipped = false;
            _entry = null;
            _id = null;
            _jointPicture?.Reset();
        }

        private void OnDestroy()
        {
            _jointPicture?.Dispose();
        }

        private void Start()
        {
            if (_catalog != null || string.IsNullOrEmpty(_id))
            {
                return;
            }
            var factory = (VisualFactory)Services.Get<IVisualFactory>();
            Bind(Services.Get<IVisualCatalog>(), factory.Assets);
            Show(_id, _state);
        }

        private void ShowPrefab(VisualEntry entry)
        {
            _entry = entry;
            HideSprite();
            DestroyFallback();
            if (_instancePrefab != entry.Prefab)
            {
                VisualAssets.Destroy(_instance);
                _instance = Instantiate(entry.Prefab, transform);
                _instancePrefab = entry.Prefab;
                _receiver = _instance.GetComponentInChildren<IVisualStateReceiver>();
            }
            _instance.SetActive(true);
            _receiver?.ShowState(_state);
        }

        private DriftlifeRig JointRig(string id, out VisualEntry entry)
        {
            return _catalog.TryGet(id, VisualStates.Default, out entry) && entry.Prefab == null
                ? _assets.RigFor(entry)
                : null;
        }

        private void ShowSprite(VisualEntry entry)
        {
            _entry = entry;
            HidePrefab();
            DestroyFallback();
            if (_billboard == null)
            {
                _billboard = gameObject.AddComponent<BillboardSprite>();
            }
            _billboard.Show(_assets, entry.Sprite, entry.IsFlat, _isFlipped);
            _billboard.SetTint(_tint);
            _billboard.SetTilt(_tilt);
        }

        private void ShowFallback(VisualEntry entry)
        {
            _entry = entry;
            HidePrefab();
            HideSprite();
            if (_fallback == null)
            {
                _fallback = VisualFallback.Create(_assets, transform, _fallbackFootprint, _fallbackHeight);
            }
        }

        private void HidePrefab()
        {
            if (_instance != null)
            {
                _instance.SetActive(false);
            }
        }

        private void HideSprite()
        {
            if (_billboard != null)
            {
                _billboard.Clear();
            }
        }

        private void DestroyFallback()
        {
            VisualAssets.Destroy(_fallback);
            _fallback = null;
        }
    }
}
