using System;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    internal static class InteriorClean
    {
        private static readonly ServiceTiming timing =
            new ServiceTiming("InteriorClean", 2.0f);

        internal static void Initialize(HarmonyLib.Harmony harmony)
        {
            var original = AccessTools.Method(
                typeof(InteriorDetailingToolkitLogic),
                "StartAnim",
                new Type[]
                {
                    typeof(CarLoader)
                }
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
                "[InteriorClean] StartAnim patch registered."
            );

            MelonLogger.Msg(
                "[InteriorClean] F9: Toggle interior cleaning acceleration."
            );
        }

        internal static void Update()
        {
            timing.Update();

            if (Input.GetKeyDown(KeyCode.F9))
            {
                timing.Toggle();
            }
        }

        private static void BeforeStartAnim(
            InteriorDetailingToolkitLogic __instance
        )
        {
            timing.Apply(__instance);
        }

        private static void AfterStartAnim(
            InteriorDetailingToolkitLogic __instance
        )
        {
            timing.Started(__instance);
        }
    }
}