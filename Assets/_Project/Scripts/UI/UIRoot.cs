using Novent.Core;
using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.UI
{
    /// <summary>
    /// Put on the scene's main Canvas. Owns the PanelService for that scene and registers it,
    /// so gameplay and input code reach panels through Services.Get&lt;PanelService&gt;().
    /// </summary>
    // Registers before default-order scripts run Awake, so they can cache the PanelService there.
    [DefaultExecutionOrder(-100)]
    public sealed class UIRoot : MonoBehaviour
    {
        [SerializeField] private PanelRegistry _registry;

        [Tooltip("Where panel instances are created. Empty = this transform.")]
        [SerializeField] private Transform _panelParent;

        private PanelService _panels;
        private Canvas _canvas;
        private ICameraFilm _film;
        private bool _isCanvasHidden;
        private GUIStyle _filmTitle;

        private void Awake()
        {
            _panels = new PanelService(_registry, _panelParent != null ? _panelParent : transform);
            if (Services.TryGet<PanelService>(out _))
            {
                Debug.LogError($"Two UIRoots are active; {name} is ignored. Keep one per scene.", this);
                return;
            }
            Services.Register(_panels);
        }

        private void Start()
        {
            _canvas = GetComponentInParent<Canvas>();
            Services.TryGet(out _film);
        }

        private void LateUpdate()
        {
            if (_canvas == null)
            {
                return;
            }
            if (_film?.IsPlaying == true)
            {
                if (_canvas.enabled)
                {
                    _canvas.enabled = false;
                    _isCanvasHidden = true;
                }
            }
            else if (_isCanvasHidden)
            {
                _canvas.enabled = true;
                _isCanvasHidden = false;
            }
        }

        private void OnGUI()
        {
            if (_film?.IsPlaying != true || Event.current.type != EventType.Repaint)
            {
                return;
            }
            var color = GUI.color;
            var height = Screen.height * _film.BarShare;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, Screen.height - height, Screen.width, height), Texture2D.whiteTexture);
            GUI.color = color;

            if (string.IsNullOrEmpty(_film.Title))
            {
                return;
            }
            _filmTitle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.LowerCenter,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _filmTitle.fontSize = Mathf.Max(1, Mathf.RoundToInt(_film.TitleHeightShare * Screen.height));
            var bottom = Screen.height * (1f - _film.TitleBottomShare);
            GUI.Label(new Rect(0f, 0f, Screen.width, bottom), _film.Title, _filmTitle);
        }

        private void OnDestroy()
        {
            if (_isCanvasHidden && _canvas != null)
            {
                _canvas.enabled = true;
            }
            _panels?.Dispose();
            if (Services.TryGet<PanelService>(out var registered) && registered == _panels)
            {
                Services.Unregister<PanelService>();
            }
        }
    }
}
