using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Novent.Gameplay.TripViews
{
    // Character and billboard LateUpdate place the actual pose after TripStage queues its receivers.
    [DefaultExecutionOrder(100)]
    internal sealed class ActorShadows : MonoBehaviour
    {
        private const int People = 4;
        private const int Animals = 3;
        private const int MaskSize = 144;
        private const float WebPixelsPerUnit = 108f;
        private static readonly int s_texture = Shader.PropertyToID("_MaskTex");
        private static readonly int s_main = Shader.PropertyToID("_MainTex");
        private static readonly int s_projection = Shader.PropertyToID("_MaskProjection");
        private static readonly int s_right = Shader.PropertyToID("_ShadowRight");
        private static readonly int s_up = Shader.PropertyToID("_ShadowUp");
        private static readonly int s_box = Shader.PropertyToID("_ShadowBox");
        private static readonly int s_parameters = Shader.PropertyToID("_ShadowParameters");
        private static readonly int s_wave = Shader.PropertyToID("_Wave");

        private readonly Source[] _sources = new Source[People + Animals];
        private readonly List<Renderer> _renderers = new(32);
        private readonly List<Material> _materials = new(8);
        private readonly List<Projection> _projections = new(28);
        private readonly List<MeshRenderer> _pictures = new(28);
        private CommandBuffer _commands;
        private MaterialPropertyBlock _block;
        private Material _mask;
        private Material _floor;
        private Material _deep;
        private Mesh _quad;
        private Mesh _skin;

        public bool IsOn => TripPreview.HasActorShadows && _mask != null;

        public void Begin()
        {
            if (TripPreview.HasActorShadows && _commands == null)
            {
                Initialize();
            }

            for (var i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null)
                {
                    _sources[i].Key = null;
                    _sources[i].HasMask = false;
                }
            }
            _projections.Clear();
        }

        public void Add(object key, Transform root, ICharacterVisual person, Vector2 place, float height, float radius, float priority)
        {
            var from = person != null ? 0 : People;
            var end = person != null ? People : _sources.Length;
            var chosen = from;
            for (var i = from; i < end; i++)
            {
                if (_sources[i] == null || _sources[i].Key == null)
                {
                    chosen = i;
                    break;
                }
                if (_sources[i].Priority > _sources[chosen].Priority)
                {
                    chosen = i;
                }
            }

            var source = _sources[chosen] ??= new Source();
            if (source.Key == null || priority < source.Priority)
            {
                source.Key = key;
                source.Root = root;
                source.Person = person;
                source.Place = place;
                source.Height = height;
                source.Radius = radius;
                source.Priority = priority;
            }
        }

        public bool Drop(object key, Vector3 center, Vector2 way, float offset, float size, float alpha, float blur, bool isFloor)
        {
            var source = Find(key);
            if (source == null)
            {
                return false;
            }
            if (alpha <= 0f)
            {
                return true;
            }

            var shift = Mathf.Max(offset, source.Person == null ? source.Radius * 2f : 0f);
            var screen = IsoView.ToScreen(way);
            center += IsoView.Right * (screen.x * shift) + IsoView.Up * (screen.y * shift);
            _projections.Add(new Projection(source, center, screen, size, alpha, blur, isFloor));
            return true;
        }

        public bool FromLamp(ShadowCaster caster, Vector2 way, float dark, float weight)
        {
            var person = caster.IsPerson;
            var alpha = Mathf.Clamp(dark * 1.2f, person ? 0.68f : 0.35f, person ? 0.78f : 0.65f) * weight;
            return Drop(caster.SilhouetteKey, caster.Position.ToWorld(ShapeBatch.GroundHeight), way.normalized,
                person ? 0f : Mathf.Max(way.magnitude, caster.Height * 1.4f), 1f, alpha, person ? 2f : 4f, true);
        }

        private Source Find(object key)
        {
            if (key != null && IsOn)
            {
                for (var i = 0; i < _sources.Length; i++)
                {
                    var source = _sources[i];
                    if (source != null && Equals(source.Key, key))
                    {
                        return source;
                    }
                }
            }
            return null;
        }

        private void LateUpdate()
        {
            var used = 0;
            for (var i = 0; i < _projections.Count; i++)
            {
                var projection = _projections[i];
                var source = projection.Source;
                if (!source.HasMask && !Capture(source))
                {
                    continue;
                }

                if (used == _pictures.Count)
                {
                    var item = new GameObject("Actor shadow");
                    item.transform.SetParent(transform, false);
                    item.AddComponent<MeshFilter>().sharedMesh = _quad;
                    var picture = item.AddComponent<MeshRenderer>();
                    picture.shadowCastingMode = ShadowCastingMode.Off;
                    picture.receiveShadows = false;
                    _pictures.Add(picture);
                }
                Draw(_pictures[used++], projection);
            }
            for (var i = used; i < _pictures.Count; i++)
            {
                _pictures[i].enabled = false;
            }
        }

        private bool Capture(Source source)
        {
            if (source.Root == null)
            {
                return false;
            }

            _renderers.Clear();
            if (source.Person != null)
            {
                source.Person.CollectShadowRenderers(_renderers);
            }
            else
            {
                source.Root.GetComponentsInChildren(false, _renderers);
            }

            var origin = source.Place.ToWorld(source.Person == null ? source.Height : 0f);
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = -min;
            foreach (var part in _renderers)
            {
                if (!CanCapture(part))
                {
                    continue;
                }
                var bounds = part.bounds;
                var center = OnScreen(bounds.center - origin);
                var radius = new Vector2(Vector3.Dot(bounds.extents, new Vector3(IsoView.Squash, 0f, IsoView.Squash)),
                    Vector3.Dot(bounds.extents, IsoView.Up));
                min = Vector2.Min(min, center - radius);
                max = Vector2.Max(max, center + radius);
            }

            if (float.IsPositiveInfinity(min.x))
            {
                return false;
            }

            var pad = Vector2.one * 0.45f;
            min -= pad;
            max += pad;
            source.Box = new Vector4(min.x, min.y, max.x - min.x, max.y - min.y);
            if (source.Texture == null)
            {
                source.Texture = new RenderTexture(MaskSize, MaskSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = "Actor shadow mask",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            var view = Matrix4x4.identity;
            view.SetRow(0, new Vector4(IsoView.Right.x, IsoView.Right.y, IsoView.Right.z, -Vector3.Dot(IsoView.Right, origin)));
            view.SetRow(1, new Vector4(IsoView.Up.x, IsoView.Up.y, IsoView.Up.z, -Vector3.Dot(IsoView.Up, origin)));
            var projection = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(min.x, max.x, min.y, max.y, -1f, 1f), true) * view;
            _commands.Clear();
            _commands.SetRenderTarget(source.Texture);
            _commands.ClearRenderTarget(false, true, Color.clear);
            foreach (var part in _renderers)
            {
                if (!CanCapture(part))
                {
                    continue;
                }

                Mesh mesh;
                if (part is SkinnedMeshRenderer skin)
                {
                    if (skin.sharedMesh == null)
                    {
                        continue;
                    }
                    // Execute before reusing the baked mesh for the next skinned part.
                    ExecuteMask(source.Texture);
                    skin.BakeMesh(_skin);
                    mesh = _skin;
                }
                else if (part.TryGetComponent<MeshFilter>(out var filter))
                {
                    mesh = filter.sharedMesh;
                }
                else
                {
                    continue;
                }

                if (mesh == null)
                {
                    continue;
                }

                _materials.Clear();
                part.GetSharedMaterials(_materials);
                part.GetPropertyBlock(_block);
                var texture = _block.GetTexture(s_main);
                var wave = _block.GetVector(s_wave);
                _block.Clear();
                _block.SetMatrix(s_projection, projection);
                _block.SetVector(s_wave, wave);
                for (var sub = 0; sub < mesh.subMeshCount && sub < _materials.Count; sub++)
                {
                    var material = _materials[sub];
                    var art = texture != null ? texture : material != null && material.HasProperty(s_main) ? material.GetTexture(s_main) : null;
                    _block.SetTexture(s_texture, art != null ? art : Texture2D.whiteTexture);
                    _commands.DrawMesh(mesh, part.localToWorldMatrix, _mask, sub, 0, _block);
                }
                if (part is SkinnedMeshRenderer)
                {
                    ExecuteMask(source.Texture);
                }
            }
            ExecuteMask(source.Texture);
            source.HasMask = true;
            return true;
        }

        private void ExecuteMask(RenderTexture target)
        {
            var previous = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(_commands);
            RenderTexture.active = previous;
            _commands.Clear();
            _commands.SetRenderTarget(target);
        }

        private static bool CanCapture(Renderer part)
        {
            return part != null && part.enabled && part.gameObject.activeInHierarchy &&
                (part is MeshRenderer || part is SkinnedMeshRenderer);
        }

        private static Vector2 OnScreen(Vector3 offset) => new(Vector3.Dot(offset, IsoView.Right), Vector3.Dot(offset, IsoView.Up));

        private void Draw(MeshRenderer picture, in Projection projection)
        {
            var source = projection.Source;
            var direction = projection.Direction.normalized;
            var length = source.Person == null ? 0.35f : 0.85f;
            var slope = direction.x * length;
            var squash = Mathf.Max(0.55f, Mathf.Abs(direction.y * length)) * (direction.y < 0f ? -1f : 1f);
            var up = IsoView.Right * slope + IsoView.Up * squash;
            picture.transform.position = projection.Center;
            picture.sortingOrder = projection.IsFloor ? DrawOrder.Haze.SortingOrder : DrawOrder.Fog.SortingOrder;
            picture.sharedMaterial = projection.IsFloor ? _floor : _deep;

            _block.Clear();
            _block.SetTexture(s_texture, source.Texture);
            _block.SetVector(s_right, IsoView.Right * projection.Size);
            _block.SetVector(s_up, up * projection.Size);
            _block.SetVector(s_box, source.Box);
            var blur = Mathf.Max(2f, projection.Blur) / (WebPixelsPerUnit * projection.Size);
            _block.SetVector(s_parameters, new Vector4(projection.Alpha, blur / source.Box.z, blur / source.Box.w, 0f));
            picture.SetPropertyBlock(_block);
            picture.enabled = true;
        }

        private void Initialize()
        {
            _commands = new CommandBuffer { name = "Actor shadow mask" };
            var shader = Resources.Load<Shader>("ActorShadow");
            if (shader == null || !shader.isSupported)
            {
                return;
            }

            _block = new MaterialPropertyBlock();
            _mask = new Material(shader);
            _floor = new Material(shader) { renderQueue = DrawOrder.Haze.Queue + 1 };
            _deep = new Material(shader) { renderQueue = DrawOrder.Fog.Queue + 1 };
            _skin = new Mesh { name = "Actor shadow skin" };
            _skin.MarkDynamic();
            _quad = new Mesh { name = "Actor shadow receiver" };
            _quad.vertices = new[] { Vector3.zero, Vector3.right, Vector3.one, Vector3.up };
            _quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            _quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _quad.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
        }

        private void OnDestroy()
        {
            _commands?.Release();
            foreach (var source in _sources)
            {
                if (source?.Texture != null)
                {
                    source.Texture.Release();
                    Destroy(source.Texture);
                }
            }
            Destroy(_quad);
            Destroy(_skin);
            Destroy(_mask);
            Destroy(_floor);
            Destroy(_deep);
        }

        private sealed class Source
        {
            public object Key;
            public Transform Root;
            public ICharacterVisual Person;
            public Vector2 Place;
            public float Height;
            public float Radius;
            public float Priority;
            public RenderTexture Texture;
            public Vector4 Box;
            public bool HasMask;
        }

        private readonly struct Projection
        {
            public readonly Source Source;
            public readonly Vector3 Center;
            public readonly Vector2 Direction;
            public readonly float Size;
            public readonly float Alpha;
            public readonly float Blur;
            public readonly bool IsFloor;

            public Projection(Source source, Vector3 center, Vector2 direction, float size, float alpha, float blur, bool isFloor)
            {
                Source = source;
                Center = center;
                Direction = direction;
                Size = size;
                Alpha = alpha;
                Blur = blur;
                IsFloor = isFloor;
            }
        }
    }
}
