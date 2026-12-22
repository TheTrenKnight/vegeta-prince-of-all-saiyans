using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaAuraTryPlay
	{
		public static void AuraTryPlay(Sprite2D staticModel, Creature creature, string cardEntryId)
		{
			VegetaAura.CardPlayed(staticModel, creature, cardEntryId);
		}
	}
}
