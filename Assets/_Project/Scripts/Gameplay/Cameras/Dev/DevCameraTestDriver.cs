using Novent.Core;
using Novent.Gameplay.Shared.Input;
using UnityEngine;

namespace Novent.Gameplay.Cameras.Dev
{
    /// <summary>
    /// Camera test scene only: moves a block with the game's input (via IGameInput, like any module) and
    /// prints the framing the camera ends up with. Buttons swap the target to check SetTarget from code.
    /// </summary>
    public sealed class DevCameraTestDriver : MonoBehaviour
    {
        [SerializeField] private GameCamera _camera;
        [SerializeField] private Transform[] _targets;
        [SerializeField, Min(0f)] private float _speed = 6f;

        private IGameInput _input;
        private Camera _unityCamera;
        private GUIStyle _style;

        private void Start()
        {
            _input = Services.Get<IGameInput>();
            _unityCamera = _camera.GetComponent<Camera>();
            if (_targets.Length > 0)
            {
                _camera.SetTarget(_targets[0]);
            }
        }

        private void Update()
        {
            var target = _camera.Target;
            if (target != null)
            {
                var move = _input.Move;
                target.position += new Vector3(move.x, 0f, move.y) * (_speed * Time.deltaTime);
            }
        }

        private void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18 };
            var rect = _unityCamera.rect;
            var aspect = _unityCamera.aspect;
            var height = _unityCamera.orthographicSize * 2f;
            GUILayout.BeginArea(new Rect(16, 16, 560, 220), GUI.skin.box);
            GUILayout.Label($"Screen {Screen.width}x{Screen.height}  ({(float)Screen.width / Screen.height:0.000})", _style);
            GUILayout.Label($"Viewport x{rect.x:0.00} y{rect.y:0.00} w{rect.width:0.00} h{rect.height:0.00}", _style);
            GUILayout.Label($"View {height * aspect:0.0} x {height:0.0} u  (aspect {aspect:0.000})", _style);
            GUILayout.Label($"Pitch {_unityCamera.transform.eulerAngles.x:0.0}°  target {(_camera.Target != null ? _camera.Target.name : "-")}", _style);
            GUILayout.BeginHorizontal();
            for (var i = 0; i < _targets.Length; i++)
            {
                if (GUILayout.Button($"Follow {_targets[i].name}"))
                {
                    _camera.SetTarget(_targets[i]);
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
