using MelonLoader;
using SimpleFastGarage.Features;

[assembly: MelonInfo(
    typeof(SimpleFastGarage.Main),
    "SimpleFastGarage",
    "0.1.0",
    "SimpleFastGarage"
)]

namespace SimpleFastGarage
{
    public sealed class Main : MelonMod
    {
        public override void OnInitializeMelon()
        {
            MelonLogger.Msg(
                "SimpleFastGarage v0.1.0 initialized."
            );

            LiftSpeed.Initialize(HarmonyInstance);
        }

        public override void OnUpdate()
        {
            LiftSpeed.Update();
        }
    }
}