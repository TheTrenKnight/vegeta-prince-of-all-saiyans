using System;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaSuperSaiyanAttackHook
	{
		public static Task SsAfterCard(PowerModel power, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaFormRules.SsAfterCard(power, ctx, play);
		}
	}
}
