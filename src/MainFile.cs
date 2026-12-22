// MainFile: The mod's entry point the game calls when it loads Vegeta (ModId "Vegeta"): runs VegetaStartup.Start, which applies
// every patch and the start-up checks.

using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.Vegeta;

[ModInitializer("Initialize")]
public class MainFile
{
	public const string ModId = "Vegeta";

	public static Logger Logger { get; } = new Logger("Vegeta", LogType.Generic);

	public static void Initialize()
	{
		VegetaStartup.Start();
	}
}
