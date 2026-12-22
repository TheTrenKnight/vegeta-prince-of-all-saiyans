// VegetaGravityTrainingPower: the gravity level shown under Vegeta's health bar in a fight.
// It only SHOWS the level: the number on the icon is the gravity (10 ... 1000), its tooltip is titled "1000x Gravity" and lists the
// same lines as the select screen's rules box (VegetaGravitySelect.RuleLines). It does nothing itself: the rules run from the Saiyan
// Scouter (VegetaGravityRoom), so the penalties stay even if something takes this icon off him; the Scouter puts it back at the
// start of his turn.
// It counts as a buff so that Artifact (which stops debuffs) cannot keep it off him.
// Icon: Vegeta/Images/Powers/vegeta_gravity_training_power.png (64) and Powers/Big/ (128), found by the class name
// (VegetaPowerCode).
// Text: its description in powers.json is just "{Rules}", filled here.

using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using VegetaMod.VegetaCode.Gravity;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaGravityTrainingPower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	// "1000x Gravity" (the same title as the level's tip on the Scouter)
	public override LocString Title
	{
		get
		{
			LocString title = new LocString("settings_ui", "VEGETAMOD-GRAVITY_ROOM.scouterTitle");
			title.Add("Gravity", (decimal)(Amount > 0 ? Amount : 1));
			return title;
		}
	}

	public override LocString Description
	{
		get
		{
			int rank = VegetaGravity.RankOf(Amount);
			LocString text = new LocString("powers", Id.Entry + ".description");
			text.Add("Rules", rank > 0
				? string.Join("\n", VegetaGravitySelect.RuleLines(rank))
				: new LocString("settings_ui", "VEGETAMOD-GRAVITY_ROOM.normal").GetFormattedText());
			return text;
		}
	}
}
