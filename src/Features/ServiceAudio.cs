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

        internal static void Stop(
            GarageTool tool,
            string featureName
        )
        {
            if (tool == null)
            {
                return;
            }

            try
            {
                if (!string.Equals(
                    tool.sfx,
                    WashSoundName,
                    StringComparison.Ordinal
                ))
                {
                    return;
                }

                var sources =
                    UnityEngine.Object.FindObjectsOfType<AudioSource>();

                int stoppedSources = 0;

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

                    if (source.loop)
                    {
                        continue;
                    }

                    int instanceId = source.GetInstanceID();
                    float position = source.time;
                    float duration = clip.length;

                    source.Stop();

                    stoppedSources++;

                    MelonLogger.Msg(
                        $"[{featureName}] Wash audio stopped | " +
                        $"ID: {instanceId} | " +
                        $"Clip: {WashClipName} | " +
                        $"Position: {position:F3}s / " +
                        $"{duration:F3}s | " +
                        $"Still playing: {source.isPlaying}"
                    );
                }

                MelonLogger.Msg(
                    $"[{featureName}] Wash audio sources stopped: " +
                    $"{stoppedSources}"
                );
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[{featureName}] ServiceAudio: {exception}"
                );
            }
        }
    }
}