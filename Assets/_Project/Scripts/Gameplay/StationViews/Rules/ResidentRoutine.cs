using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// The day of a rescued person who has a 3D body (GD-182): work at their place, now and then a round to
    /// stand somewhere or sit down, and stop for whoever talks to them. The numbers are those of the web build.
    /// Each machine runs its own and nothing is saved.
    /// </summary>
    public sealed class ResidentRoutine
    {
        private const float BodyRadius = 0.4f;
        private const float CellSize = 0.25f;

        // u/s^2: heavier than the player.
        private const float Acceleration = 4f;

        // Somebody standing in the way: closer than this they walk round them, or wait, u and s.
        private const float BlockedRange = 0.75f;
        private const float DetourRadius = 0.55f;
        private const float DetourEvery = 0.5f;
        private const float GiveUpSeconds = 5f;

        private const float AfterTalk = 1f;

        // Turning the head to the player: from this near until this far, u, and degrees.
        private const float LookFrom = 2f;
        private const float LookUntil = 2.5f;
        private const float LookLimit = 70f;

        // A glance to one side on the way, every so many seconds.
        private const float GlanceSeconds = 0.6f;
        private const float GlanceDegrees = 45f;

        // Two who meet stop and look at each other: u, s, s.
        private const float MeetRange = 1.2f;
        private const float MeetSeconds = 3f;
        private const float MeetPause = 60f;

        // They put their feet this far in front of a chair, towards the table.
        private const float SeatStep = 0.17f;
        private static readonly Rect s_mapTable = Rect.MinMaxRect(-4.45f, 1.62f, -2.35f, 2.97f);

        private static readonly Dictionary<string, Habit> s_habits = new()
        {
            ["ingrid"] = new Habit
            {
                Speed = 1.2f,
                Places = new[] { new Vector2(-5f, 1.07f), new Vector2(-0.21f, 4.83f), new Vector2(-0.79f, -4.23f) },
                Chairs = new[] { new Vector2(-3.01f, 0.87f), new Vector2(-1.77f, 1.83f) }
            },
            ["linh"] = new Habit
            {
                Speed = 1.4f,
                Places = new[] { new Vector2(-6.08f, 3.17f), new Vector2(0.64f, 3.73f), new Vector2(-0.14f, 8.86f) },
                Chairs = new[] { new Vector2(-5.01f, 2.65f), new Vector2(-3.84f, 3.46f) },
                // In the evening she stays at the communication desk.
                StaysInEvening = true,
                GlanceEvery = 4f
            }
        };

        private enum Doing
        {
            Work,
            Go,
            Stand,
            Sit,
            Return
        }

        private readonly StationResident _resident;
        private readonly StationPlan _plan;
        private readonly Habit _habit;
        private readonly Func<float, float, float> _between;
        private readonly List<Vector2> _path = new();
        private Doing _doing = Doing.Work;
        private Vector2 _position;
        private Vector2 _home;
        private Vector2 _look;
        private Vector2 _seatLook;
        private bool _isSeatChosen;
        private bool _isPlaced;
        private bool _isNear;
        private bool _isTalking;
        private float _speed;
        private float _left;
        private float _worked;
        private float _goAfter;
        private float _patience;
        private float _blocked;
        private float _talkLeft;
        private float _meetLeft;
        private float _time;
        private float _metUntil = -MeetPause;

        /// <param name="between">A random number from the first to the second.</param>
        public ResidentRoutine(StationResident resident, StationPlan plan, Func<float, float, float> between)
        {
            _resident = resident;
            _plan = plan;
            _between = between;
            _habit = s_habits[resident.Plan.Id];
            _look = Facing = HomeFacing;
            _left = between(25f, 45f);
            _goAfter = between(60f, 90f);
        }

        public static bool Has(string id) => s_habits.ContainsKey(id);

        public string Id => _resident.Plan.Id;

        public float WalkSpeed => _habit.Speed;

        /// <summary>Where the body looks, on the plane.</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>Degrees the head is turned off the body, about the up axis.</summary>
        public float HeadTurn { get; private set; }

        public CharacterPose Pose { get; private set; } = CharacterPose.Idle;

        private bool IsMoving => _path.Count > 0;

        // At work the pictures of some face left, others right; both along the screen diagonal.
        private Vector2 HomeFacing => (_resident.Plan.IsPostFlipped ? Vector2.one : -Vector2.one).normalized;

        /// <summary>The player pressed talk, or a line of theirs is on screen.</summary>
        public void Talk(bool isOnScreen)
        {
            _isTalking = isOnScreen;
            _talkLeft = AfterTalk;
        }

        public void EndTalk()
        {
            _isTalking = false;
        }

        /// <param name="player">Where the local player is, or null when not in the station.</param>
        /// <param name="isGuided">The guide points at their room, so they wait there.</param>
        public void Step(float deltaTime, Vector2? player, bool isEvening, bool isAsleep, bool isGuided)
        {
            _time += deltaTime;
            if (!_isPlaced)
            {
                // Whoever is in the station on the way in is at their place already.
                _isPlaced = true;
                _home = _position = _resident.Home;
            }

            if ((_resident.Home - _home).sqrMagnitude > 0.0025f)
            {
                // Their room has just been repaired.
                _home = _resident.Home;
                GoHome();
            }

            var toPlayer = player.HasValue ? player.Value - _position : Vector2.positiveInfinity;
            var distance = toPlayer.magnitude;
            _isNear = _isNear ? distance < LookUntil : distance < LookFrom;
            var isFree = _resident.IsAtPost && !isAsleep && !(_habit.StaysInEvening && isEvening) && !isGuided;

            if (_isTalking || _talkLeft > 0f)
            {
                _talkLeft = _isTalking ? AfterTalk : _talkLeft - deltaTime;
                _speed = 0f;
                if (distance > 0.05f && player.HasValue)
                {
                    _look = toPlayer / distance;
                }
            }
            else if (_meetLeft > 0f)
            {
                _meetLeft -= deltaTime;
                _speed = 0f;
                if (_meetLeft <= 0f)
                {
                    _look = IsMoving ? (_path[0] - _position).normalized : HomeFacing;
                }
            }
            else
            {
                if (!isFree && _doing is Doing.Go or Doing.Stand or Doing.Sit)
                {
                    GoHome();
                }

                if (IsMoving)
                {
                    Walk(deltaTime, player);
                }
                else
                {
                    Stay(deltaTime, isFree);
                }
            }

            Facing = _look;
            TurnHead(deltaTime, toPlayer);
            Pose = PoseNow(isAsleep);
            _resident.Roam(_position, _plan.RoomAt(_position));
        }

        /// <summary>Two of them close to each other stop and turn to one another.</summary>
        public static void Meet(ResidentRoutine first, ResidentRoutine second)
        {
            var between = second._position - first._position;
            var distance = between.magnitude;
            if (distance >= MeetRange || distance < 0.05f || (!first.IsMoving && !second.IsMoving)
                || !first.CanMeet || !second.CanMeet)
            {
                return;
            }

            first.Greet(between / distance);
            second.Greet(-between / distance);
        }

        private bool CanMeet => !_isTalking && _talkLeft <= 0f && _doing != Doing.Sit && _time - _metUntil >= MeetPause;

        private void Greet(Vector2 towards)
        {
            _meetLeft = MeetSeconds;
            _metUntil = _time + MeetSeconds;
            _look = towards;
        }

        private void Walk(float deltaTime, Vector2? player)
        {
            if (player.HasValue && IsInTheWay(player.Value, _path))
            {
                var isDetourDue = _blocked % DetourEvery < deltaTime;
                _blocked += deltaTime;
                if (!(isDetourDue && TryDetour(player.Value)))
                {
                    _speed = 0f;
                    if (_blocked > GiveUpSeconds && _doing == Doing.Go)
                    {
                        _blocked = 0f;
                        GoHome();
                    }

                    return;
                }
            }

            _blocked = 0f;
            _patience -= deltaTime;
            var left = Length(_path);
            _speed = Mathf.Min(_habit.Speed, _speed + Acceleration * deltaTime, Mathf.Sqrt(2f * Acceleration * left) + 0.2f);
            var step = _speed * deltaTime;
            while (step > 0f && IsMoving)
            {
                var way = _path[0] - _position;
                var length = way.magnitude;
                if (length > 0.001f)
                {
                    _look = way / length;
                }

                if (length > step)
                {
                    _position += _look * step;
                    return;
                }

                _position = _path[0];
                _path.RemoveAt(0);
                step -= length;
            }

            if (_patience < 0f && _doing == Doing.Go && IsMoving)
            {
                GoHome();
            }
            else if (!IsMoving)
            {
                Arrive();
            }
        }

        private void Arrive()
        {
            _speed = 0f;
            if (_doing == Doing.Go)
            {
                _doing = _isSeatChosen ? Doing.Sit : Doing.Stand;
                _left = _isSeatChosen ? _between(9f, 18f) : _between(6f, 12f);
            }
            else
            {
                StartWork();
            }
        }

        private void StartWork()
        {
            _doing = Doing.Work;
            _left = _between(25f, 45f);
            _goAfter = _between(60f, 90f);
            _worked = 0f;
            _look = HomeFacing;
        }

        private void Stay(float deltaTime, bool isFree)
        {
            _speed = 0f;
            _left -= deltaTime;
            if (_doing == Doing.Sit)
            {
                _look = _seatLook;
            }

            if (_doing is Doing.Stand or Doing.Sit)
            {
                if (_left <= 0f)
                {
                    GoHome();
                }

                return;
            }

            if (isFree)
            {
                _worked += deltaTime;
            }

            _look = HomeFacing;
            if (_left > 0f)
            {
                return;
            }

            _left = _between(25f, 45f);
            if (isFree && _worked >= _goAfter)
            {
                GoOut();
            }
        }

        // Somewhere to stand, or a chair.
        private void GoOut()
        {
            var places = _habit.Places.Length;
            var pick = Mathf.Min((int)_between(0f, places + _habit.Chairs.Length), places + _habit.Chairs.Length - 1);
            _isSeatChosen = pick >= places;
            var target = _isSeatChosen ? SeatBefore(_habit.Chairs[pick - places], out _seatLook) : _habit.Places[pick];
            if (TryPath(_plan.Geometry, target, _path))
            {
                _doing = Doing.Go;
                _patience = Length(_path) / _habit.Speed + GiveUpSeconds;
            }
        }

        private void GoHome()
        {
            if ((_position - _home).sqrMagnitude < 0.0025f)
            {
                _path.Clear();
                _doing = Doing.Work;
            }
            else if (TryPath(_plan.Geometry, _home, _path))
            {
                _doing = Doing.Return;
            }
            else
            {
                // shortcut: no way back only when the floor changed under their feet; they are set down at home.
                _position = _home;
                _path.Clear();
                StartWork();
            }
        }

        /// <summary>Where the feet go to sit on a chair, and which way one then looks.</summary>
        public static Vector2 SeatBefore(Vector2 chair, out Vector2 look)
        {
            var edge = new Vector2(Mathf.Clamp(chair.x, s_mapTable.xMin, s_mapTable.xMax),
                Mathf.Clamp(chair.y, s_mapTable.yMin, s_mapTable.yMax));
            look = (edge - chair).normalized;
            return chair + look * SeatStep;
        }

        // The places stand close to furniture, where no grid cell is open: the last bit is walked straight.
        private bool TryPath(IMapGeometry geometry, Vector2 target, List<Vector2> path)
        {
            var finder = new GridPathfinder(geometry, BodyRadius, CellSize);
            if (!finder.SetTarget(target) || !finder.TryGetPath(_position, path))
            {
                path.Clear();
                return false;
            }

            if ((path[path.Count - 1] - target).sqrMagnitude > 0.0001f)
            {
                path.Add(target);
            }

            return true;
        }

        private bool IsInTheWay(Vector2 player, List<Vector2> path)
        {
            var toPlayer = player - _position;
            // The first cell of a fresh way may be the one stood on.
            var next = path.Count > 1 && (path[0] - _position).sqrMagnitude < CellSize * CellSize ? path[1] : path[0];
            return toPlayer.magnitude < BlockedRange && Vector2.Dot(toPlayer.normalized, (next - _position).normalized) > 0.3f;
        }

        private bool TryDetour(Vector2 player)
        {
            var solids = new List<MapSolid>(_plan.Geometry.Solids)
            {
                MapSolid.Circle("resident:detour", FurnitureKinds.Stool, player, DetourRadius - BodyRadius, 0f)
            };
            var round = new List<Vector2>();
            if (!TryPath(new MapGeometry(solids, _plan.Geometry.Bounds), _path[_path.Count - 1], round) || IsInTheWay(player, round))
            {
                return false;
            }

            _path.Clear();
            _path.AddRange(round);
            return true;
        }

        private float Length(List<Vector2> path)
        {
            var length = 0f;
            var from = _position;
            foreach (var point in path)
            {
                length += Vector2.Distance(from, point);
                from = point;
            }

            return length;
        }

        private void TurnHead(float deltaTime, Vector2 toPlayer)
        {
            var wanted = 0f;
            if (_isNear && !_isTalking && _talkLeft <= 0f)
            {
                // Vector2 angles run counter-clockwise on the plane, yaw about +y runs the other way.
                wanted = Mathf.Clamp(-Vector2.SignedAngle(Facing, toPlayer), -LookLimit, LookLimit);
            }
            else if (_habit.GlanceEvery > 0f && _speed > 0.1f && _time % _habit.GlanceEvery < GlanceSeconds)
            {
                wanted = (int)(_time / _habit.GlanceEvery) % 2 == 1 ? GlanceDegrees : -GlanceDegrees;
            }

            // There in about 0.3 s.
            HeadTurn += (wanted - HeadTurn) * Mathf.Min(1f, deltaTime / 0.1f);
        }

        private CharacterPose PoseNow(bool isAsleep)
        {
            if (_isTalking || _talkLeft > 0f || _meetLeft > 0f)
            {
                return CharacterPose.Idle;
            }

            if (IsMoving)
            {
                return _blocked > 0f ? CharacterPose.Idle : CharacterPose.Walk;
            }

            return _doing switch
            {
                Doing.Sit => CharacterPose.Sit,
                Doing.Stand => CharacterPose.Rest,
                Doing.Work when _resident.IsAtPost && !isAsleep => CharacterPose.Work,
                _ => CharacterPose.Idle
            };
        }

        private sealed class Habit
        {
            public float Speed;
            public Vector2[] Places;
            public Vector2[] Chairs;
            public bool StaysInEvening;
            public float GlanceEvery;
        }
    }
}
