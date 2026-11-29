using MelonLoader;
using SimpleFastGarage.Features;

[assembly: MelonInfo(
    typeof(SimpleFastGarage.Main),
    "SimpleFastGarage",
    "1.0.0",
    "SimpleFastGarage"
)]

namespace SimpleFastGarage
{
    /// <summary>
    /// Represents the main entry point of the SimpleFastGarage mod.
    /// Initializes all acceleration features and manages their
    /// runtime updates through the MelonLoader lifecycle.
    /// </summary>
    public sealed class Main : MelonMod
    {
        /// <summary>
        /// Initializes the mod and registers the Harmony patches required
        /// for car lift acceleration, exterior washing, and interior cleaning.
        /// All features are enabled automatically when the game starts.
        /// </summary>
        public override void OnInitializeMelon()
        {
            LiftSpeed.Initialize(HarmonyInstance);
            ExteriorWash.Initialize(HarmonyInstance);
            InteriorClean.Initialize(HarmonyInstance);

            MelonLogger.Msg(
                "SimpleFastGarage v1.0.0 initialized."
            );
        }

        /// <summary>
        /// Updates the active exterior washing and interior cleaning services
        /// on each game frame to synchronize audio playback and restore
        /// original service durations when necessary.
        /// </summary>
        public override void OnUpdate()
        {
            ExteriorWash.Update();
            InteriorClean.Update();
        }
    }
}
