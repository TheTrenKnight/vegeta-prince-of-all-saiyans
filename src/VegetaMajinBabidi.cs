// VegetaMajinBabidi: After Majin is played: adds Babidi's Influence (upgraded if Majin was) to the discard pile.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Compatibility;

namespace VegetaMod.VegetaCode.Cards.Common;

public static class VegetaMajinBabidi
{
	public static async Task PlayThenAddInfluence(Task formPlay, CardModel majin)
	{
		await formPlay;
		if (majin.Owner != null && majin.CombatState != null)
		{
			CardModel card = majin.CombatState.CreateCard<VegetaBabidisInfluence>(majin.Owner);
			if (majin.IsUpgraded)
			{
				VegetaBetaCompat.UpgradeInternal(card);
				card.FinalizeUpgradeInternal();
			}
			CardCmd.PreviewCardPileAdd(await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Discard, majin.Owner));
			await Cmd.Wait(0.5f);
		}
	}
}
