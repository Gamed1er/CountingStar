using CountingStar.Planet;
using UnityEngine;

namespace CountingStar.Player
{
    /// <summary>
    /// Rigidbody character that walks on the spherical planet.
    /// Each physics step it: keeps the body upright relative to the planet centre,
    /// applies <see cref="PlanetGravity"/>, and drives velocity on the local tangent plane.
    /// The body only ever rotates to stay upright; facing is handled by <see cref="PlayerLook"/>
    /// on a child "head" transform, which also gives the movement direction.
    /// Pivot is at the feet.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Yaw pivot; its forward/right define the movement direction.")]
        [SerializeField] Transform head;

        [Header("Movement")]
        [SerializeField] float walkSpeed = 4.2f;
        [SerializeField] float runSpeed = 7f;
        [SerializeField] float groundAcceleration = 40f;
        [SerializeField, Range(0f, 1f)] float airControl = 0.3f;
        [SerializeField] float jumpHeight = 1.2f;

        [Header("Ground check")]
        [SerializeField] float groundCheckDistance = 0.15f;
        [SerializeField] LayerMask groundMask = ~(1 << 2); // everything except Ignore Raycast (the player's layer)

        Rigidbody body;
        CapsuleCollider capsule;
        Vector2 moveInput;
        bool sprinting;
        bool jumpQueued;

        public bool IsGrounded { get; private set; }
        /// <summary>Scales walk/run speed, e.g. slowed down while aiming.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        public void SetMoveInput(Vector2 input) => moveInput = Vector2.ClampMagnitude(input, 1f);
        public void SetSprint(bool value) => sprinting = value;
        public void QueueJump() => jumpQueued = true;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();

            body.useGravity = false;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Velocity is set directly every step; friction would only fight it.
            capsule.material = new PhysicsMaterial("Player (frictionless)")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0f,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };
        }

        void FixedUpdate()
        {
            Vector3 up = PlanetGravity.UpAt(body.position);

            // Smallest rotation that makes the body upright: keeps facing, no flip at the poles.
            Quaternion upright = Quaternion.FromToRotation(body.rotation * Vector3.up, up) * body.rotation;
            body.MoveRotation(upright);

            body.AddForce(PlanetGravity.GravityAt(body.position), ForceMode.Acceleration);

            IsGrounded = CheckGround(up);

            Vector3 velocity = body.linearVelocity;
            Vector3 vertical = Vector3.Project(velocity, up);
            Vector3 horizontal = velocity - vertical;

            Vector3 forward = Vector3.ProjectOnPlane(head.forward, up).normalized;
            Vector3 right = Vector3.Cross(up, forward);
            float speed = (sprinting ? runSpeed : walkSpeed) * SpeedMultiplier;
            Vector3 desired = (forward * moveInput.y + right * moveInput.x) * speed;

            float accel = groundAcceleration * (IsGrounded ? 1f : airControl);
            horizontal = Vector3.MoveTowards(horizontal, desired, accel * Time.fixedDeltaTime);

            if (jumpQueued && IsGrounded)
            {
                vertical = up * Mathf.Sqrt(2f * PlanetGravity.Acceleration * jumpHeight);
            }
            jumpQueued = false;

            body.linearVelocity = horizontal + vertical;
        }

        bool CheckGround(Vector3 up)
        {
            float radius = capsule.radius * 0.95f;
            Vector3 origin = body.position + up * (capsule.radius + 0.05f);
            return Physics.SphereCast(origin, radius, -up, out _, groundCheckDistance + 0.05f,
                groundMask, QueryTriggerInteraction.Ignore);
        }
    }
}
