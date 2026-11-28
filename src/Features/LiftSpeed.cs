using System;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    internal static class LiftSpeed
    {
        private const float Multiplier = 4.0f;

        private static bool diagnosticEnabled = false;
        private static bool accelerationEnabled = false;

        internal static void Initialize(HarmonyLib.Harmony harmony)
        {
            var original = AccessTools.Method(
                typeof(LeanTween),
                "pushNewTween",
                new Type[]
                {
                    typeof(GameObject),
                    typeof(Vector3),
                    typeof(float),
                    typeof(LTDescr)
                }
            );

            var prefix = AccessTools.Method(
                typeof(LiftSpeed),
                nameof(BeforePushNewTween)
            );

            if (original == null || prefix == null)
            {
                MelonLogger.Warning(
                    "[LiftSpeed] Could not find LeanTween methods."
                );

                return;
            }

            harmony.Patch(
                original,
                prefix: new HarmonyMethod(prefix)
            );

            MelonLogger.Msg(
                "[LiftSpeed] LeanTween patch registered."
            );

            MelonLogger.Msg(
                "[LiftSpeed] F10: Toggle diagnostic logging."
            );

            MelonLogger.Msg(
                "[LiftSpeed] F11: Toggle lift acceleration."
            );
        }

        internal static void Update()
        {
            if (Input.GetKeyDown(KeyCode.F10))
            {
                diagnosticEnabled = !diagnosticEnabled;

                MelonLogger.Msg(
                    $"[LiftSpeed] Diagnostic logging: " +
                    $"{diagnosticEnabled}"
                );
            }

            if (Input.GetKeyDown(KeyCode.F11))
            {
                accelerationEnabled = !accelerationEnabled;

                MelonLogger.Msg(
                    $"[LiftSpeed] Acceleration: " +
                    $"{accelerationEnabled} " +
                    $"(x{Multiplier:F1})"
                );
            }
        }

        private static bool IsLiftObject(string objectName)
        {
            return !string.IsNullOrEmpty(objectName) &&
                objectName.StartsWith(
                    "Car_lift",
                    StringComparison.OrdinalIgnoreCase
                );
        }

        private static void BeforePushNewTween(
            GameObject __0,
            Vector3 __1,
            ref float __2
        )
        {
            if (!diagnosticEnabled && !accelerationEnabled)
            {
                return;
            }

            try
            {
                if (__0 == null)
                {
                    return;
                }

                string objectName = __0.name;
                float originalDuration = __2;

                bool isLift = IsLiftObject(objectName);

                if (accelerationEnabled &&
                    isLift &&
                    originalDuration > 0f)
                {
                    __2 = originalDuration / Multiplier;

                    MelonLogger.Msg(
                        $"[LiftSpeed] Accelerated | " +
                        $"Object: {objectName} | " +
                        $"{originalDuration:F4}s -> " +
                        $"{__2:F4}s"
                    );
                }
                else if (diagnosticEnabled)
                {
                    MelonLogger.Msg(
                        $"[LiftSpeed] Unchanged | " +
                        $"Object: {objectName} | " +
                        $"Duration: {originalDuration:F4}s"
                    );
                }
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[LiftSpeed] {exception}"
                );
            }
        }
    }
}