using System;
using System.Collections.Generic;
using MelonLoader;

namespace SimpleFastGarage.Features
{
    internal sealed class ServiceTiming
    {
        private sealed class ToolState
        {
            internal GarageTool Tool;
            internal float OriginalDuration;
        }

        private readonly string featureName;
        private readonly float targetDuration;

        private readonly Dictionary<int, ToolState> tools =
            new Dictionary<int, ToolState>();

        internal bool Enabled { get; private set; }

        internal ServiceTiming(string featureName, float targetDuration)
        {
            this.featureName = featureName;
            this.targetDuration = targetDuration;
        }

        internal void Toggle()
        {
            Enabled = !Enabled;

            MelonLogger.Msg(
                $"[{featureName}] Acceleration: {Enabled}"
            );

            if (!Enabled)
            {
                RestoreAll();
            }
        }

        internal void Apply(GarageTool tool)
        {
            if (!Enabled || tool == null)
            {
                return;
            }

            try
            {
                int instanceId = tool.GetInstanceID();

                float currentDuration = tool.effectTime;

                if (currentDuration <= targetDuration)
                {
                    return;
                }

                if (!tools.ContainsKey(instanceId))
                {
                    tools.Add(
                        instanceId,
                        new ToolState
                        {
                            Tool = tool,
                            OriginalDuration = currentDuration
                        }
                    );
                }

                tool.effectTime = targetDuration;

                MelonLogger.Msg(
                    $"[{featureName}] Effect time: " +
                    $"{currentDuration:F4}s -> " +
                    $"{tool.effectTime:F4}s"
                );
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] {exception}"
                );
            }
        }

        internal void RestoreAll()
        {
            foreach (var entry in tools)
            {
                try
                {
                    var state = entry.Value;

                    if (state.Tool == null)
                    {
                        continue;
                    }

                    state.Tool.effectTime = state.OriginalDuration;

                    MelonLogger.Msg(
                        $"[{featureName}] Restored effect time: " +
                        $"{state.OriginalDuration:F4}s"
                    );
                }
                catch (Exception exception)
                {
                    MelonLogger.Error(
                        $"[{featureName}] {exception}"
                    );
                }
            }

            tools.Clear();
        }
    }
}