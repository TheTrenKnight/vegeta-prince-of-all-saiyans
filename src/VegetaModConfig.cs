// VegetaModConfig: Vegeta's mod settings: Cell Games for all characters, turning off Vegeta's extra events, the mod's elites,
// Vegeta's fly-in, the scouter bar, and (kept out of the settings list) the gravity level and the "Disable hum" and "Disable music"
// boxes of his character screen and the volumes and "Quieter Prince" of the Vegeta Mod panel in the top bar.

using BaseLib.Config;

namespace VegetaMod.VegetaCode.Config;

public sealed class VegetaModConfig : SimpleModConfig
{
	public static bool CellForAllCharacters { get; set; }

	public static bool DisableExtraEvents { get; set; }

	// BaseLib takes the value here as the default (ModConfig.Init records it before loading the saved file).
	public static bool ModElites { get; set; } = true;

	public static bool ModElitesForAllCharacters { get; set; }

	public static bool VegetaFlyIn { get; set; } = true;

	public static VegetaMod.VegetaCode.Presentation.VegetaFormBarPlace FormBar { get; set; }

	public static bool FormBarFaded { get; set; } = true;

	[ConfigHideInUI]
	public static bool FormBarFolded { get; set; }

	[ConfigHideInUI]
	public static VegetaMod.VegetaCode.Presentation.VegetaFormBarView FormBarView { get; set; }

	[ConfigHideInUI]
	public static VegetaGravityLevel GravityRoom { get; set; }

	[ConfigHideInUI]
	public static bool GravityHumOff { get; set; }

	[ConfigHideInUI]
	public static bool SelectMusicOff { get; set; }

	[ConfigHideInUI]
	public static int VoiceVolume { get; set; } = 100;

	[ConfigHideInUI]
	public static bool VoicesMuted { get; set; }

	[ConfigHideInUI]
	public static int EffectVolume { get; set; } = 100;

	[ConfigHideInUI]
	public static bool EffectsMuted { get; set; }

	[ConfigHideInUI]
	public static int AuraVolume { get; set; } = 50;

	[ConfigHideInUI]
	public static bool AuraMuted { get; set; }

	[ConfigHideInUI]
	public static bool QuieterPrince { get; set; }

	[ConfigHideInUI]
	public static VegetaMod.VegetaCode.Helpers.VegetaVoiceTongue VoiceLanguage { get; set; }

	[ConfigHideInUI]
	public static bool BossMusic { get; set; } = true;
}
