using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Drawing tools shared by all trip views.</summary>
    public sealed class TripViewKit : IDisposable
    {
        private const string BeltMap = "BeltAndCinder";
        private const string ShapeMap = "BeltShape";

        private readonly ShapeBatch[] _batches;
        private readonly ShapeBatchRenderer[] _renderers;
        private BeltGaps _gaps;
        private PocketTable _pockets;

        public TripViewKit(TripContracts game, TripViewSettings settings, Transform root, Shader shapeShader, bool isNight)
        {
            Game = game;
            Settings = settings;
            Root = root;
            ShapeShader = shapeShader;
            IsNight = isNight;
            Comfort = ViewComfort.Current;
            Sprites = new SpritePool(game.Factory, root, true);
            Scenery = new SpritePool(game.Factory, root, false);
            Lights = new SceneLightTable(game.Content);
            Space = new SpaceState(game.Content.Rows("SpaceMood"), game.Content.Rows("SpaceZoneTint"), Lights, settings.Backdrop);
            ActorShadows = root.gameObject.AddComponent<ActorShadows>();
            Layers = new LayerTable(game.Files.Map(BeltMap));
            Floats = new FloatMotion(game.Content.Rows("FloatProfile"), game.Content.Rows("FloatRule"));
            Effects = new EffectSpawner(game.Pool);
            Sky = new ShapeBatch();
            Fog = new ShapeBatch();
            Haze = new ShapeBatch();
            LightSheet = new ShapeBatch();
            Glow = new ShapeBatch();
            UnderActors = new ShapeBatch();
            Shapes = new ShapeBatch();
            Vfx = new VfxPlayer(new VfxTable(game.Content.Rows("VfxProfile")), UnderActors, Shapes);
            Lighting = new PlaceLighting(settings.Light, Lights, Vfx) { RoomGain = settings.Light.RoomGain };
            foreach (var row in Vfx.Undrawable)
            {
                Debug.LogWarning($"VfxProfile: row '{row}' cannot be drawn as asked (unknown Shape or Blend).");
            }

            _batches = new[] { Sky, Fog, Haze, LightSheet, Glow, UnderActors, Shapes };
            var light = new ShapeBatchRenderer(root, shapeShader, "Light", DrawOrder.LightSheet);
            light.Multiply();
            var glow = new ShapeBatchRenderer(root, shapeShader, "Glow", DrawOrder.Glow);
            glow.Add();
            _renderers = new[]
            {
                new ShapeBatchRenderer(root, shapeShader, "Sky", DrawOrder.Sky),
                new ShapeBatchRenderer(root, shapeShader, "Fog", DrawOrder.Fog),
                new ShapeBatchRenderer(root, shapeShader, "Haze", DrawOrder.Haze),
                light,
                glow,
                new ShapeBatchRenderer(root, shapeShader, "Under Actors", DrawOrder.UnderActors),
                new ShapeBatchRenderer(root, shapeShader, "Shapes", DrawOrder.Top)
            };
        }

        public TripContracts Game { get; }

        public TripViewSettings Settings { get; }

        /// <summary>Parent of everything a view creates; destroyed when the trip ends.</summary>
        public Transform Root { get; }

        public Shader ShapeShader { get; }

        /// <summary>The part of the day never changes during a trip.</summary>
        public bool IsNight { get; }

        /// <summary>The player's comfort options, read anew every frame.</summary>
        public IViewComfort Comfort { get; private set; }

        /// <summary>Scrapmaw is drawn wound round the pillar of its room, with a pillar of its own.</summary>
        public bool IsBossCoiled { get; set; }

        public bool IsSteady => Comfort.IsFlickerReduced || Comfort.IsMotionReduced;

        /// <summary>Pictures of people, animals and things to take: never darkened.</summary>
        public SpritePool Sprites { get; }

        /// <summary>Pictures of the surroundings, which light and haze lie over.</summary>
        public SpritePool Scenery { get; }

        public SceneLightTable Lights { get; }

        public PlaceLighting Lighting { get; }

        public PaintedLibrary Paintings { get; } = new();

        internal ActorShadows ActorShadows { get; }

        internal Dictionary<string, float> ShadowHeights { get; } = new();

        public LayerTable Layers { get; }

        public SpaceState Space { get; }

        /// <summary>The batches start empty every frame; views add to them in Refresh. This one is behind everything.</summary>
        public ShapeBatch Sky { get; }

        /// <summary>Between the layers of the background, and dust below the play plane.</summary>
        public ShapeBatch Fog { get; }

        /// <summary>On the floor, under what stands on it.</summary>
        public ShapeBatch Haze { get; }

        public ShapeBatch LightSheet { get; }

        /// <summary>Added over the lit surroundings.</summary>
        public ShapeBatch Glow { get; }

        public ShapeBatch UnderActors { get; }

        /// <summary>Lines, rings and glows over everything.</summary>
        public ShapeBatch Shapes { get; }

        public FloatMotion Floats { get; }

        /// <summary>The effects of VfxProfile.csv.</summary>
        public VfxPlayer Vfx { get; }

        /// <summary>Effects made as prefabs.</summary>
        public EffectSpawner Effects { get; }

        /// <summary>Loose wreckage below the belt this frame.</summary>
        public List<DriftingPiece> Drifting { get; } = new();

        /// <summary>Holes in the painted belt.</summary>
        public BeltGaps Gaps => _gaps ??= new BeltGaps();

        /// <summary>Side rooms of the belt and the hollow inside The Keel.</summary>
        public PocketTable Pockets => _pockets ??= new PocketTable(Game.Files.Map(ShapeMap));

        /// <summary>
        /// Pictures of the background this frame, which a flash behind them outlines. Collected only while one
        /// shines.
        /// </summary>
        public List<DeepShape> DeepShapes { get; } = new();

        public bool WantsDeepShapes => Lighting.FarFlashes.Count > 0;

        /// <summary>Where the local player is drawn; the last place when there is no player.</summary>
        public Vector2 LocalPosition { get; set; }

        /// <summary>Tip of the tool in the local player's hand.</summary>
        public Vector3 Muzzle
        {
            get => Vfx.Muzzle;
            set => Vfx.Muzzle = value;
        }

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

        /// <summary>Colour for a picture of the surroundings: darker at night and far from Ember.</summary>
        public Color SceneryTint(string sceneId, Vector2 place)
        {
            var tint = IsNight ? NightLook.Darken(Color.white, Settings.Night) : Color.white;
            if (sceneId == SceneIds.Belt)
            {
                tint = Color.Lerp(tint, Color.black, Space.SceneryDarkAt(place));
            }

            return tint;
        }

        public void BeginFrame(float deltaTime)
        {
            Comfort = ViewComfort.Current;
            Floats.IsCalm = Comfort.IsMotionReduced;
            Vfx.Step(deltaTime, Comfort);
            DeepShapes.Clear();
            ActorShadows.Begin();
            ShadowHeights.Clear();
            foreach (var batch in _batches)
            {
                batch.Clear();
            }
        }

        public void EndFrame(in TripFrame frame)
        {
            Vfx.Draw();
            if (Vfx.TryTakeShake(out var distance, out var seconds))
            {
                Game.Camera.Shake(distance, seconds);
            }

            Effects.Step(frame.DeltaTime);
            Upload(frame.Window.Focus);
        }

        public void Clear()
        {
            foreach (var batch in _batches)
            {
                batch.Clear();
            }

            ActorShadows.Begin();
            Vfx.Clear();
            Effects.Clear();
            Upload(Vector2.zero);
        }

        public void Dispose()
        {
            Effects.Clear();
            if (ActorShadows != null)
            {
                UnityEngine.Object.Destroy(ActorShadows);
            }
            foreach (var renderer in _renderers)
            {
                renderer.Dispose();
            }
        }

        private void Upload(Vector2 focus)
        {
            for (var i = 0; i < _batches.Length; i++)
            {
                _renderers[i].Upload(_batches[i], focus);
            }
        }
    }
}
