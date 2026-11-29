using System;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    /// <summary>
    /// Synchronizes garage cleaning sound effects with accelerated
    /// service animations by adjusting their audio playback pitch.
    /// Preserves continuous audio playback without explicitly stopping
    /// or truncating the original sound clip.
    /// </summary>
    internal static class ServiceAudio
    {
        /// <summary>
        /// Identifies the cleaning sound effect configured on garage tools.
        /// </summary>
        private const string WashSoundName = "CarWash";

        /// <summary>
        /// Identifies the temporary Unity game object used to play
        /// one-shot sound effects.
        /// </summary>
        private const string WashObjectName = "One shot audio";

        /// <summary>
        /// Identifies the original cleaning audio clip used by
        /// exterior washing and interior detailing services.
        /// </summary>
        private const string WashClipName = "CMS21 CarWash 5 sec";

        /// <summary>
        /// Locates a recently started cleaning audio source and adjusts
        /// its playback pitch according to the target service duration.
        /// Filters audio sources by their object name, clip name,
        /// playback state, and looping configuration to avoid modifying
        /// unrelated game sounds.
        /// </summary>
        /// <param name="tool">
        /// The garage tool associated with the cleaning sound effect.
        /// </param>
        /// <param name="featureName">
        /// The feature identifier used for error reporting.
        /// </param>
        /// <param name="targetDuration">
        /// The desired audio playback duration in seconds.
        /// </param>
        /// <returns>
        /// True if a matching audio source was found and its playback
        /// pitch was successfully adjusted; otherwise, false.
        /// </returns>
        internal static bool Accelerate(
            GarageTool tool,
            string featureName,
            float targetDuration
        )
        {
            if (tool == null || targetDuration <= 0f)
            {
                return false;
            }

            try
            {
                // Restrict audio acceleration to the expected
                // garage cleaning sound effect.
                if (tool.sfx != WashSoundName)
                {
                    return false;
                }

                // Cleaning sounds are played through temporary one-shot
                // audio objects rather than audio sources attached
                // directly to the garage tool.
                var sources =
                    UnityEngine.Object.FindObjectsOfType<AudioSource>();

                foreach (var source in sources)
                {
                    if (source == null || !source.isPlaying)
                    {
                        continue;
                    }

                    if (source.gameObject.name != WashObjectName)
                    {
                        continue;
                    }

                    var clip = source.clip;

                    if (clip == null || clip.name != WashClipName)
                    {
                        continue;
                    }

                    // Only accelerate recently started, non-looping sounds.
                    // This reduces interference with existing audio playback.
                    if (source.loop || source.time > 0.3f)
                    {
                        continue;
                    }

                    // Increase playback speed instead of stopping the audio
                    // abruptly. The pitch adjustment allows the sound clip
                    // to play within approximately the target effect duration.
                    float targetPitch =
                        clip.length / targetDuration;

                    // Restrict the playback pitch to the range
                    // used by this implementation.
                    source.pitch = Mathf.Clamp(
                        targetPitch,
                        0.1f,
                        3.0f
                    );

                    return true;
                }
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] ServiceAudio: {exception}"
                );
            }

            return false;
        }
    }
}