using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaGodKiAndEvolvedCards
	{

		public static Task GodKiPlay(VegetaGodKi card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			return VegetaGodPride.GodKiPlay(card, ctx, cardPlay);
		}

	}
}
