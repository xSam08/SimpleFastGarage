using System;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    internal static class ServiceAudio
    {
        private const string WashSoundName = "CarWash";
        private const string WashObjectName = "One shot audio";
        private const string WashClipName = "CMS21 CarWash 5 sec";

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
                if (tool.sfx != WashSoundName)
                {
                    return false;
                }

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

                    if (source.loop || source.time > 0.3f)
                    {
                        continue;
                    }

                    float originalPitch = source.pitch;
                    float targetPitch = clip.length / targetDuration;

                    source.pitch = Mathf.Clamp(targetPitch, 0.1f, 3.0f);

                    MelonLogger.Msg(
                        $"[{featureName}] Wash audio accelerated | " +
                        $"ID: {source.GetInstanceID()} | " +
                        $"Pitch: {originalPitch:F3} -> " +
                        $"{source.pitch:F3} | " +
                        $"Expected duration: " +
                        $"{clip.length / source.pitch:F3}s"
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