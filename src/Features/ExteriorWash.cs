using System;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    internal static class ExteriorWash
    {
        private static readonly ServiceTiming timing =
            new ServiceTiming("ExteriorWash", 1.0f);

        internal static void Initialize(HarmonyLib.Harmony harmony)
        {
            var original = AccessTools.Method(
                typeof(GarageTool),
                "StartAnim",
                new Type[]
                {
                    typeof(CarLoader)
                }
            );

            var prefix = AccessTools.Method(
                typeof(ExteriorWash),
                nameof(BeforeStartAnim)
            );

            if (original == null || prefix == null)
            {
                MelonLogger.Warning(
                    "[ExteriorWash] Could not find target methods."
                );

                return;
            }

            harmony.Patch(
                original,
                prefix: new HarmonyMethod(prefix)
            );

            MelonLogger.Msg(
                "[ExteriorWash] GarageTool.StartAnim patch registered."
            );

            MelonLogger.Msg(
                "[ExteriorWash] F8: Toggle exterior wash acceleration."
            );
        }

        internal static void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                timing.Toggle();
            }
        }

        private static void BeforeStartAnim(GarageTool __instance)
        {
            if (!timing.Enabled || __instance == null)
            {
                return;
            }

            try
            {
                var carWash = __instance.TryCast<CarWashLogic>();

                if (carWash == null)
                {
                    return;
                }

                timing.Apply(carWash);
            }
            catch (Exception exception)
            {
                MelonLogger.Error(
                    $"[ExteriorWash] {exception}"
                );
            }
        }
    }
}