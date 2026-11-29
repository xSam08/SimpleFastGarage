using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    /// <summary>
    /// Manages accelerated garage service durations and their
    /// associated audio synchronization.
    /// Tracks active service instances, temporarily modifies their
    /// effect durations, and restores original values after completion.
    /// </summary>
    internal sealed class ServiceTiming
    {
        /// <summary>
        /// Stores the original configuration and runtime state of
        /// an individual accelerated garage service.
        /// </summary>
        private sealed class ToolState
        {
            /// <summary>
            /// The garage tool associated with the active service.
            /// </summary>
            internal GarageTool Tool;

            /// <summary>
            /// The original effect duration before acceleration.
            /// </summary>
            internal float OriginalDuration;

            /// <summary>
            /// The scaled game time at which the accelerated
            /// service timing is scheduled to end.
            /// </summary>
            internal float EndsAt;

            /// <summary>
            /// The unscaled time at which audio source discovery expires.
            /// </summary>
            internal float AudioSearchEndsAt;

            /// <summary>
            /// The next scheduled unscaled time for an audio discovery attempt.
            /// </summary>
            internal float NextAudioSearch;

            /// <summary>
            /// Indicates whether the service has been marked as started.
            /// </summary>
            internal bool Started;

            /// <summary>
            /// Indicates whether the associated audio has been
            /// successfully accelerated.
            /// </summary>
            internal bool AudioAccelerated;
        }

        /// <summary>
        /// Identifies the feature associated with this timing manager
        /// for error reporting purposes.
        /// </summary>
        private readonly string featureName;

        /// <summary>
        /// Defines the target accelerated effect duration in seconds.
        /// </summary>
        private readonly float targetDuration;

        /// <summary>
        /// Stores active garage service states indexed by their
        /// Unity instance identifiers.
        /// </summary>
        private readonly Dictionary<int, ToolState> tools =
            new Dictionary<int, ToolState>();

        /// <summary>
        /// Initializes a new service timing manager with the specified
        /// feature identifier and target effect duration.
        /// </summary>
        /// <param name="featureName">
        /// The name of the feature used for error reporting.
        /// </param>
        /// <param name="targetDuration">
        /// The desired accelerated effect duration in seconds.
        /// </param>
        internal ServiceTiming(
            string featureName,
            float targetDuration
        )
        {
            this.featureName = featureName;
            this.targetDuration = targetDuration;
        }

        /// <summary>
        /// Temporarily replaces the original garage tool effect duration
        /// with the configured accelerated duration.
        /// Restores any previously tracked state before applying a new one.
        /// Services that are already shorter than or equal to the target
        /// duration are left unchanged.
        /// </summary>
        /// <param name="tool">
        /// The garage tool whose effect duration should be accelerated.
        /// </param>
        internal void Apply(GarageTool tool)
        {
            if (tool == null)
            {
                return;
            }

            try
            {
                int instanceId = tool.GetInstanceID();

                // Restore any previously tracked state for this tool
                // before registering a new accelerated service.
                if (tools.TryGetValue(instanceId, out var previous))
                {
                    Restore(previous);
                    tools.Remove(instanceId);
                }

                float originalDuration = tool.effectTime;

                // Never increase the duration of an existing service.
                if (originalDuration <= targetDuration)
                {
                    return;
                }

                var state = new ToolState
                {
                    Tool = tool,
                    OriginalDuration = originalDuration
                };

                // Preserve the original duration for later restoration.
                tools.Add(instanceId, state);

                tool.effectTime = targetDuration;
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] Apply: {exception}"
                );
            }
        }

        /// <summary>
        /// Marks a tracked garage service as started and initializes
        /// its completion deadline and audio discovery window.
        /// Repeated start notifications for the same active state are ignored.
        /// </summary>
        /// <param name="tool">
        /// The garage tool associated with the started service.
        /// </param>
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

                // Use scaled game time for service completion and
                // unscaled time for the audio discovery window.
                state.Started = true;
                state.EndsAt = Time.time + targetDuration;
                state.AudioSearchEndsAt = Time.unscaledTime + 0.3f;
                state.NextAudioSearch = Time.unscaledTime;
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] Started: {exception}"
                );
            }
        }

        /// <summary>
        /// Processes all tracked garage services on each game frame.
        /// Attempts to synchronize their audio within a limited discovery
        /// window, restores original effect durations when their timers
        /// expire, and removes completed or destroyed service instances.
        /// </summary>
        internal void Update()
        {
            // Avoid unnecessary processing when no services are active.
            if (tools.Count == 0)
            {
                return;
            }

            var completed = new List<int>();

            foreach (var entry in tools)
            {
                var state = entry.Value;

                // Remove tracked states whose Unity objects no longer exist.
                if (state.Tool == null)
                {
                    completed.Add(entry.Key);
                    continue;
                }

                if (!state.Started)
                {
                    continue;
                }

                // The cleaning audio source may be created shortly after
                // the animation starts. Retry discovery within a short
                // time window instead of scanning audio sources continuously.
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

                // Wait until the accelerated service duration has elapsed.
                if (Time.time < state.EndsAt)
                {
                    continue;
                }

                Restore(state);
                completed.Add(entry.Key);
            }

            // Remove completed entries after enumeration to avoid
            // modifying the dictionary while iterating over it.
            foreach (int id in completed)
            {
                tools.Remove(id);
            }
        }

        /// <summary>
        /// Restores the original effect duration of a tracked garage tool.
        /// Restoration is performed only if the tool still exists and
        /// its current duration matches the value applied by this mod.
        /// This avoids overwriting unrelated duration modifications.
        /// </summary>
        /// <param name="state">
        /// The tracked service state containing the original duration.
        /// </param>
        private void Restore(ToolState state)
        {
            try
            {
                if (state.Tool == null)
                {
                    return;
                }

                // Restore only values that still match the duration applied
                // by this mod to avoid overwriting external modifications.
                if (!Mathf.Approximately(
                    state.Tool.effectTime,
                    targetDuration
                ))
                {
                    return;
                }

                state.Tool.effectTime =
                    state.OriginalDuration;
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] Restore: {exception}"
                );
            }
        }

        /// <summary>
        /// Restores the original effect durations of all tracked garage
        /// services and clears their stored runtime states.
        /// </summary>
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