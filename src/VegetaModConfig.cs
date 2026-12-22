// VegetaModConfig: Vegeta's mod settings: Cell Games for all characters, turning off Vegeta's extra events, the mod's elites, and
// (kept out of the settings list, set on Vegeta's character screen) the gravity level and the "Disable hum" box.

using BaseLib.Config;

namespace VegetaMod.VegetaCode.Config;

public sealed class VegetaModConfig : SimpleModConfig
{
	public static bool CellForAllCharacters { get; set; }

	public static bool DisableExtraEvents { get; set; }

	// BaseLib takes the value here as the default (ModConfig.Init records it before loading the saved file).
	public static bool ModElites { get; set; } = true;

	public static bool ModElitesForAllCharacters { get; set; }

	[ConfigHideInUI]
	public static VegetaGravityLevel GravityRoom { get; set; }

	[ConfigHideInUI]
	public static bool GravityHumOff { get; set; }
}
