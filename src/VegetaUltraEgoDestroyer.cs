// VegetaUltraEgoDestroyer: the card "Ultra Ego Destroyer" (Ancient Skill; 0 Energy; target: Self).
// Text: Enter Ultra Ego Destroyer. Return HAKAI! to your Hand. Exhaust.
// Played by VegetaCardsPeakHakai.PeakPlay.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace VegetaMod.VegetaCode.Cards.Ancient;

public class VegetaUltraEgoDestroyer : VegetaCard
{
	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	protected override bool IsPlayable => VegetaCardRules.DestroyerReady(this, base.IsPlayable);

	public VegetaUltraEgoDestroyer()
		: base(0, CardType.Skill, CardRarity.Ancient, TargetType.Self)
	{
	}

	public Task OnPlayBeforeHakai(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.DestroyerAwakens(this, choiceContext, cardPlay);
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardsPeakHakai.PeakPlay(this, choiceContext, cardPlay);
	}
}
