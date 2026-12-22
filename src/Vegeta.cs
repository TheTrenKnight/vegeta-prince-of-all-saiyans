// VegetaMod.VegetaCode.Characters.Vegeta: the character.

using System.Collections.Generic;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Characters;

public class Vegeta : PlaceholderCharacterModel
{

	// his name colour, also the relic pool's lab outline (VegetaRelicPool)
	public static readonly Color Orange = new Color("f39c12");

	// the co-op rock-paper-scissors hands: point, rock, paper, scissors (also loaded ahead, ExtraAssetPaths)
	private static readonly string[] HandArt = new string[4] { "res://images/ui/hands/multiplayer_hand_vegeta_point.png", "res://images/ui/hands/multiplayer_hand_vegeta_rock.png", "res://images/ui/hands/multiplayer_hand_vegeta_paper.png", "res://images/ui/hands/multiplayer_hand_vegeta_scissors.png" };

	public override string PlaceholderID => "ironclad";

	public override Color NameColor => Orange;

	public override CharacterGender Gender => (CharacterGender)2;

	public override int StartingHp => 80;

	// 4 Strike, Does a machine like yourself ever experience fear?, 4 Defend, Charge Ki, Power Ball
	public override IEnumerable<CardModel> StartingDeck
	{
		get
		{
			List<CardModel> list = new List<CardModel>();
			for (int i = 0; i < 4; i++)
			{
				list.Add((CardModel)(object)ModelDb.Card<VegetaStrike>());
			}
			list.Add((CardModel)(object)ModelDb.Card<VegetaExperienceFear>());
			for (int j = 0; j < 4; j++)
			{
				list.Add((CardModel)(object)ModelDb.Card<VegetaDefend>());
			}
			list.Add((CardModel)(object)ModelDb.Card<VegetaChargeKi>());
			list.Add((CardModel)(object)ModelDb.Card<VegetaPowerBall>());
			return list.AsReadOnly();
		}
	}

	public override IReadOnlyList<RelicModel> StartingRelics
	{
		get
		{
			List<RelicModel> list = new List<RelicModel>();
			list.Add((RelicModel)(object)ModelDb.Relic<VegetaSaiyanScouter>());
			return list.AsReadOnly();
		}
	}

	public override CardPoolModel CardPool => (CardPoolModel)(object)ModelDb.CardPool<VegetaCardPool>();

	public override RelicPoolModel RelicPool => (RelicPoolModel)(object)ModelDb.RelicPool<VegetaRelicPool>();

	public override PotionPoolModel PotionPool => (PotionPoolModel)(object)ModelDb.PotionPool<VegetaPotionPool>();

	public override string CustomVisualPath => "res://Vegeta/Scenes/VegetaVisual.tscn";

	public override string CustomCharacterSelectBg => "res://Vegeta/Scenes/CharSelect/VegetaCharSelectBg.tscn";

	public override string CustomIconTexturePath => "Vegeta/Images/Charui/character_icon_char_name.png";

	public override Control CustomIcon => VegetaHookWorks.CharacterIcon(this);

	public override string CustomCharacterSelectIconPath => "Vegeta/Images/Charui/char_select_char_name.png";

	public override string CustomCharacterSelectLockedIconPath => "Vegeta/Images/Charui/char_select_char_name_locked.png";

	public override string CustomMapMarkerPath => "Vegeta/Images/Charui/map_marker_char_name.png";

	public override string CustomArmPointingTexturePath => HandArt[0];

	public override string CustomArmRockTexturePath => HandArt[1];

	public override string CustomArmPaperTexturePath => HandArt[2];

	public override string CustomArmScissorsTexturePath => HandArt[3];

	public override string CustomCharacterSelectTransitionPath => "res://Vegeta/Materials/Transitions/vegeta_transition_mat.tres";

	public override string CharacterTransitionSfx => "event:/sfx/ui/wipe_vegeta";

	protected override IEnumerable<string> ExtraAssetPaths => HandArt;

	public override List<string> GetArchitectAttackVfx()
	{
		List<string> list = new List<string>();
		list.Add("vfx/vfx_attack_blunt");
		list.Add("vfx/vfx_heavy_blunt");
		list.Add("vfx/vfx_attack_slash");
		list.Add("vfx/vfx_bloody_impact");
		list.Add("vfx/vfx_rock_shatter");
		return list;
	}
}
