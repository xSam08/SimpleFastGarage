using System;
using HarmonyLib;
using MelonLoader;

namespace SimpleFastGarage.Features
{
    /// <summary>
    /// Provides automatic acceleration for interior vehicle cleaning.
    /// Intercepts interior detailing animations and delegates service
    /// timing and audio synchronization to the shared ServiceTiming component.
    /// </summary>
    internal static class InteriorClean
    {
        /// <summary>
        /// Manages interior cleaning service timing with a target
        /// effect duration of two seconds.
        /// </summary>
        private static readonly ServiceTiming timing =
            new ServiceTiming("InteriorClean", 2.0f);

        /// <summary>
        /// Registers Harmony prefix and postfix patches for the
        /// InteriorDetailingToolkitLogic.StartAnim method.
        /// </summary>
        /// <param name="harmony">
        /// The Harmony instance used to register runtime patches.
        /// </param>
        internal static void Initialize(HarmonyLib.Harmony harmony)
        {
            var original = AccessTools.Method(
                typeof(InteriorDetailingToolkitLogic),
                "StartAnim",
                new Type[] { typeof(CarLoader) }
            );

            var prefix = AccessTools.Method(
                typeof(InteriorClean),
                nameof(BeforeStartAnim)
            );

            var postfix = AccessTools.Method(
                typeof(InteriorClean),
                nameof(AfterStartAnim)
            );

            if (original == null ||
                prefix == null ||
                postfix == null)
            {
                MelonLogger.Warning(
                    "[InteriorClean] Could not find target methods."
                );

                return;
            }

            harmony.Patch(
                original,
                prefix: new HarmonyMethod(prefix),
                postfix: new HarmonyMethod(postfix)
            );

            MelonLogger.Msg(
                "[InteriorClean] Enabled (2.0s)."
            );
        }

        /// <summary>
        /// Updates active interior cleaning services to synchronize
        /// audio playback and restore original effect durations.
        /// </summary>
        internal static void Update()
        {
            timing.Update();
        }

        /// <summary>
        /// Applies accelerated service timing before the original
        /// interior detailing animation begins.
        /// </summary>
        /// <param name="__instance">
        /// The interior detailing tool instance being used.
        /// </param>
        private static void BeforeStartAnim(
            InteriorDetailingToolkitLogic __instance
        )
        {
            timing.Apply(__instance);
        }

        /// <summary>
        /// Marks the interior cleaning service as started after the
        /// original animation initialization has completed.
        /// Initializes the service completion and audio synchronization timers.
        /// </summary>
        /// <param name="__instance">
        /// The interior detailing tool instance being used.
        /// </param>
        private static void AfterStartAnim(
            InteriorDetailingToolkitLogic __instance
        )
        {
            timing.Started(__instance);
        }
    }
}