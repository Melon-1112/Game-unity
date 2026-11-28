using UnityEngine;

namespace CyberArena.Performance
{
    /// <summary>
    /// Attaches a mobile-tuned LODGroup to arena targets and obstacles so distant
    /// renderers cull cleanly to stay within mainstream Android GPU budgets.
    /// </summary>
    public static class ProceduralLodConfigurator
    {
        public static LODGroup ConfigureSimpleLod(
            GameObject target,
            Renderer primaryRenderer,
            float cullTransitionHeight = 0.03f)
        {
            if (target == null || primaryRenderer == null)
            {
                return null;
            }

            var lodGroup = target.GetComponent<LODGroup>();
            if (lodGroup == null)
            {
                lodGroup = target.AddComponent<LODGroup>();
            }

            var clampedCull = Mathf.Clamp(cullTransitionHeight, 0.005f, 0.25f);
            var lods = new[]
            {
                new LOD(clampedCull, new[] { primaryRenderer })
            };

            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();
            return lodGroup;
        }
    }
}
