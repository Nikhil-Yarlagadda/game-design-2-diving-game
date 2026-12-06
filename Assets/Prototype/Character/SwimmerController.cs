using UnityEngine;
using UnityEngine.InputSystem;

namespace DivingPrototype
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class SwimmerController : MonoBehaviour
    {
        private const float TurnResponse = 1f;

        [SerializeField, Min(0f)] private float maxSpeed = 2.75f;
        [SerializeField, Min(0f)] private float acceleration = 1.8f;
        [SerializeField, Min(0f)] private float deceleration = 2.5f;

        private Rigidbody2D body;
        private Vector2 input;
        public bool MovementLocked { get; private set; }
        public bool PropulsionLocked { get; set; }
        /// <summary>Whether swimming input is currently propelling the diver.</summary>
        internal bool IsPropelling => !MovementLocked && !PropulsionLocked && input.sqrMagnitude > 0f
            && body.linearVelocity.sqrMagnitude > .01f;
        public void SetMovementLocked(bool locked)
        {
            MovementLocked = locked;
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (locked) body.linearVelocity = Vector2.zero;
        }
        [SerializeField] private PolygonCollider2D[] kelpZones = new PolygonCollider2D[0];
        internal System.Collections.Generic.IReadOnlyList<PolygonCollider2D> KelpZones => kelpZones;
        public float SpeedMultiplier { get; private set; } = 1f;
        public float EquipmentSpeed { get; set; } = 1f;
        public float BreathingSpeed { get; set; } = 1f;

        private void Awake() => body = GetComponent<Rigidbody2D>();

        private static Vector2 ReadMovementInput()
        {
            var keyboard = Keyboard.current;
            return keyboard == null ? Vector2.zero : Vector2.ClampMagnitude(new Vector2(
                (keyboard.dKey.isPressed ? 1 : 0)
                - (keyboard.aKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed ? 1 : 0)
                - (keyboard.sKey.isPressed ? 1 : 0)), 1f);
        }
        private void Update() => input = MovementLocked || PropulsionLocked ? Vector2.zero : ReadMovementInput();

        /// <summary>Turns the diver toward the current propulsion input and holds its facing while coasting.</summary>
        private void LateUpdate()
        {
            if (MovementLocked || PropulsionLocked || input.sqrMagnitude == 0f) return;

            // The diver artwork faces up in its source image.
            float targetAngle = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg - 90f;
            float angle = Mathf.LerpAngle(transform.eulerAngles.z, targetAngle, 1f - Mathf.Exp(-TurnResponse * Time.deltaTime));
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void FixedUpdate()
        {
            if (MovementLocked) { body.linearVelocity = Vector2.zero; return; }
            SpeedMultiplier = 1f;
            foreach (var kelp in kelpZones)
                if (kelp != null && kelp.isActiveAndEnabled && kelp.OverlapPoint(body.position))
                { SpeedMultiplier = .5f; break; }
            SpeedMultiplier *= EquipmentSpeed * BreathingSpeed;
            float speed = maxSpeed * SpeedMultiplier;
            body.linearVelocity = StepVelocity(body.linearVelocity, PropulsionLocked ? Vector2.zero : input, speed,
                acceleration, deceleration, Time.fixedDeltaTime);
            body.linearVelocity = Vector2.ClampMagnitude(body.linearVelocity, speed);
        }

        public static Vector2 StepVelocity(Vector2 velocity, Vector2 direction,
            float speed, float accelerate, float decelerate, float deltaTime)
        {
            direction = Vector2.ClampMagnitude(direction, 1f);
            float rate = direction.sqrMagnitude == 0f || Vector2.Dot(velocity, direction) < 0f
                ? decelerate : accelerate;
            return Vector2.MoveTowards(velocity, direction * speed, rate * deltaTime);
        }
    }
}
