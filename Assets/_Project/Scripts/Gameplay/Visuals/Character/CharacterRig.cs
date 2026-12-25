using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Stand-in astronaut built from primitives, 1 u tall, animated by code. Pivot at the feet,
    /// facing +z of its body.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour, ICharacterVisual
    {
        private const float TurnDegreesPerSecond = 720f;
        private const float PoseBlendPerSecond = 12f;

        private Transform _body;
        private Transform _torso;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private ISpriteView _tool;
        private string _toolId;
        private CharacterPose _pose;
        private float _stepRate = 2f;
        private float _stride;
        private CharacterJoints _joints;
        private Vector2 _facing = new Vector2(-1f, -1f);
        private Vector2 _aim = Vector2.right;

        public Transform Root => transform;

        public Transform ToolSocket { get; private set; }

        public void Build(VisualAssets assets, ISpriteView tool, Color accent)
        {
            _tool = tool;
            _tool.SetVisible(false);
            var parts = new AstronautBuilder(assets, accent);
            _body = parts.Joint("Body", transform, Vector3.zero);
            _torso = parts.Joint("Torso", _body, new Vector3(0f, AstronautBuilder.HipHeight, 0f));
            parts.BuildTorso(_torso);
            _leftArm = parts.BuildArm(_torso, -1f);
            _rightArm = parts.BuildArm(_torso, 1f);
            _leftLeg = parts.BuildLeg(_body, -1f);
            _rightLeg = parts.BuildLeg(_body, 1f);
            ToolSocket = parts.Joint("ToolSocket", _rightArm, AstronautBuilder.HandOffset);
            _body.rotation = Facing();
        }

        public void SetPosition(Vector2 plane, float height = 0f)
        {
            transform.position = new Vector3(plane.x, height, plane.y);
        }

        public void SetPose(CharacterPose pose)
        {
            _pose = pose;
        }

        public void SetStepRate(float stepsPerSecond)
        {
            _stepRate = stepsPerSecond;
        }

        public void SetFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0f)
            {
                _facing = direction;
            }
        }

        public void SetAim(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0f)
            {
                _aim = direction;
            }
        }

        public void SetHeldTool(string toolId)
        {
            if (_toolId == toolId)
            {
                return;
            }
            _toolId = toolId;
            _tool.SetVisible(toolId != null);
            if (toolId != null)
            {
                _tool.Show(toolId, VisualStates.Held);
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

        private void LateUpdate()
        {
            var delta = Time.deltaTime;
            _body.rotation = Quaternion.RotateTowards(_body.rotation, Facing(), TurnDegreesPerSecond * delta);
            _stride = Mathf.Repeat(_stride + _stepRate * delta, 1f);
            Apply(CharacterPoses.Evaluate(_pose, Time.time, _stride), Mathf.Clamp01(PoseBlendPerSecond * delta));
            if (_toolId != null)
            {
                _tool.Root.position = ToolSocket.position;
                _tool.SetFlip(IsoProjection.PointsLeft(_aim));
            }
        }

        private Quaternion Facing()
        {
            var direction = _pose == CharacterPose.Aim ? _aim : _facing;
            return Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y));
        }

        private void Apply(CharacterJoints target, float blend)
        {
            _joints.Lean = Mathf.Lerp(_joints.Lean, target.Lean, blend);
            _joints.Tilt = Mathf.Lerp(_joints.Tilt, target.Tilt, blend);
            _joints.LeftArm = Mathf.Lerp(_joints.LeftArm, target.LeftArm, blend);
            _joints.RightArm = Mathf.Lerp(_joints.RightArm, target.RightArm, blend);
            _joints.ArmSpread = Mathf.Lerp(_joints.ArmSpread, target.ArmSpread, blend);
            _joints.LeftLeg = Mathf.Lerp(_joints.LeftLeg, target.LeftLeg, blend);
            _joints.RightLeg = Mathf.Lerp(_joints.RightLeg, target.RightLeg, blend);
            _joints.Bob = target.Bob;

            // Leaning the whole body about the hips keeps the feet trailing behind a flyer.
            _body.localPosition = new Vector3(0f, _joints.Bob, 0f);
            _torso.localRotation = Quaternion.Euler(_joints.Lean, 0f, _joints.Tilt);
            _leftArm.localRotation = Quaternion.Euler(-_joints.LeftArm, 0f, -_joints.ArmSpread);
            _rightArm.localRotation = Quaternion.Euler(-_joints.RightArm, 0f, _joints.ArmSpread);
            _leftLeg.localRotation = Quaternion.Euler(-_joints.LeftLeg, 0f, 0f);
            _rightLeg.localRotation = Quaternion.Euler(-_joints.RightLeg, 0f, 0f);
        }
    }
}
