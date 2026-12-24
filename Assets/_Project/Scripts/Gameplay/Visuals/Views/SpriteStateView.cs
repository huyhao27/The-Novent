using Novent.Core;
using Novent.Core.Pooling;
using Novent.Gameplay.Shared.Visuals;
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
            if (_entry != null && _id == id && _state == state)
            {
                return;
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
            if (_entry != null && _entry.Prefab == null && _entry.Sprite != null)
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
