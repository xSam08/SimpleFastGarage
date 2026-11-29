using MelonLoader;
using SimpleFastGarage.Features;

[assembly: MelonInfo(
    typeof(SimpleFastGarage.Main),
    "SimpleFastGarage",
    "0.3.2",
    "SimpleFastGarage"
)]

namespace SimpleFastGarage
{
    public sealed class Main : MelonMod
    {
        public override void OnInitializeMelon()
        {
            MelonLogger.Msg(
                "SimpleFastGarage v0.3.2 initialized."
            );

            LiftSpeed.Initialize(HarmonyInstance);
            ExteriorWash.Initialize(HarmonyInstance);
            InteriorClean.Initialize(HarmonyInstance);
            AudioDiagnostic.Initialize();
        }

        public override void OnUpdate()
        {
            LiftSpeed.Update();
            ExteriorWash.Update();
            InteriorClean.Update();
            AudioDiagnostic.Update();
        }
    }
}