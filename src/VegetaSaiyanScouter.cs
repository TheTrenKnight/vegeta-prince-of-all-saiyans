// VegetaSaiyanScouter: the relic "Saiyan Scouter" (Starter).
// Text: Gain 2 extra Ki at the start of your first turn each combat. Whenever you play a Strike or take damage from an enemy, gain 1
// Ki. End of combat: if your HP is below 50%, gain 2 Max HP.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Relics;

public class VegetaSaiyanScouter : VegetaRelic
{

	public bool _pendingOpeningCombatKi;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => GravityActive
		? new IHoverTip[] { (IHoverTip)VegetaRelicCode.KiTip(), VegetaMod.VegetaCode.Patches.VegetaGravitySelect.ScouterTip(_gravityRank) }
		: new IHoverTip[1] { (IHoverTip)VegetaRelicCode.KiTip() };

	// Nothing raises or reads them: the Energy Rings bonus and the Prince of All Saiyans play count belonged to old designs (Energy
	// Rings is one hit, Prince of All Saiyans has no growing hits), so every save holds 0 and nothing is lost. Do not give them a
	// new meaning.
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int _consecutiveEnergyBlastBonusThisRun { get; set; }

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int _princeOfAllSaiyansPlayCountThisRun { get; set; }

	public override RelicRarity Rarity => RelicRarity.Starter;

	// ---- Capsule Corp Gravity Training Room.
	private int _gravityRank;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int VegetaGravityRank
	{
		get { return _gravityRank; }
		set
		{
			AssertMutable();
			_gravityRank = VegetaMod.VegetaCode.Gravity.VegetaGravity.Clamp(value);
		}
	}

	public int GravityRank => _gravityRank;

	/// <summary>A gravity level is set on this Scouter and its owner is Vegeta.</summary>
	public bool GravityActive => _gravityRank >= 1 && Owner != null && Owner.Character is VegetaMod.VegetaCode.Characters.Vegeta;

	// Meditate (400x and up): the rest site it belongs to in the current act (the first one reached; act x 1000 + floor), and the rest
	// site where it was last used. Saved, so leaving and continuing a run in the middle of a rest site changes nothing.
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int VegetaGravityMeditateSite { get; set; }

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int VegetaGravityMeditateUsedSite { get; set; }

	// Train (10x and up): how much Strength and Dexterity the rest site action has given in this run. Saved.
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int VegetaGravityTrainedStrength { get; set; }

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int VegetaGravityTrainedDexterity { get; set; }

	// the act (1, 2, 3) in which Dexterity was last trained: it can be trained once per act. Saved.
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int VegetaGravityDexterityAct { get; set; }

	public virtual decimal OpeningCombatKiBonus => 2m;

	public virtual decimal KiOnEnemyDamage => 1m;

	public static VegetaSaiyanScouter ResolveScouter(Player owner)
	{
		return VegetaSmallCode.ScouterOf(owner);
	}

	public static void MarkPendingSuperSaiyanTransformFollowup(Player player)
	{
		VegetaSmallCode.MarkTransformFollowup(player);
	}

	public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
	{
		return VegetaRelicCode.Hurt(this, choiceContext, target, result, props, dealer, cardSource);
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		return VegetaRelicCode.CardPlayed(this, context, cardPlay);
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		return VegetaRelicCode.RoomEntered(this, room);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		await VegetaRelicCode.TurnStart(this, choiceContext, player);
		// gravity: the level's icon and gravity's Strength and Dexterity under his health bar are put back if something took them
		// off
		if (player == Owner) { await VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.ShowLevel(this); }
	}

	// gravity: a fallen player's powers are all taken off, and a revive is simply a heal of the fallen (CreatureCmd.Heal /
	// SetCurrentHp), after which the game tells every listener that his HP changed.
	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (delta > 0m && Owner != null && creature == Owner.Creature) { await VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.ShowLevel(this); }
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		return VegetaRelicCode.CombatEnd(this, room);
	}

	// ---- gravity hooks: each does nothing while no gravity rank is set
	public override decimal ModifyDamageMultiplicative(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
	{
		return VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.DamageMultiplicative(this, target, props, dealer);
	}

	public override decimal ModifyGoldGained(Player player, decimal amount)
	{
		return VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.GoldGained(this, player, amount);
	}

	public override Task BeforeCombatStartLate()
	{
		return VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.CombatStart(this);
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		return VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.CombatWon(this, room);
	}

	public override bool TryModifyRestSiteOptions(Player player, ICollection<MegaCrit.Sts2.Core.Entities.RestSite.RestSiteOption> options)
	{
		return VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.RestOptions(this, player, options);
	}

	public override bool ShouldDisableRemainingRestSiteOptions(Player player)
	{
		return VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.CampDone(this, player);
	}

	// 1000x gravity, "The Strongest in the Universe": the combat in which the one killing blow per combat was already survived (not
	// saved: a combat left and continued starts again from its beginning, with the save unused) Held weakly: the finished combat is
	// not kept in memory by this note until the next save is used.
	internal System.WeakReference<object> VegetaGravitySurvivedIn;

	public override bool ShouldDie(Creature creature)
	{
		return VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.ShouldDie(this, creature);
	}

	public override Task AfterPreventingDeath(Creature creature)
	{
		return VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.AfterPreventingDeath(this, creature);
	}
}
