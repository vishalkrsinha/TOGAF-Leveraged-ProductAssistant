using System.Collections.Concurrent;
using ProductAssistant.Core;

namespace ProductAssistant.Services
{
    public class FeatureFlagService: IFeatureFlagService
    {
        private readonly ConcurrentDictionary<string, bool> _flags = new();

        public FeatureFlagService()
        {
            // Default states on startup            
            _flags["redis"] = false;
            _flags["security"] = false;
        }

        public bool IsEnabled(string flag) =>
            _flags.TryGetValue(flag, out var enabled) && enabled;

        public void SetFlag(string flag, bool enabled) =>
            _flags[flag] = enabled;

        public IReadOnlyDictionary<string, bool> GetAllFlags() => _flags;
    }
}
