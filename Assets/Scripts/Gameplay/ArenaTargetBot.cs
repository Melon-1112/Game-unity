using System;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using CyberArena.Performance;
using UnityEngine;

namespace CyberArena.Gameplay
{
    /// <summary>
    /// Patrolling 3D arena target implementing <see cref="IAimAssistTarget"/> and <see cref="IDamageable"/>.
    /// Configured with LOD culling for mobile GPU performance.
    /// </summary>
    public sealed class ArenaTargetBot : MonoBehaviour, IAimAssistTarget, IDamageable
    {
        [SerializeField]
        private int targetId = 1;

        [SerializeField]
        private float maxHealth = 100f;

        [SerializeField]
        private float respawnDelaySeconds = 2.5f;

        [SerializeField]
        private Vector3 patrolAxis = Vector3.right;

        [SerializeField]
        private float patrolAmplitude = 3.5f;

        [SerializeField]
        private float patrolSpeed = 1.6f;

        [SerializeField]
        private Vector3 aimPointOffset = new Vector3(0f, 1.25f, 0f);

        private EventBus eventBus;
        private Vector3 anchorPosition;
        private Vector3 previousPosition;
        private Vector3 currentVelocity;
        private float currentHealth;
        private float respawnTimer;
        private bool isAlive = true;
        private Renderer[] childRenderers;
        private Collider[] childColliders;

        public int TargetId => targetId;
        public bool IsTargetable => isAlive && gameObject.activeInHierarchy;
        public float CurrentHealth => currentHealth;

        public void Configure(
            int id,
            Vector3 basePosition,
            Vector3 axis,
            float amplitude,
            float speed,
            EventBus bus)
        {
            targetId = id;
            anchorPosition = basePosition;
            patrolAxis = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector3.right;
            patrolAmplitude = Mathf.Max(0f, amplitude);
            patrolSpeed = Mathf.Max(0f, speed);
            eventBus = bus;

            transform.position = basePosition;
            previousPosition = basePosition;
            currentHealth = maxHealth;
            isAlive = true;

            childRenderers = GetComponentsInChildren<Renderer>(true);
            childColliders = GetComponentsInChildren<Collider>(true);
            if (childRenderers.Length > 0)
            {
                ProceduralLodConfigurator.ConfigureSimpleLod(gameObject, childRenderers[0], 0.025f);
            }
        }

        private void Awake()
        {
            anchorPosition = transform.position;
            previousPosition = transform.position;
            currentHealth = maxHealth;
            childRenderers = GetComponentsInChildren<Renderer>(true);
            childColliders = GetComponentsInChildren<Collider>(true);
        }

        private void Update()
        {
            if (!isAlive)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f)
                {
                    Respawn();
                }

                currentVelocity = Vector3.zero;
                return;
            }

            if (patrolAmplitude > 0.01f && patrolSpeed > 0.01f)
            {
                var offset = Mathf.Sin(Time.time * patrolSpeed + targetId) * patrolAmplitude;
                transform.position = anchorPosition + patrolAxis * offset;
            }

            var dt = Mathf.Max(0.0001f, Time.deltaTime);
            currentVelocity = (transform.position - previousPosition) / dt;
            previousPosition = transform.position;
        }

        public Vector3 GetAimPoint()
        {
            return transform.position + aimPointOffset;
        }

        public Vector3 GetVelocity()
        {
            return currentVelocity;
        }

        public void TakeDamage(float amount)
        {
            if (!isAlive || amount <= 0f)
            {
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            var eliminated = currentHealth <= 0f;

            eventBus?.Publish(new TargetHitEvent(targetId, amount, currentHealth, eliminated));

            if (eliminated)
            {
                SetBotActiveState(false);
                respawnTimer = respawnDelaySeconds;
            }
        }

        private void Respawn()
        {
            currentHealth = maxHealth;
            transform.position = anchorPosition;
            previousPosition = anchorPosition;
            SetBotActiveState(true);
        }

        private void SetBotActiveState(bool active)
        {
            isAlive = active;
            if (childRenderers != null)
            {
                for (var i = 0; i < childRenderers.Length; i++)
                {
                    childRenderers[i].enabled = active;
                }
            }

            if (childColliders != null)
            {
                for (var i = 0; i < childColliders.Length; i++)
                {
                    childColliders[i].enabled = active;
                }
            }
        }
    }
}
