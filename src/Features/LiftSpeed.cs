using System;
using System.Reflection;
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

        [ThreadStatic]
        private static int liftContextDepth;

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

            RegisterLiftContext(harmony);

            MelonLogger.Msg(
                "[LiftSpeed] F10: Toggle diagnostic logging."
            );

            MelonLogger.Msg(
                "[LiftSpeed] F11: Toggle lift acceleration."
            );
        }

        private static void RegisterLiftContext(
            HarmonyLib.Harmony harmony
        )
        {
            var prefix = new HarmonyMethod(
                AccessTools.Method(
                    typeof(LiftSpeed),
                    nameof(EnterLiftContext)
                )
            );

            var finalizer = new HarmonyMethod(
                AccessTools.Method(
                    typeof(LiftSpeed),
                    nameof(ExitLiftContext)
                )
            );

            const BindingFlags flags =
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly;

            int registered = 0;

            foreach (var method in typeof(CarLifter).GetMethods(flags))
            {
                if (method.Name != "MoveMiddleToFloor" &&
                    method.Name != "MoveMedFromFloor" &&
                    method.Name != "MoveUp" &&
                    method.Name != "MoveDown" &&
                    method.Name != "OnCompleteMoveDown" &&
                    method.Name != "OpenArmsAnimated")
                {
                    continue;
                }

                if (RegisterContextPatch(
                    harmony,
                    method,
                    prefix,
                    finalizer
                ))
                {
                    registered++;
                }
            }

            var nestedTypes = typeof(CarLifter).GetNestedTypes(
                BindingFlags.Public |
                BindingFlags.NonPublic
            );

            foreach (var type in nestedTypes)
            {
                bool isCoroutine =
                    type.Name.StartsWith("_MoveMiddleToFloor_d__") ||
                    type.Name.StartsWith("_MoveMedFromFloor_d__") ||
                    type.Name.StartsWith("_MoveUp_d__") ||
                    type.Name.StartsWith("_OnCompleteMoveDown_d__");

                foreach (var method in type.GetMethods(flags))
                {
                    bool isMoveNext =
                        isCoroutine &&
                        method.Name == "MoveNext";

                    bool isCallback =
                        method.Name.StartsWith("_MoveMiddleToFloor_b__") ||
                        method.Name.StartsWith("_MoveMedFromFloor_b__") ||
                        method.Name.StartsWith("_MoveUp_b__") ||
                        method.Name.StartsWith("_MoveDown_b__");

                    if (!isMoveNext && !isCallback)
                    {
                        continue;
                    }

                    if (RegisterContextPatch(
                        harmony,
                        method,
                        prefix,
                        finalizer
                    ))
                    {
                        registered++;
                    }
                }
            }

            MelonLogger.Msg(
                $"[LiftSpeed] Context patches registered: {registered}"
            );
        }

        private static bool RegisterContextPatch(
            HarmonyLib.Harmony harmony,
            MethodInfo method,
            HarmonyMethod prefix,
            HarmonyMethod finalizer
        )
        {
            try
            {
                harmony.Patch(
                    method,
                    prefix: prefix,
                    finalizer: finalizer
                );

                MelonLogger.Msg(
                    $"[LiftSpeed] Context patch: " +
                    $"{method.DeclaringType.Name}.{method.Name}"
                );

                return true;
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[LiftSpeed] Context patch failed: " +
                    $"{method.Name} | {exception}"
                );

                return false;
            }
        }

        private static void EnterLiftContext()
        {
            liftContextDepth++;
        }

        private static Exception ExitLiftContext(
            Exception __exception
        )
        {
            if (liftContextDepth > 0)
            {
                liftContextDepth--;
            }

            return __exception;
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

        private static bool IsCarObject(string objectName)
        {
            return !string.IsNullOrEmpty(objectName) &&
                objectName.StartsWith(
                    "car_",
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
                bool isCar = IsCarObject(objectName);
                bool insideLiftContext = liftContextDepth > 0;

                bool shouldAccelerate =
                    isLift ||
                    (isCar && insideLiftContext);

                if (accelerationEnabled &&
                    shouldAccelerate &&
                    originalDuration > 0f)
                {
                    __2 = originalDuration / Multiplier;

                    MelonLogger.Msg(
                        $"[LiftSpeed] Accelerated | " +
                        $"Object: {objectName} | " +
                        $"{originalDuration:F4}s -> {__2:F4}s | " +
                        $"Context: {insideLiftContext}"
                    );
                }
                else if (diagnosticEnabled)
                {
                    MelonLogger.Msg(
                        $"[LiftSpeed] Unchanged | " +
                        $"Object: {objectName} | " +
                        $"Duration: {originalDuration:F4}s | " +
                        $"Context: {insideLiftContext}"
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