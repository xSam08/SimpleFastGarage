using System;
using HarmonyLib;
using MelonLoader;

namespace SimpleFastGarage.Features
{
    /// <summary>
    /// Provides automatic acceleration for exterior vehicle washing.
    /// Intercepts garage tool animations and delegates service timing
    /// and audio synchronization to the shared ServiceTiming component.
    /// </summary>
    internal static class ExteriorWash
    {
        /// <summary>
        /// Manages exterior washing service timing with a target
        /// effect duration of two seconds.
        /// </summary>
        private static readonly ServiceTiming timing =
            new ServiceTiming("ExteriorWash", 2.0f);

        /// <summary>
        /// Registers Harmony prefix and postfix patches for the
        /// GarageTool.StartAnim method to intercept exterior washing.
        /// </summary>
        /// <param name="harmony">
        /// The Harmony instance used to register runtime patches.
        /// </param>
        internal static void Initialize(HarmonyLib.Harmony harmony)
        {
            var original = AccessTools.Method(
                typeof(GarageTool),
                "StartAnim",
                new Type[] { typeof(CarLoader) }
            );

            var prefix = AccessTools.Method(
                typeof(ExteriorWash),
                nameof(BeforeStartAnim)
            );

            var postfix = AccessTools.Method(
                typeof(ExteriorWash),
                nameof(AfterStartAnim)
            );

            if (original == null ||
                prefix == null ||
                postfix == null)
            {
                MelonLogger.Warning(
                    "[ExteriorWash] Could not find target methods."
                );

                return;
            }

            harmony.Patch(
                original,
                prefix: new HarmonyMethod(prefix),
                postfix: new HarmonyMethod(postfix)
            );

            MelonLogger.Msg(
                "[ExteriorWash] Enabled (2.0s)."
            );
        }

        /// <summary>
        /// Updates active exterior washing services to synchronize
        /// audio playback and restore original effect durations.
        /// </summary>
        internal static void Update()
        {
            timing.Update();
        }

        /// <summary>
        /// Intercepts garage tool animation initialization and applies
        /// accelerated service timing when the tool is a CarWashLogic
        /// instance. Other garage tools remain unaffected by this patch.
        /// </summary>
        /// <param name="__instance">
        /// The garage tool instance associated with the intercepted method.
        /// </param>
        private static void BeforeStartAnim(
            GarageTool __instance
        )
        {
            if (__instance == null)
            {
                return;
            }

            try
            {
                // Restrict this patch to exterior washing tools.
                var carWash = __instance.TryCast<CarWashLogic>();

                if (carWash != null)
                {
                    timing.Apply(carWash);
                }
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[ExteriorWash] Prefix: {exception}"
                );
            }
        }

        /// <summary>
        /// Marks an exterior washing service as started after the
        /// original garage tool animation method has executed.
        /// Initializes the service completion and audio synchronization timers.
        /// </summary>
        /// <param name="__instance">
        /// The garage tool instance associated with the intercepted method.
        /// </param>
        private static void AfterStartAnim(
            GarageTool __instance
        )
        {
            if (__instance == null)
            {
                return;
            }

            try
            {
                var carWash = __instance.TryCast<CarWashLogic>();

                if (carWash != null)
                {
                    timing.Started(carWash);
                }
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[ExteriorWash] Postfix: {exception}"
                );
            }
        }
    }
}