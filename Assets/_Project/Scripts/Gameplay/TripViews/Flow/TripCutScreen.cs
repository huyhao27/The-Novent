using System;
using Novent.Core;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The gold light over a way out or home. Lives across the scene change, holds the input until
    /// control comes back, and any press jumps there.
    /// </summary>
    public sealed class TripCutScreen : MonoBehaviour
    {
        private const float LongestFrame = 0.05f;
        // The press that started the trip must not skip its own cut.
        private const float SkipAfter = 0.2f;
        private const int TextureSize = 64;

        private TripCut _cut;
        private Action _swap;
        private IGameInput _input;
        private Texture2D _light;
        private float _time;
        private float _age;

        public static TripCutScreen Play(TripCut cut, Action swap)
        {
            var screen = new GameObject("TripCut").AddComponent<TripCutScreen>();
            DontDestroyOnLoad(screen.gameObject);
            screen._cut = cut;
            TripCut.Playing = cut.At(cut.Start);
            screen._swap = swap;
            screen._time = cut.Start;
            screen._light = Light();
            if (Services.TryGet<IGameInput>(out var input))
            {
                screen._input = input;
                input.PushUI();
            }
            return screen;
        }

        /// <summary>Ends now: the scene changes if it has not yet.</summary>
        public void Finish()
        {
            TripCut.Playing = null;
            Swap();
            Release();
            Destroy(gameObject);
            enabled = false;
        }

        private void Update()
        {
            var step = Mathf.Min(Time.unscaledDeltaTime, LongestFrame);
            _time += step;
            _age += step;
            TripCut.Playing = _cut.At(_time);
            if (_time >= _cut.Swap)
            {
                Swap();
            }
            if (_time >= _cut.Free)
            {
                Release();
            }
            if (_time >= _cut.End || (_age >= SkipAfter && IsPressed()))
            {
                Finish();
            }
        }

        private void OnGUI()
        {
            GUI.depth = -1000;
            GUI.color = new Color(1f, 1f, 1f, _cut.Cover(_time));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _light, ScaleMode.StretchToFill);
        }

        private void OnDestroy()
        {
            TripCut.Playing = null;
            Release();
            Destroy(_light);
        }

        private void Swap()
        {
            var swap = _swap;
            _swap = null;
            swap?.Invoke();
        }

        private void Release()
        {
            _input?.PopUI();
            _input = null;
        }

        private static bool IsPressed()
        {
            return (Keyboard.current?.anyKey.wasPressedThisFrame ?? false)
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false)
                || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false);
        }

        // Pale in the middle, orange at the corners.
        private static Texture2D Light()
        {
            var middle = new Color32(0xFF, 0xF3, 0xC4, 0xFF);
            var ring = new Color32(0xFF, 0xC2, 0x4A, 0xFF);
            var corner = new Color32(0xF5, 0x9A, 0x23, 0xFF);
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < TextureSize; y++)
            {
                for (var x = 0; x < TextureSize; x++)
                {
                    var far = new Vector2(x, y) / (TextureSize - 1) * 2f - Vector2.one;
                    var share = far.magnitude / 1.41421356f;
                    texture.SetPixel(x, y, share < 0.7f
                        ? Color.Lerp(middle, ring, share / 0.7f)
                        : Color.Lerp(ring, corner, (share - 0.7f) / 0.3f));
                }
            }
            texture.Apply();
            return texture;
        }
    }
}
