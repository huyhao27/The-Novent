using Novent.Core;
using Novent.Core.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// Drives a player's Rigidbody on the XZ space plane from PlayerMovementModel. Only the machine that
    /// owns this player reads input and simulates; other machines will get the pose from the Net adapter.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig _config;

        [Tooltip("Actions asset holding the flight map. Swap for the team asset once the shared input lands.")]
        [SerializeField] private InputActionAsset _inputActions;
        [SerializeField] private string _moveActionPath = "Flight/Move";
        [SerializeField] private string _brakeActionPath = "Flight/Brake";

        [Tooltip("Child flipped left/right to follow FacingSign (the 2D sprite). Optional.")]
        [SerializeField] private Transform _visual;

        private Rigidbody _body;
        private INetSession _session;
        private InputAction _moveAction;
        private InputAction _brakeAction;
        private PlayerMovementModel _model;
        private PlayerId _owner = PlayerId.Local;
        private float _visualBaseScaleX = 1f;

        public PlayerMovementModel Model => _model;
        public bool IsLocallyControlled => _session != null && _session.LocalPlayer == _owner;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            if (_config == null || _inputActions == null)
            {
                Debug.LogError($"{name}: PlayerMotor needs a PlayerMovementConfig and an InputActionAsset.", this);
                enabled = false;
                return;
            }

            _session = Services.Get<INetSession>();
            _moveAction = _inputActions.FindAction(_moveActionPath, throwIfNotFound: true);
            _brakeAction = _inputActions.FindAction(_brakeActionPath, throwIfNotFound: true);
            _model = new PlayerMovementModel(_config, _owner);

            // Flight lives on one plane: gravity or tumbling would fight the model's velocity.
            _body.useGravity = false;
            _body.linearDamping = 0f;
            _body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (_visual != null)
            {
                _visualBaseScaleX = Mathf.Abs(_visual.localScale.x);
            }
        }

        private void OnEnable()
        {
            if (_moveAction != null)
            {
                _moveAction.Enable();
                _brakeAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (_moveAction != null)
            {
                _moveAction.Disable();
                _brakeAction.Disable();
            }
        }

        /// <summary>Called by the network adapter when this player object is given to a player.</summary>
        public void SetOwner(PlayerId owner)
        {
            _owner = owner;
            if (_model != null)
            {
                _model.AssignOwner(owner);
            }
        }

        private void FixedUpdate()
        {
            if (!IsLocallyControlled)
            {
                return;
            }

            var physicsVelocity = _body.linearVelocity;
            _model.SetVelocity(new Vector2(physicsVelocity.x, physicsVelocity.z));
            _model.Step(_moveAction.ReadValue<Vector2>(), _brakeAction.IsPressed(), Time.fixedDeltaTime);

            var velocity = _model.Velocity;
            _body.linearVelocity = new Vector3(velocity.x, 0f, velocity.y);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsLocallyControlled)
            {
                return;
            }

            // The model still holds the pre-contact velocity here (physics ran after FixedUpdate set it),
            // which is the speed the crash should be judged by.
            var contact = collision.GetContact(0);
            var away = transform.position - contact.point;
            var normal = new Vector2(away.x, away.z);
            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = new Vector2(contact.normal.x, contact.normal.z);
            }
            if (_model.RegisterImpact(normal, contact.point))
            {
                var velocity = _model.Velocity;
                _body.linearVelocity = new Vector3(velocity.x, 0f, velocity.y);
            }
        }

        private void LateUpdate()
        {
            if (_visual == null || _model == null)
            {
                return;
            }
            var scale = _visual.localScale;
            scale.x = _visualBaseScaleX * _model.FacingSign;
            _visual.localScale = scale;
        }
    }
}
