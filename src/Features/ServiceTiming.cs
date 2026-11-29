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
            internal ParticleSystem Particles;
            internal float OriginalDuration;
            internal float EndsAt;
            internal bool Started;
            internal bool EffectsStopped;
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

                tools.Add(
                    instanceId,
                    new ToolState
                    {
                        Tool = tool,
                        OriginalDuration = originalDuration
                    }
                );

                tool.effectTime = targetDuration;

                MelonLogger.Msg(
                    $"[{featureName}] Effect time: " +
                    $"{originalDuration:F4}s -> " +
                    $"{tool.effectTime:F4}s"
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

                state.Particles = tool.particles;
                state.EndsAt = Time.time + targetDuration;
                state.Started = true;

                MelonLogger.Msg(
                    $"[{featureName}] Service effects scheduled " +
                    $"for {targetDuration:F4}s."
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

            foreach (var entry in tools)
            {
                var state = entry.Value;

                if (!state.Started || state.EffectsStopped)
                {
                    continue;
                }

                if (Time.time < state.EndsAt)
                {
                    continue;
                }

                state.EffectsStopped = true;

                if (state.Tool == null)
                {
                    continue;
                }

                StopParticles(state);

                ServiceAudio.Stop(
                    state.Tool,
                    featureName
                );

                MelonLogger.Msg(
                    $"[{featureName}] Service effects finished."
                );
            }
        }

        private void StopParticles(ToolState state)
        {
            try
            {
                if (state.Particles == null)
                {
                    return;
                }

                if (state.Tool.particles != state.Particles)
                {
                    return;
                }

                state.Particles.Stop(
                    true,
                    ParticleSystemStopBehavior.StopEmitting
                );

                MelonLogger.Msg(
                    $"[{featureName}] Particle emission stopped."
                );
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] Particles: {exception}"
                );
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

                if (state.Tool.effectTime != targetDuration)
                {
                    return;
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