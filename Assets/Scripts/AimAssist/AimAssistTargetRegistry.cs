using System.Collections.Generic;
using CyberArena.Core.Contracts;

namespace CyberArena.AimAssist
{
    /// <summary>
    /// Zero-allocation runtime registry of active <see cref="IAimAssistTarget"/> instances.
    /// </summary>
    public sealed class AimAssistTargetRegistry
    {
        private readonly List<IAimAssistTarget> targets = new List<IAimAssistTarget>();

        public IReadOnlyList<IAimAssistTarget> Targets => targets;

        public void Register(IAimAssistTarget target)
        {
            if (target != null && !targets.Contains(target))
            {
                targets.Add(target);
            }
        }

        public void Unregister(IAimAssistTarget target)
        {
            if (target != null)
            {
                targets.Remove(target);
            }
        }

        public void Clear()
        {
            targets.Clear();
        }
    }
}
