using System;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace SimpleFastGarage.Features
{
    internal static class ExteriorWash
    {
        private static readonly ServiceTiming timing =
            new ServiceTiming("ExteriorWash", 2.0f);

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
                "[ExteriorWash] GarageTool.StartAnim patch registered."
            );

            MelonLogger.Msg(
                "[ExteriorWash] F8: Toggle exterior wash acceleration."
            );
        }

        internal static void Update()
        {
            timing.Update();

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

        private static void AfterStartAnim(GarageTool __instance)
        {
            if (!timing.Enabled || __instance == null)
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