using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    internal static class AudioDiagnostic
    {
        private const float ScanInterval = 0.25f;
        private const float DiagnosticDuration = 15.0f;

        private static bool enabled = false;
        private static float nextScan;
        private static float endsAt;

        private static readonly HashSet<int> playingSources =
            new HashSet<int>();

        internal static void Initialize()
        {
            MelonLogger.Msg(
                "[AudioDiagnostic] F7: Toggle audio diagnostics."
            );
        }

        internal static void Update()
        {
            if (Input.GetKeyDown(KeyCode.F7))
            {
                enabled = !enabled;
                playingSources.Clear();

                nextScan = Time.unscaledTime;
                endsAt = Time.unscaledTime + DiagnosticDuration;

                MelonLogger.Msg(
                    $"[AudioDiagnostic] Enabled: {enabled}"
                );
            }

            if (!enabled)
            {
                return;
            }

            if (Time.unscaledTime >= endsAt)
            {
                enabled = false;
                playingSources.Clear();

                MelonLogger.Msg(
                    "[AudioDiagnostic] Diagnostic finished."
                );

                return;
            }

            if (Time.unscaledTime < nextScan)
            {
                return;
            }

            nextScan = Time.unscaledTime + ScanInterval;

            ScanAudioSources();
        }

        private static void ScanAudioSources()
        {
            try
            {
                var sources =
                    UnityEngine.Object.FindObjectsOfType<AudioSource>();

                var currentSources = new HashSet<int>();

                foreach (var source in sources)
                {
                    if (source == null || !source.isPlaying)
                    {
                        continue;
                    }

                    int id = source.GetInstanceID();

                    currentSources.Add(id);

                    if (playingSources.Contains(id))
                    {
                        continue;
                    }

                    var clip = source.clip;

                    string clipName = clip != null
                        ? clip.name
                        : "(null)";

                    float duration = clip != null
                        ? clip.length
                        : 0f;

                    MelonLogger.Msg(
                        $"[AudioDiagnostic] PLAYING | " +
                        $"ID: {id} | " +
                        $"Object: {source.gameObject.name} | " +
                        $"Clip: {clipName} | " +
                        $"Length: {duration:F3}s | " +
                        $"Position: {source.time:F3}s | " +
                        $"Loop: {source.loop} | " +
                        $"Pitch: {source.pitch:F3} | " +
                        $"Volume: {source.volume:F3}"
                    );
                }

                foreach (int id in playingSources)
                {
                    if (!currentSources.Contains(id))
                    {
                        MelonLogger.Msg(
                            $"[AudioDiagnostic] STOPPED | ID: {id}"
                        );
                    }
                }

                playingSources.Clear();

                foreach (int id in currentSources)
                {
                    playingSources.Add(id);
                }
            }
            catch (Exception exception)
            {
                enabled = false;

                MelonLogger.Error(
                    $"[AudioDiagnostic] {exception}"
                );
            }
        }
    }
}