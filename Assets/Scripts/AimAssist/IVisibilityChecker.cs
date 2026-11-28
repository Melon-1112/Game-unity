using UnityEngine;

namespace CyberArena.AimAssist
{
    /// <summary>
    /// Abstraction for line-of-sight visibility checks so Aim Assist can be tested
    /// cleanly in EditMode without requiring full scene physics.
    /// </summary>
    public interface IVisibilityChecker
    {
        bool HasLineOfSight(Vector3 origin, Vector3 targetPoint, int targetIdHint);
    }

    /// <summary>
    /// Uses <see cref="Physics.Linecast"/> against arena obstacle geometry (Layer 8: Obstacle).
    /// </summary>
    public sealed class PhysicsVisibilityChecker : IVisibilityChecker
    {
        private readonly int obstacleLayerMask;

        public PhysicsVisibilityChecker(int obstacleLayerMask = -1)
        {
            if (obstacleLayerMask >= 0)
            {
                this.obstacleLayerMask = obstacleLayerMask;
            }
            else
            {
                var mask = LayerMask.GetMask("Obstacle");
                this.obstacleLayerMask = mask != 0 ? mask : (1 << 8);
            }
        }

        public bool HasLineOfSight(Vector3 origin, Vector3 targetPoint, int targetIdHint)
        {
            return !Physics.Linecast(origin, targetPoint, obstacleLayerMask, QueryTriggerInteraction.Ignore);
        }
    }
}
