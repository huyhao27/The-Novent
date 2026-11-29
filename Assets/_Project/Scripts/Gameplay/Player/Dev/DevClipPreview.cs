using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Novent.Gameplay.Player.Dev
{
    /// <summary>
    /// Plays imported AnimationClips on a model with on-screen buttons and crossfades, without an
    /// AnimatorController — for checking art imports in Temp scenes. Not for shipping scenes.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class DevClipPreview : MonoBehaviour
    {
        [SerializeField] private AnimationClip[] _clips;

        [Tooltip("Crossfade time between clips, s.")]
        [SerializeField, Min(0f)] private float _fadeDuration = 0.3f;

        [Tooltip("Show the clip buttons. Off when another script drives the clips.")]
        [SerializeField] private bool _showButtons = true;

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private int _current = -1;
        private float _fadeElapsed;

        private void Awake()
        {
            _graph = PlayableGraph.Create($"{name}.DevClipPreview");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, _clips.Length);
            for (var i = 0; i < _clips.Length; i++)
            {
                _graph.Connect(AnimationClipPlayable.Create(_graph, _clips[i]), 0, _mixer, i);
            }
            AnimationPlayableOutput.Create(_graph, "Animation", GetComponent<Animator>()).SetSourcePlayable(_mixer);
            _graph.Play();
            Play(0);
        }

        private void OnDestroy()
        {
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
        }

        /// <summary>Length of the clip at <paramref name="index"/>, s; 0 if there is none.</summary>
        public float GetClipLength(int index)
        {
            return index >= 0 && index < _clips.Length && _clips[index] != null ? _clips[index].length : 0f;
        }

        /// <summary>Crossfades to the clip at <paramref name="index"/> in the clip list.</summary>
        public void Play(int index)
        {
            if (index < 0 || index >= _clips.Length || index == _current)
            {
                return;
            }
            _mixer.GetInput(index).SetTime(0);
            _current = index;
            _fadeElapsed = 0f;
        }

        private void Update()
        {
            if (_current < 0)
            {
                return;
            }
            _fadeElapsed += Time.deltaTime;
            var blend = _fadeDuration <= 0f ? 1f : Mathf.Clamp01(_fadeElapsed / _fadeDuration);
            for (var i = 0; i < _clips.Length; i++)
            {
                var weight = _mixer.GetInputWeight(i);
                var target = i == _current ? 1f : 0f;
                _mixer.SetInputWeight(i, Mathf.Lerp(weight, target, blend));
            }
        }

        private void OnGUI()
        {
            if (!_showButtons)
            {
                return;
            }
            // A column fits narrow Game views; a row of buttons ran off-screen.
            const float height = 32f;
            var y = 16f;
            for (var i = 0; i < _clips.Length; i++)
            {
                if (_clips[i] != null && GUI.Toggle(new Rect(16f, y, 110f, height), i == _current, _clips[i].name, GUI.skin.button))
                {
                    Play(i);
                }
                y += height + 6f;
            }
        }
    }
}
