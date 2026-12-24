using System;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Drawing tools shared by all trip views.</summary>
    public sealed class TripViewKit : IDisposable
    {
        private readonly ShapeBatchRenderer _shapeRenderer;

        public TripViewKit(TripContracts game, TripViewSettings settings, Transform root, Shader shapeShader, bool isNight)
        {
            Game = game;
            Settings = settings;
            Root = root;
            ShapeShader = shapeShader;
            IsNight = isNight;
            Sprites = new SpritePool(game.Factory, root);
            Shapes = new ShapeBatch();
            Sparks = new SparkField();
            Floats = new FloatMotion(game.Content.Rows("FloatProfile"), game.Content.Rows("FloatRule"));
            Effects = new EffectSpawner(game.Pool);
            _shapeRenderer = new ShapeBatchRenderer(root, shapeShader);
        }

        public TripContracts Game { get; }

        public TripViewSettings Settings { get; }

        /// <summary>Parent of everything a view creates; destroyed when the trip ends.</summary>
        public Transform Root { get; }

        public Shader ShapeShader { get; }

        /// <summary>The part of the day never changes during a trip.</summary>
        public bool IsNight { get; }

        public SpritePool Sprites { get; }

        /// <summary>Lines, rings and glows of this frame. Views add to it in Refresh; it starts empty every frame.</summary>
        public ShapeBatch Shapes { get; }

        public SparkField Sparks { get; }

        public FloatMotion Floats { get; }

        public EffectSpawner Effects { get; }

        /// <summary>Where the local player is drawn; the last place when there is no player.</summary>
        public Vector2 LocalPosition { get; set; }

        /// <summary>Tip of the tool in the local player's hand.</summary>
        public Vector3 Muzzle { get; set; }

        public bool HasArt(string id, string state)
        {
            return Game.Catalog.TryGet(id, state, out var entry) && (entry.Prefab != null || entry.Sprite != null);
        }

        /// <summary>True when the state has a picture of its own instead of falling back to the default one.</summary>
        public bool HasStateArt(string id, string state)
        {
            return Game.Catalog.TryGet(id, state, out var entry) &&
                !(Game.Catalog.TryGet(id, VisualStates.Default, out var fallback) && ReferenceEquals(entry, fallback));
        }

        public bool TryGetArt(string id, string state, out VisualEntry entry)
        {
            return Game.Catalog.TryGet(id, state, out entry) && (entry.Prefab != null || entry.Sprite != null);
        }

        /// <summary>Night colour for a background picture that is not lit by itself.</summary>
        public Color BackdropTint(Color tint)
        {
            return IsNight ? NightLook.Darken(tint, Settings.Night) : tint;
        }

        public void BeginFrame()
        {
            Shapes.Clear();
        }

        public void EndFrame(in TripFrame frame)
        {
            Sparks.Step(frame.DeltaTime);
            Sparks.Draw(Shapes);
            Effects.Step(frame.DeltaTime);
            _shapeRenderer.Upload(Shapes, frame.Window.Focus);
        }

        public void Clear()
        {
            Shapes.Clear();
            Sparks.Clear();
            Effects.Clear();
            _shapeRenderer.Upload(Shapes, Vector2.zero);
        }

        public void Dispose()
        {
            Effects.Clear();
            _shapeRenderer.Dispose();
        }
    }
}
