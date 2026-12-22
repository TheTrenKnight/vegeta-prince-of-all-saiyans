// VegetaMeditateRestSiteOption: the rest site action "Meditate" of the Capsule Corp Gravity Training Room.
// Remove 1 card of your choice from your deck, the same way the game's own Cook action removes cards (cards the game marks as not
// removable stay).
// Sound: a singing bowl, once, when the action is chosen.

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Gravity;

public sealed class VegetaMeditateRestSiteOption : CustomRestSiteOption
{
	public const string IconPath = "res://Vegeta/Images/RestSite/option_vegetamod_meditate.png";

	// under res://Vegeta/Audio/ (the sample is levelled to -1 dBFS, so this sets how loud it plays)
	private const string Sound = "sfx/ui/meditate.wav";
	private const float SoundDb = -8f;

	public const string Id = "VEGETAMOD_MEDITATE";

	public override string OptionId => Id;

	public override string CustomIconPath => IconPath;

	public override IEnumerable<string> AssetPaths => new[] { IconPath };

	public override bool IsEnabled => Owner.Deck.Cards.Any(c => c.IsRemovable);

	public VegetaMeditateRestSiteOption(Player owner)
		: base(owner)
	{
	}

	public override async Task<bool> OnSelect()
	{
		if (LocalContext.IsMe(Owner))
		{
			AudioStream bowl = VegetaBasics.LoadSound(Sound);
			if (bowl != null) { VegetaBasics.PlayOnce(bowl, SoundDb); }
		}
		CardSelectorPrefs prefs = new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1)
		{
			Cancelable = true,
			RequireManualConfirmation = true
		};
		IEnumerable<CardModel> picked = await CardSelectCmd.FromDeckForRemoval(Owner, prefs);
		if (!picked.Any())
		{
			return false;   // backed out: the action is not used up
		}
		foreach (CardModel card in picked)
		{
			await CardPileCmd.RemoveFromDeck(card);
		}
		VegetaGravityRoom.Meditated(VegetaSaiyanScouter.ResolveScouter(Owner));
		return true;
	}
}
