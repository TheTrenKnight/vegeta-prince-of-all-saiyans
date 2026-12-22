// VegetaScouterReading: the card "Scouter Reading" (Rare Skill; 1 Energy; target: Self).
// Text: Look at the top 5 cards of your Draw Pile. Add 1 of them to your Hand. It costs 0 Energy this turn.
// Upgrade: loses Exhaust.
// Played by VegetaCardMoves.ScouterReading.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaScouterReading : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("DrawPick", 1m), new DynamicVar("Look", 5m) };

	public VegetaScouterReading()
		: base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.ScouterReading(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		_ = Keywords;   // reads the keyword list once before changing it, as the old table step did
		RemoveKeyword(CardKeyword.Exhaust);
	}
}
