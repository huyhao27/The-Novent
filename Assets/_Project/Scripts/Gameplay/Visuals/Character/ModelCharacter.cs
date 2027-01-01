using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// A player's body as a 3D model, one per suit. Opaque, so the depth that painted walls write hides it
    /// behind them.
    /// </summary>
    public sealed class ModelCharacter : MonoBehaviour, ICharacterVisual
    {
        // rad/s of the web build: hips follow slower while standing, so the feet can keep up.
        private const float MovingTurn = 12f * Mathf.Rad2Deg;
        private const float StandingTurn = 8f * Mathf.Rad2Deg;
        private const float MovingSpeed = 0.12f;
        private const float Jump = 1f;
        private const float Blend = 0.15f;
        private const float ChestHeight = 0.9f;
        private const float GhostSeconds = 0.32f;
        private const float GhostAlpha = 0.8f;
        // Web 164 while out of Oxy: a pale red over the whole body and a fast, small roll of the trunk.
        // 0.15, not the web's 0.45: for a crewmate it lasts, and white cloth in pale red read as bare skin.
        private const float ChokeTint = 0.15f;
        private const float ChokeShake = 0.04f * Mathf.Rad2Deg;
        private const float ChokeShakeRate = 26f;

        // StationMovement FootContactLength: u the floor passes under one foot.
        private const float FootContact = 0.5f;
        private const float MostContact = 0.64f;

        // Reduced motion: hanging things are pushed this much as hard, as on the web.
        private const float CalmSwing = 0.3f;

        private static readonly string[] s_legs = { "P", "T" };
        private static readonly string[] s_spine = { "song1", "song2", "song3", "dau" };
        private static readonly int s_stride = Animator.StringToHash("Stride");
        private static readonly int s_once = Animator.StringToHash("Once");
        private static readonly int s_alpha = Shader.PropertyToID("_Alpha");
        private static readonly int s_color = Shader.PropertyToID("_Color");
        private static readonly int s_choke = Shader.PropertyToID("_Choke");
        private static readonly int s_chokeLine = Shader.PropertyToID("_ChokeLine");

        [SerializeField] private Animator _space;
        [SerializeField] private Animator _station;
        [Tooltip("Faint body seen through what stands in front of it.")]
        [SerializeField] private Material _seenThrough;
        [SerializeField] private Material _ghost;

        private readonly List<Renderer> _bodies = new();
        private readonly List<Renderer> _faint = new();
        private readonly List<Ghost> _ghosts = new();
        private readonly Dictionary<string, Transform> _tools = new();
        private readonly Transform[][] _spines = new Transform[2][];
        private Transform _socket;
        // Station legs of a player, right then left: thigh, shin, foot, the helper at the knee.
        private readonly Transform[][] _legs = new Transform[2][];
        private readonly FootLock[] _feet = { new(), new() };
        private float _stride;
        private float _lastStride;
        private float _contact = MostContact;
        private float _speed;
        private readonly List<Hung>[] _hung = { new(), new() };
        private Transform _tool;
        private MaterialPropertyBlock _block;
        private CharacterSuit _suit;
        private CharacterPose _pose;
        private Vector2 _plane;
        private Vector2 _lastPlane;
        private Vector2 _facing = new Vector2(-1f, -1f);
        private Vector2 _aim = Vector2.right;
        private Vector2 _hips = new Vector2(-1f, -1f);
        private string _toolId;
        private string _clip;
        private string _toolClip;
        private float _toolWeight;
        private float _headTurn;
        private float _clipLength;
        private float _clipTime;
        private bool _isToolInUse;
        private bool _isSeenThrough;
        private bool _isVisible = true;
        private bool _isPlaced;

        public Transform Root => transform;

        public void CollectShadowRenderers(List<Renderer> renderers) => renderers.AddRange(_bodies);

        private Animator Body => _suit == CharacterSuit.Space ? _space : _station;

        public Vector3 ToolTip
        {
            get
            {
                var muzzle = _tool != null && _tool.gameObject.activeInHierarchy ? Find(_tool, "muzzle") : null;
                return muzzle != null ? muzzle.position : transform.position + Vector3.up * ChestHeight;
            }
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            // The people of the station have no space suit.
            _suit = _space != null ? CharacterSuit.Space : CharacterSuit.Station;
            _socket = _space != null ? Find(_space.transform, "toolSocket") : null;
            if (_socket != null)
            {
                foreach (Transform tool in _socket)
                {
                    _tools[tool.name] = tool;
                    tool.gameObject.SetActive(false);
                }
            }

            var animators = new[] { _space, _station };
            for (var suit = 0; suit < animators.Length; suit++)
            {
                if (animators[suit] == null)
                {
                    _spines[suit] = new Transform[s_spine.Length];
                    continue;
                }

                _spines[suit] = Array.ConvertAll(s_spine, bone => Find(animators[suit].transform, bone));
                // Bones are turned after the clip; a culled animator would leave the turn to pile up.
                animators[suit].cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            // Residents have no space suit and keep their clips as they are.
            for (var i = 0; i < 2 && _space != null && _station != null; i++)
            {
                var root = _station.transform;
                var side = s_legs[i];
                _legs[i] = new[] { Find(root, "dui" + side), Find(root, "ongChan" + side), Find(root, "banChan" + side), Find(root, "goiPhu" + side) };
            }

            for (var suit = 0; suit < animators.Length && _space != null; suit++)
            {
                if (animators[suit] != null)
                {
                    FindHung(animators[suit].transform, (CharacterSuit)suit == CharacterSuit.Station, _hung[suit]);
                }
            }

            GetComponentsInChildren(true, _bodies);
            _station.gameObject.SetActive(_space == null);
        }

        // The stages lift people over the light sheet. The model goes back under it to take the light and the
        // colour of where it stands, as the painted place does; depth still hides it behind walls.
        private void Start()
        {
            foreach (var body in _bodies)
            {
                body.sortingOrder = 0;
            }
        }

        public void SetSuit(CharacterSuit suit)
        {
            if (_suit == suit || _space == null)
            {
                return;
            }

            _suit = suit;
            _space.gameObject.SetActive(suit == CharacterSuit.Space);
            _station.gameObject.SetActive(suit == CharacterSuit.Station);
            _clip = null;
            _toolClip = null;
            ResetHung();
        }

        public void SetPosition(Vector2 plane, float height = 0f)
        {
            _plane = plane;
            transform.position = new Vector3(plane.x, height, plane.y);
        }

        public void SetPose(CharacterPose pose)
        {
            _pose = pose;
        }

        public void SetStride(float phase)
        {
            _stride = phase;
            if (Body.isActiveAndEnabled)
            {
                Body.SetFloat(s_stride, Mathf.Repeat(phase, 1f));
            }
        }

        public void SetFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0f)
            {
                _facing = direction;
            }
        }

        public void SetAim(Vector2 direction, bool isInUse)
        {
            _isToolInUse = isInUse;
            if (direction.sqrMagnitude > 0f)
            {
                _aim = direction;
            }
        }

        public void SetHeadTurn(float degrees)
        {
            _headTurn = degrees;
        }

        public void SetHeldTool(string toolId, int level)
        {
            _toolId = toolId;
            Transform tool = null;
            if (toolId != null && !(level >= 2 && _tools.TryGetValue(toolId + "_b2", out tool)))
            {
                _tools.TryGetValue(toolId, out tool);
            }

            if (_tool != null && _tool != tool)
            {
                _tool.gameObject.SetActive(false);
            }

            _tool = tool;
        }

        public void SetSeenThrough(bool isSeenThrough)
        {
            _isSeenThrough = isSeenThrough;
        }

        public void SetAlpha(float alpha)
        {
            _block.SetFloat(s_alpha, alpha);
            var isChoking = _pose == CharacterPose.Suffocating;
            _block.SetFloat(s_choke, isChoking ? ChokeTint : 0f);
            // One beat a second.
            var beat = ViewComfort.Current.IsMotionReduced ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.time * 2f * Mathf.PI);
            _block.SetFloat(s_chokeLine, isChoking ? beat : 0f);
            foreach (var body in _bodies)
            {
                body.SetPropertyBlock(_block);
            }
        }

        public void SetVisible(bool isVisible)
        {
            _isVisible = isVisible;
            foreach (var body in _bodies)
            {
                body.enabled = isVisible;
            }
        }

        public void LeaveGhost(Color color)
        {
            var ghost = _ghosts.Find(item => item.Left <= 0f);
            if (ghost == null)
            {
                ghost = new Ghost { Root = new GameObject("Ghost") };
                _ghosts.Add(ghost);
            }

            ghost.Left = GhostSeconds;
            ghost.Tint = Color.Lerp(Color.white, color, 0.55f);
            var used = 0;
            foreach (var body in _bodies)
            {
                if (!body.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (used == ghost.Parts.Count)
                {
                    ghost.Parts.Add(NewPart(ghost.Root.transform));
                }

                var (filter, renderer) = ghost.Parts[used++];
                if (body is SkinnedMeshRenderer skin)
                {
                    skin.BakeMesh(filter.sharedMesh, true);
                }
                else
                {
                    var source = body.GetComponent<MeshFilter>().sharedMesh;
                    filter.sharedMesh.Clear();
                    filter.sharedMesh.vertices = source.vertices;
                    filter.sharedMesh.subMeshCount = source.subMeshCount;
                    for (var i = 0; i < source.subMeshCount; i++)
                    {
                        filter.sharedMesh.SetTriangles(source.GetTriangles(i), i);
                    }
                }

                var materials = new Material[filter.sharedMesh.subMeshCount];
                Array.Fill(materials, _ghost);
                renderer.sharedMaterials = materials;
                filter.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
                filter.transform.localScale = body.transform.lossyScale;
            }

            for (var i = 0; i < ghost.Parts.Count; i++)
            {
                ghost.Parts[i].Renderer.enabled = i < used;
            }

            ghost.Root.SetActive(true);
        }

        public void Release()
        {
            VisualAssets.Destroy(gameObject);
        }

        private void OnDestroy()
        {
            foreach (var ghost in _ghosts)
            {
                foreach (var (filter, _) in ghost.Parts)
                {
                    if (filter != null)
                    {
                        VisualAssets.Destroy(filter.sharedMesh);
                    }
                }

                if (ghost.Root != null)
                {
                    VisualAssets.Destroy(ghost.Root);
                }
            }
        }

        // A re-enabled Animator starts over at its default state.
        private void OnEnable()
        {
            _clip = null;
            _toolClip = null;
        }

        private void Update()
        {
            var delta = Time.deltaTime;
            Turn(delta);
            Play();
            PlayTool(delta);
            Hold(delta);
            Fade(delta);
        }

        private void LateUpdate()
        {
            Twist();
            PlantFeet(Time.deltaTime);
            SwingHung(Time.deltaTime);
            DrawFaint();
        }

        // The pocket in space, Viet's coat flaps and chest lamp and Niamh's hip box on the station.
        private static void FindHung(Transform body, bool isStation, List<Hung> hung)
        {
            var hips = Find(body, "hong");
            // Niamh is the one with a box on her station hip; her pocket swings a little faster.
            var isNiamh = Find(body.parent, "hopHong") != null;
            void Add(string name, float rate, float damping, float most, Transform thigh = null, bool isHeld = false)
            {
                var bone = Find(body, name);
                if (bone != null)
                {
                    hung.Add(new Hung { Bone = bone, Hips = hips, Thigh = thigh, Rate = rate, Damping = damping, Most = most, IsHeld = isHeld });
                }
            }

            if (!isStation)
            {
                Add("tuiHong", isNiamh ? 2.6f : 2.2f, 0.28f, 16f);
                return;
            }

            Add("vatP", 2.6f, 0.3f, 26f, Find(body, "duiP"), true);
            Add("vatT", 2.4f, 0.3f, 26f, Find(body, "duiT"), true);
            Add("denNguc", 2.9f, 0.25f, 8f, null, true);
            Add("hopHong", 3f, 0.3f, 6f, null, true);
        }

        private void ResetHung()
        {
            foreach (var hung in _hung)
            {
                foreach (var item in hung)
                {
                    item.Spring.Reset();
                }
            }
        }

        // Over the clip's own keys, once the body is where it will be drawn.
        private void SwingHung(float delta)
        {
            var strength = ViewComfort.Current.IsMotionReduced ? CalmSwing : 1f;
            var forward = transform.forward;
            var right = transform.right;
            foreach (var item in _hung[(int)_suit])
            {
                item.Spring.Push(item.Bone.position, forward, right, delta, strength);
                var swing = item.Spring.Step(item.Rate, item.Damping, item.Most, delta);
                var back = swing.x;
                if (item.IsHeld)
                {
                    // Hangs straight though the hips lean, never into the body, and a raised thigh throws it up.
                    var lean = item.Hips != null ? Mathf.Asin(Mathf.Clamp(Vector3.Dot(item.Hips.up, forward), -1f, 1f)) * Mathf.Rad2Deg : 0f;
                    var raised = 0f;
                    if (item.Thigh != null && item.Thigh.childCount > 0)
                    {
                        var leg = item.Thigh.GetChild(item.Thigh.childCount - 1).position - item.Thigh.position;
                        raised = Mathf.Atan2(Vector3.Dot(leg, forward), -leg.y) * Mathf.Rad2Deg;
                    }
                    back = Mathf.Min(back - lean * 0.7f, -Mathf.Max(0f, raised - 0.2f * Mathf.Rad2Deg) * 0.5f);
                }

                // Bones rest unturned: +x tips the hanging end back, -z to the wearer's left.
                item.Bone.localRotation = Quaternion.AngleAxis(back, Vector3.right) * Quaternion.AngleAxis(-swing.y, Vector3.forward);
            }
        }

        private void PlantFeet(float delta)
        {
            if (_legs[0] == null || _suit != CharacterSuit.Station || (_clip != "Stand" && _clip != "Walk" && _clip != "Run"))
            {
                _feet[0].Reset();
                _feet[1].Reset();
                return;
            }

            for (var i = 0; i < 2; i++)
            {
                var leg = _legs[i];
                if (leg[0] == null || leg[1] == null || leg[2] == null)
                {
                    continue;
                }

                var ankle = leg[2].position;
                var phase = Mathf.Repeat(_stride - FootLock.ClipLead - 0.5f * i, 1f);
                var at = _feet[i].Step(new Vector2(ankle.x, ankle.z), _speed > MovingSpeed, phase, _contact,
                    _feet[1 - i].IsPlanted, delta, out var lift);
                Reach(leg, new Vector3(at.x, ankle.y + lift * leg[0].lossyScale.y, at.y));
            }
        }

        // Two bones to a point, the knee bending the way the clip had it; the sole keeps its angle.
        private void Reach(Transform[] leg, Vector3 target)
        {
            var (thigh, shin, foot, knee) = (leg[0], leg[1], leg[2], leg[3]);
            var flat = foot.rotation;
            var upper = shin.position - thigh.position;
            var lower = foot.position - shin.position;
            var a = upper.magnitude;
            var b = lower.magnitude;
            if (a < 1e-5f || b < 1e-5f)
            {
                return;
            }

            var far = Mathf.Clamp((target - thigh.position).magnitude, Mathf.Abs(a - b) + 1e-4f, (a + b) * 0.9995f);
            var axis = Vector3.Cross(upper, lower);
            if (axis.sqrMagnitude < 1e-10f)
            {
                axis = transform.right;
            }

            var bend = 180f - Mathf.Acos(Mathf.Clamp((a * a + b * b - far * far) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
            var before = shin.localRotation;
            shin.rotation = Quaternion.AngleAxis(bend - Vector3.Angle(upper, lower), axis.normalized) * shin.rotation;
            if (knee != null)
            {
                knee.localRotation = Quaternion.Slerp(Quaternion.identity, shin.localRotation * Quaternion.Inverse(before), 0.5f)
                    * knee.localRotation;
            }

            thigh.rotation = Quaternion.FromToRotation(foot.position - thigh.position, target - thigh.position) * thigh.rotation;
            foot.rotation = flat;
        }

        // Legs go the way of travel, else where the body faces.
        private void Turn(float delta)
        {
            var step = _plane - _lastPlane;
            var isJump = !_isPlaced || step.magnitude > Jump;
            var isMoving = !isJump && delta > 0f && step.magnitude > MovingSpeed * delta;
            _lastPlane = _plane;
            _isPlaced = true;
            _speed = isMoving ? step.magnitude / delta : 0f;
            if (isJump)
            {
                _feet[0].Reset();
                _feet[1].Reset();
                ResetHung();
            }

            // How long a double step is follows from how far the body went while the clip advanced.
            var advanced = Mathf.Repeat(_stride - _lastStride, 1f);
            _lastStride = _stride;
            if (isMoving && advanced > 0.001f && advanced < 0.5f)
            {
                var length = step.magnitude / advanced;
                _contact = Mathf.Lerp(_contact, Mathf.Min(MostContact, FootContact / Mathf.Max(0.12f, length)), 1f - Mathf.Exp(-10f * delta));
            }

            var wanted = isMoving ? step : _facing;
            var from = new Vector3(_hips.x, 0f, _hips.y);
            var to = new Vector3(wanted.x, 0f, wanted.y);
            var turned = isJump
                ? to
                : Vector3.RotateTowards(from, to, (isMoving ? MovingTurn : StandingTurn) * Mathf.Deg2Rad * delta, 1f);
            _hips = new Vector2(turned.x, turned.z).normalized;
            transform.rotation = Quaternion.LookRotation(new Vector3(_hips.x, 0f, _hips.y));
        }

        private void Play()
        {
            var clip = ModelPose.ClipOf(_suit, _pose, null, false);
            if (_tool != null)
            {
                _tool.gameObject.SetActive(ModelPose.HoldsTool(_suit, _pose, _toolId));
            }

            if (clip == _clip)
            {
                return;
            }

            var hash = Animator.StringToHash(clip);
            if (!Body.HasState(0, hash))
            {
                // A tool without clips of its own.
                hash = Animator.StringToHash(_suit == CharacterSuit.Space ? "Float" : "Stand");
            }

            if (_clip == null)
            {
                Body.Play(hash, 0);
            }
            else
            {
                Body.CrossFadeInFixedTime(hash, Blend, 0);
            }

            _clip = clip;
            var found = Array.Find(Body.runtimeAnimatorController.animationClips, item => item.name == clip);
            _clipLength = found != null ? found.length : 1f;
            _clipTime = 0f;
        }

        // The arms of a held tool over whatever the legs do.
        private void PlayTool(float delta)
        {
            if (Body.layerCount < 2)
            {
                return;
            }

            var clip = ModelPose.HoldsTool(_suit, _pose, _toolId) ? ModelPose.ClipOf(_suit, _pose, _toolId, _isToolInUse) : null;
            var hash = clip != null ? Animator.StringToHash(clip) : 0;
            // A tool without clips of its own leaves the arms alone.
            var isHeld = clip != null && Body.HasState(1, hash);
            if (isHeld && clip != _toolClip)
            {
                if (_toolClip == null)
                {
                    Body.Play(hash, 1);
                }
                else
                {
                    Body.CrossFadeInFixedTime(hash, Blend, 1);
                }
            }

            _toolClip = isHeld ? clip : null;
            // The hidden tool must go at once; only taking one up is eased.
            _toolWeight = isHeld ? Mathf.MoveTowards(_toolWeight, 1f, delta / Blend) : 0f;
            Body.SetLayerWeight(1, _toolWeight);
        }

        // Just short of 1: the clips loop, and 1 would be their first frame again.
        private void Hold(float delta)
        {
            _clipTime += delta;
            Body.SetFloat(s_once, Mathf.Min(_clipTime / _clipLength, 0.999f));
        }

        // After the clip: the spine, the head and the tool (which hangs off the root) turn to the aim.
        private void Twist()
        {
            var look = _toolId != null ? _aim : _facing;
            var twist = ModelPose.TwistOf(_hips, look);
            var spine = _spines[(int)_suit];
            if (spine[0] == null)
            {
                return;
            }

            if (_socket != null && _suit == CharacterSuit.Space)
            {
                var turn = Quaternion.AngleAxis(twist, Vector3.up);
                var pivot = spine[0].position;
                _socket.SetPositionAndRotation(pivot + turn * (_socket.position - pivot), turn * _socket.rotation);
            }

            if (_pose == CharacterPose.Suffocating && !ViewComfort.Current.IsMotionReduced)
            {
                var roll = Mathf.Sin(Time.time * ChokeShakeRate) * ChokeShake;
                spine[0].rotation = Quaternion.AngleAxis(roll, transform.forward) * spine[0].rotation;
            }

            var share = Quaternion.AngleAxis(twist / spine.Length, Vector3.up);
            foreach (var bone in spine)
            {
                bone.rotation = share * bone.rotation;
            }

            var head = spine[spine.Length - 1];
            head.rotation = Quaternion.AngleAxis(_headTurn, Vector3.up) * head.rotation;
        }

        // A second copy of each part that draws only where the body itself is hidden (stencil).
        private void DrawFaint()
        {
            if (_isSeenThrough && _faint.Count == 0)
            {
                foreach (var body in _bodies)
                {
                    // Under the part itself, so it shows and hides with a tool.
                    var copy = Instantiate(body.gameObject, body.transform);
                    copy.transform.localPosition = Vector3.zero;
                    copy.transform.localRotation = Quaternion.identity;
                    copy.transform.localScale = Vector3.one;
                    copy.SetActive(true);
                    // The copy of a tool would bring its children, which are bodies of their own.
                    for (var i = copy.transform.childCount - 1; i >= 0; i--)
                    {
                        DestroyImmediate(copy.transform.GetChild(i).gameObject);
                    }

                    var renderer = copy.GetComponent<Renderer>();
                    var materials = new Material[renderer.sharedMaterials.Length];
                    Array.Fill(materials, _seenThrough);
                    renderer.sharedMaterials = materials;
                    renderer.SetPropertyBlock(null);
                    _faint.Add(renderer);
                }
            }

            for (var i = 0; i < _faint.Count; i++)
            {
                _faint[i].enabled = _isSeenThrough && _isVisible;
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
                tint.a = GhostAlpha * Mathf.Clamp01(ghost.Left / GhostSeconds);
                _block.Clear();
                _block.SetColor(s_color, tint);
                foreach (var (_, renderer) in ghost.Parts)
                {
                    renderer.SetPropertyBlock(_block);
                }

                _block.Clear();
                ghost.Root.SetActive(ghost.Left > 0f);
            }
        }

        private static (MeshFilter, MeshRenderer) NewPart(Transform parent)
        {
            var item = new GameObject("Part");
            item.transform.SetParent(parent, false);
            var filter = item.AddComponent<MeshFilter>();
            filter.sharedMesh = new Mesh();
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sortingOrder = DrawOrder.Actors;
            return (filter, renderer);
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                var found = Find(child, name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private sealed class Hung
        {
            public readonly HangSpring Spring = new();
            public Transform Bone, Hips, Thigh;
            public float Rate, Damping, Most;
            public bool IsHeld;
        }

        private sealed class Ghost
        {
            public readonly List<(MeshFilter Filter, MeshRenderer Renderer)> Parts = new();
            public GameObject Root;
            public float Left;
            public Color Tint;
        }
    }
}
