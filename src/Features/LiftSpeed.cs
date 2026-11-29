using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    /// <summary>
    /// Accelerates car lift animations while preserving unrelated
    /// vehicle animations and original gameplay mechanics.
    /// Uses scoped Harmony patches to identify lift-related operations.
    /// </summary>
    internal static class LiftSpeed
    {
        /// <summary>
        /// Defines the acceleration multiplier applied to lift-related
        /// animation durations.
        /// </summary>
        private const float Multiplier = 4.0f;

        /// <summary>
        /// Tracks the current thread's nested lift execution context.
        /// A positive value indicates that a lift-related method is
        /// currently being executed.
        /// </summary>
        [ThreadStatic]
        private static int liftContextDepth;

        /// <summary>
        /// Registers the LeanTween interception patch and the scoped
        /// CarLifter context patches required for lift acceleration.
        /// </summary>
        /// <param name="harmony">
        /// The Harmony instance used to register runtime patches.
        /// </param>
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

            RegisterLiftContext(harmony);

            MelonLogger.Msg(
                $"[LiftSpeed] Enabled (x{Multiplier:F1})."
            );
        }

        /// <summary>
        /// Discovers and patches lift-related methods, coroutine state
        /// machines, and callbacks declared within the CarLifter class.
        /// Establishes the execution context required to distinguish
        /// lift animations from unrelated vehicle animations.
        /// </summary>
        /// <param name="harmony">
        /// The Harmony instance used to register context patches.
        /// </param>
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

            // Register context patches for the primary lift methods.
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

                RegisterContextPatch(
                    harmony,
                    method,
                    prefix,
                    finalizer
                );
            }

            // Unity coroutines execute through compiler-generated state
            // machines. Patching MoveNext establishes the lift context
            // during individual coroutine execution steps.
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

                    // Animation callbacks may create additional tweens
                    // after the original lift method has returned.
                    bool isCallback =
                        method.Name.StartsWith("_MoveMiddleToFloor_b__") ||
                        method.Name.StartsWith("_MoveMedFromFloor_b__") ||
                        method.Name.StartsWith("_MoveUp_b__") ||
                        method.Name.StartsWith("_MoveDown_b__");

                    if (!isMoveNext && !isCallback)
                    {
                        continue;
                    }

                    RegisterContextPatch(
                        harmony,
                        method,
                        prefix,
                        finalizer
                    );
                }
            }
        }

        /// <summary>
        /// Registers a context prefix and finalizer for the specified
        /// lift-related method. Logs an error if registration fails.
        /// </summary>
        /// <param name="harmony">
        /// The Harmony instance responsible for applying the patch.
        /// </param>
        /// <param name="method">
        /// The original lift-related method to intercept.
        /// </param>
        /// <param name="prefix">
        /// The Harmony prefix that enters the lift execution context.
        /// </param>
        /// <param name="finalizer">
        /// The Harmony finalizer that exits the lift execution context.
        /// </param>
        private static void RegisterContextPatch(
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
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[LiftSpeed] Context patch failed: " +
                    $"{method.Name} | {exception}"
                );
            }
        }

        /// <summary>
        /// Enters a lift-related execution context by incrementing
        /// the current thread's context depth.
        /// Supports nested lift method invocations.
        /// </summary>
        private static void EnterLiftContext()
        {
            liftContextDepth++;
        }

        /// <summary>
        /// Exits the current lift execution context by decrementing
        /// its depth without allowing the counter to become negative.
        /// Executes even when the patched method throws a managed exception.
        /// </summary>
        /// <param name="__exception">
        /// The exception thrown during the patched invocation, if any.
        /// </param>
        /// <returns>
        /// The original exception, preserving exception propagation.
        /// </returns>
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

        /// <summary>
        /// Determines whether a game object matches the car lift
        /// naming convention.
        /// </summary>
        /// <param name="objectName">
        /// The name of the game object to evaluate.
        /// </param>
        /// <returns>
        /// True if the object name starts with the lift-specific prefix;
        /// otherwise, false.
        /// </returns>
        private static bool IsLiftObject(string objectName)
        {
            return !string.IsNullOrEmpty(objectName) &&
                objectName.StartsWith(
                    "Car_lift",
                    StringComparison.OrdinalIgnoreCase
                );
        }

        /// <summary>
        /// Determines whether a game object matches the vehicle
        /// naming convention.
        /// </summary>
        /// <param name="objectName">
        /// The name of the game object to evaluate.
        /// </param>
        /// <returns>
        /// True if the object name starts with the vehicle-specific prefix;
        /// otherwise, false.
        /// </returns>
        private static bool IsCarObject(string objectName)
        {
            return !string.IsNullOrEmpty(objectName) &&
                objectName.StartsWith(
                    "car_",
                    StringComparison.OrdinalIgnoreCase
                );
        }

        /// <summary>
        /// Intercepts LeanTween animation creation and reduces the duration
        /// of lift-related animations by the configured multiplier.
        /// Vehicle animations are accelerated only within an active lift
        /// execution context to preserve unrelated gameplay animations.
        /// </summary>
        /// <param name="__0">
        /// The game object targeted by the animation.
        /// </param>
        /// <param name="__1">
        /// The original tween target vector supplied by LeanTween.
        /// </param>
        /// <param name="__2">
        /// The animation duration, passed by reference so it can be
        /// adjusted before the original method executes.
        /// </param>
        private static void BeforePushNewTween(
            GameObject __0,
            Vector3 __1,
            ref float __2
        )
        {
            try
            {
                if (__0 == null || __2 <= 0f)
                {
                    return;
                }

                string objectName = __0.name;

                bool isLift = IsLiftObject(objectName);
                bool isCar = IsCarObject(objectName);
                bool insideLiftContext = liftContextDepth > 0;

                // Lift objects can be accelerated directly, while vehicle
                // objects must be restricted to an active lift context.
                // This avoids accelerating unrelated vehicle animations.
                if (isLift || (isCar && insideLiftContext))
                {
                    __2 /= Multiplier;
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