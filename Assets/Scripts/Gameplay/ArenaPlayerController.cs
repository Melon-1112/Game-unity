using CyberArena.Core;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.Gameplay
{
    /// <summary>
    /// First-person mobile arena controller integrating virtual joystick movement,
    /// jump/crouch physics, touchscreen look, gameplay aim assist, and anti-cheat telemetry.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ArenaPlayerController : MonoBehaviour
    {
        [Header("Movement Tuning")]
        [SerializeField]
        private float moveSpeed = 6.5f;

        [SerializeField]
        private float crouchSpeedMultiplier = 0.58f;

        [SerializeField]
        private float jumpHeight = 1.45f;

        [SerializeField]
        private float gravity = -18f;

        [Header("Stance & Camera")]
        [SerializeField]
        private float standingHeight = 1.8f;

        [SerializeField]
        private float crouchHeight = 1.1f;

        [SerializeField]
        private float standingEyeHeight = 1.6f;

        [SerializeField]
        private float crouchEyeHeight = 0.95f;

        private CharacterController characterController;
        private Transform cameraPivot;
        private WeaponController weaponController;
        private IMobileInputSource inputSource;
        private IAimAssistProcessor aimAssistProcessor;
        private EventBus eventBus;

        private float verticalVelocity;
        private float yawDegrees;
        private float pitchDegrees;
        private Vector3 pendingAuthoritativeCorrection;
        private bool hasAuthoritativeCorrection;

        public bool IsInitialized { get; private set; }

        public void Initialize(
            Transform cameraTransform,
            WeaponController weapon,
            IMobileInputSource input,
            IAimAssistProcessor aimAssist,
            EventBus bus)
        {
            characterController = GetComponent<CharacterController>();
            cameraPivot = cameraTransform;
            weaponController = weapon;
            inputSource = input;
            aimAssistProcessor = aimAssist;
            eventBus = bus;

            yawDegrees = transform.eulerAngles.y;
            pitchDegrees = 0f;
            IsInitialized = true;
        }

        public void SetAimAssistProcessor(IAimAssistProcessor processor)
        {
            aimAssistProcessor = processor;
        }

        /// <summary>
        /// Called by Protected Mode MovementValidator when a speed/teleport violation occurs.
        /// </summary>
        public void ApplyAuthoritativeCorrection(Vector3 validPosition)
        {
            pendingAuthoritativeCorrection = validPosition;
            hasAuthoritativeCorrection = true;
        }

        private void Update()
        {
            if (!IsInitialized || characterController == null)
            {
                return;
            }

            if (hasAuthoritativeCorrection)
            {
                characterController.enabled = false;
                transform.position = pendingAuthoritativeCorrection;
                characterController.enabled = true;
                verticalVelocity = 0f;
                hasAuthoritativeCorrection = false;
            }

            var input = inputSource != null ? inputSource.CurrentState : default;
            var dt = Time.deltaTime;
            var now = Time.realtimeSinceStartupAsDouble;

            UpdateStance(input.CrouchToggled, dt);
            UpdateLookAndAimAssist(input.LookDelta, dt, now);

            if (weaponController != null && cameraPivot != null)
            {
                weaponController.TickWeapon(
                    input.FireHeld,
                    input.FirePressedThisFrame,
                    input.ReloadPressed,
                    input.WeaponSwitchDelta,
                    cameraPivot.position,
                    cameraPivot.forward);
            }
        }

        private void FixedUpdate()
        {
            if (!IsInitialized || characterController == null)
            {
                return;
            }

            var input = inputSource != null ? inputSource.CurrentState : default;
            var dt = Time.fixedDeltaTime;

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (characterController.isGrounded && input.JumpPressed && !input.CrouchToggled)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * dt;

            var speed = moveSpeed * (input.CrouchToggled ? crouchSpeedMultiplier : 1f);
            var moveDir = transform.right * input.MoveAxis.x + transform.forward * input.MoveAxis.y;
            if (moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            var velocity = moveDir * speed + Vector3.up * verticalVelocity;
            characterController.Move(velocity * dt);

            eventBus?.Publish(new PlayerMovementSampleEvent(
                transform.position,
                characterController.velocity,
                characterController.isGrounded,
                input.CrouchToggled,
                dt,
                Time.realtimeSinceStartupAsDouble));
        }

        private void UpdateStance(bool crouching, float dt)
        {
            var targetHeight = crouching ? crouchHeight : standingHeight;
            characterController.height = Mathf.Lerp(characterController.height, targetHeight, dt * 12f);
            characterController.center = new Vector3(0f, characterController.height * 0.5f, 0f);

            if (cameraPivot != null)
            {
                var targetEye = crouching ? crouchEyeHeight : standingEyeHeight;
                var localPos = cameraPivot.localPosition;
                localPos.y = Mathf.Lerp(localPos.y, targetEye, dt * 12f);
                cameraPivot.localPosition = localPos;
            }
        }

        private void UpdateLookAndAimAssist(Vector2 rawLookDelta, float dt, double now)
        {
            var sensitivityScale = 1f;
            var assistCorrection = Vector2.zero;

            if (aimAssistProcessor != null && cameraPivot != null)
            {
                var output = aimAssistProcessor.Evaluate(
                    cameraPivot.position,
                    cameraPivot.forward,
                    rawLookDelta,
                    dt);

                if (output.HasTarget)
                {
                    sensitivityScale = output.SensitivityScale;
                    assistCorrection = output.RotationalCorrectionDegrees;
                }
            }

            var scaledManual = rawLookDelta * sensitivityScale;
            var applied = scaledManual + assistCorrection;

            yawDegrees += applied.x;
            pitchDegrees = Mathf.Clamp(pitchDegrees - applied.y, -80f, 80f);

            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(pitchDegrees, 0f, 0f);
            }

            if (rawLookDelta.sqrMagnitude > 0.0001f || applied.sqrMagnitude > 0.0001f)
            {
                eventBus?.Publish(new AimSampleEvent(rawLookDelta, assistCorrection, applied, dt, now));
            }
        }
    }
}
