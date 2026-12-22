// VegetaGravityStatText: the tooltip of the two gravity stat powers: more / less / even, or trained with no gravity loss, with the
// size of the change, the level's loss and Train's gains.

using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Gravity;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

internal static class VegetaGravityStatText
{
	/// <summary>The tooltip: more / less / even, with the size of the change, the level's loss and Train's gains.</summary>
	public static LocString For(PowerModel power, int net, int loss)
	{
		if (!power.IsMutable) { return new LocString("powers", power.Id.Entry + ".description"); }
		// below 60x / 70x the level takes nothing: then there is only Train's gain to tell, without a "Gravity: -0" part
		LocString text = new LocString("powers", power.Id.Entry + (loss == 0 ? ".trained" : net > 0 ? ".more" : net < 0 ? ".less" : ".even"));
		text.Add("Change", (decimal)System.Math.Abs(net));
		text.Add("Loss", (decimal)loss);
		text.Add("Trained", (decimal)(net + loss));
		return text;
	}
}
