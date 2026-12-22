// VegetaTrainRestSiteOption: the rest site action "Train" of the Capsule Corp Gravity Training Room.
// From 10x gravity every rest site offers it.
// Name and text: rest_site_ui table, keys OPTION_VEGETAMOD_TRAIN.*; the question's own words: settings_ui,
// VEGETAMOD-GRAVITY_ROOM.train*.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Gravity;

public sealed class VegetaTrainRestSiteOption : CustomRestSiteOption
{
	public const string Id = "VEGETAMOD_TRAIN";

	public const string IconPath = "res://Vegeta/Images/RestSite/option_vegetamod_train.png";

	// the same dial click the chamber's rocker makes when the level goes up (under res://Vegeta/Audio/).
	private const string Sound = "sfx/ui/gravity_raise.wav";
	private const float SoundDb = -9f;

	public override string OptionId => Id;

	public override string CustomIconPath => IconPath;

	public override IEnumerable<string> AssetPaths => new[] { IconPath };

	public VegetaTrainRestSiteOption(Player owner)
		: base(owner)
	{
	}

	public override async Task<bool> OnSelect()
	{
		uint choiceId = RunManager.Instance.PlayerChoiceSynchronizer.ReserveChoiceId(Owner);
		VegetaSaiyanScouter scouter = VegetaSaiyanScouter.ResolveScouter(Owner);
		bool dexterityOpen = VegetaGravityRoom.CanTrainDexterity(scouter);   // once per act
		int? pick;
		bool screen = false;   // the Train screen was shown
		if (LocalContext.IsMe(Owner))
		{
			screen = VegetaTrainScreen.Ready();
			pick = screen
				? await VegetaTrainScreen.Ask(scouter == null ? 0 : scouter.GravityRank, dexterityOpen)
				: await VegetaTrainQuestion.Ask(dexterityOpen);
			RunManager.Instance.PlayerChoiceSynchronizer.SyncLocalChoice(Owner, choiceId, PlayerChoiceResult.FromIndex(pick));
		}
		else
		{
			pick = (await RunManager.Instance.PlayerChoiceSynchronizer.WaitForRemoteChoice(Owner, choiceId)).AsIndexOrNull();
		}
		if ((pick != 0 && pick != 1) || (pick == 1 && !dexterityOpen))
		{
			return false;   // backed out: the action is not used up
		}
		VegetaGravityRoom.Trained(scouter, strength: pick == 0);
		if (LocalContext.IsMe(Owner) && !screen)
		{
			AudioStream click = VegetaBasics.LoadSound(Sound);
			if (click != null) { VegetaBasics.PlayOnce(click, SoundDb); }
		}
		return true;
	}
}
