using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    internal sealed class ServiceTiming
    {
        private sealed class ToolState
        {
            internal GarageTool Tool;
            internal float OriginalDuration;
            internal float EndsAt;
            internal float AudioSearchEndsAt;
            internal float NextAudioSearch;
            internal bool Started;
            internal bool AudioAccelerated;
        }

        private readonly string featureName;
        private readonly float targetDuration;

        private readonly Dictionary<int, ToolState> tools =
            new Dictionary<int, ToolState>();

        internal bool Enabled { get; private set; }

        internal ServiceTiming(
            string featureName,
            float targetDuration
        )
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

                if (tools.TryGetValue(instanceId, out var previous))
                {
                    Restore(previous);
                    tools.Remove(instanceId);
                }

                float originalDuration = tool.effectTime;

                if (originalDuration <= targetDuration)
                {
                    return;
                }

                var state = new ToolState
                {
                    Tool = tool,
                    OriginalDuration = originalDuration
                };

                tools.Add(instanceId, state);

                tool.effectTime = targetDuration;

                MelonLogger.Msg(
                    $"[{featureName}] Effect time: " +
                    $"{originalDuration:F4}s -> " +
                    $"{targetDuration:F4}s"
                );
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] Apply: {exception}"
                );
            }
        }

        internal void Started(GarageTool tool)
        {
            if (tool == null)
            {
                return;
            }

            try
            {
                int instanceId = tool.GetInstanceID();

                if (!tools.TryGetValue(instanceId, out var state))
                {
                    return;
                }

                if (state.Started)
                {
                    return;
                }

                state.Started = true;
                state.EndsAt = Time.time + targetDuration;
                state.AudioSearchEndsAt = Time.unscaledTime + 0.3f;
                state.NextAudioSearch = Time.unscaledTime;

                MelonLogger.Msg(
                    $"[{featureName}] Smooth service started | " +
                    $"Target duration: {targetDuration:F3}s"
                );
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] Started: {exception}"
                );
            }
        }

        internal void Update()
        {
            if (tools.Count == 0)
            {
                return;
            }

            var completed = new List<int>();

            foreach (var entry in tools)
            {
                var state = entry.Value;

                if (state.Tool == null)
                {
                    completed.Add(entry.Key);
                    continue;
                }

                if (!state.Started)
                {
                    continue;
                }

                if (!state.AudioAccelerated &&
                    Time.unscaledTime <= state.AudioSearchEndsAt &&
                    Time.unscaledTime >= state.NextAudioSearch)
                {
                    state.NextAudioSearch =
                        Time.unscaledTime + 0.1f;

                    state.AudioAccelerated =
                        ServiceAudio.Accelerate(
                            state.Tool,
                            featureName,
                            targetDuration
                        );
                }

                if (Time.time < state.EndsAt)
                {
                    continue;
                }

                Restore(state);
                completed.Add(entry.Key);

                MelonLogger.Msg(
                    $"[{featureName}] Smooth service effects finished."
                );
            }

            foreach (int id in completed)
            {
                tools.Remove(id);
            }
        }

        private void Restore(ToolState state)
        {
            try
            {
                if (state.Tool == null)
                {
                    return;
                }

                if (!Mathf.Approximately(
                    state.Tool.effectTime,
                    targetDuration
                ))
                {
                    return;
                }

                state.Tool.effectTime =
                    state.OriginalDuration;

                MelonLogger.Msg(
                    $"[{featureName}] Restored effect time: " +
                    $"{state.OriginalDuration:F4}s"
                );
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] Restore: {exception}"
                );
            }
        }

        internal void RestoreAll()
        {
            foreach (var entry in tools)
            {
                Restore(entry.Value);
            }

            tools.Clear();
        }
    }
}