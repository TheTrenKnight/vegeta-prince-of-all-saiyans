using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Events;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Potions;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Patches
{
	public static class VegetaSmallCode
	{
		private static MethodInfo s_amountChanged;

		private static readonly Task Done = Task.CompletedTask;

		private static void ShowAmount(PowerModel power)
		{
			if (s_amountChanged == null)
			{
				s_amountChanged = VegetaGameInternals.PowerDisplayAmountChanged;
			}
			s_amountChanged.Invoke(power, null);
		}

		private static void SetVar(PowerModel power, string name, decimal value)
		{
			power.DynamicVars[name].BaseValue = value;
		}

		private static bool IsVegeta(Player player)
		{
			if (player != null)
			{
				return player.Character is VegetaMod.VegetaCode.Characters.Vegeta;
			}
			return false;
		}

		private static bool OwnedBy(Player player, PowerModel power)
		{
			if (player != null)
			{
				return player.Creature == power.Owner;
			}
			return false;
		}

		private static string FirstImage(string first, string second, string fallback)
		{
			if (ResourceLoader.Exists(first, ""))
			{
				return first;
			}
			if (second != null && ResourceLoader.Exists(second, ""))
			{
				return second;
			}
			return fallback;
		}

		private static string StrengthBig()
		{
			return ImageHelper.GetImagePath("powers/strength_power.png");
		}

		private static string StrengthPacked()
		{
			return ImageHelper.GetImagePath("atlases/power_atlas.sprites/strength_power.tres");
		}

		private static Node SceneRoot(Node node)
		{
			SceneTree tree = node.GetTree();
			if (tree != null)
			{
				return (Node)(object)tree.Root;
			}
			return null;
		}

		private static Node MainRoot()
		{
			MainLoop mainLoop = Engine.GetMainLoop();
			SceneTree val = (SceneTree)(object)((mainLoop is SceneTree) ? mainLoop : null);
			if (val != null)
			{
				return (Node)(object)val.Root;
			}
			return null;
		}

		public static Task ArchitectNow(CellGames ev)
		{
			if (((EventModel)ev).Owner == null || !LocalContext.IsMe(((EventModel)ev).Owner))
			{
				return Done;
			}
			return RunManager.Instance.EnterRoom((AbstractRoom)new EventRoom((EventModel)(object)ModelDb.Event<TheArchitect>()));
		}

		public static Task ArchitectLater(CellGames ev)
		{
			if (((EventModel)ev).Owner != null && LocalContext.IsMe(((EventModel)ev).Owner))
			{
				Callable val = Callable.From((Action)delegate
				{
					TaskHelper.RunSafely(ev.EnterArchitect());
				});
				val.CallDeferred((Variant[])(object)new Variant[0]);
			}
			return Done;
		}

		public static Task CellResume(CellGames ev, AbstractRoom room)
		{
			EventOption item = new EventOption(ev, new Func<Task>(ev.ScheduleEnterArchitect), "PROCEED", false, true, new IHoverTip[0]);
			ev.ShowState(ev.PageText("VICTORY"), new List<EventOption> { item });
			return Done;
		}

		public static string ShenronPortrait(VegetaShenronDragonRitual ev)
		{
			return FirstImage("res://images/events/vegeta_shenron_dragon_ritual.png", null, "res://images/events/vegeta_senzu_beans_at_korins_tower.png");
		}

		public static Task ShenronLeave(VegetaShenronDragonRitual ev)
		{
			ev.FinishWith(ev.BaseLibPage("LEAVE"));
			return Done;
		}

		public static bool ExtraEventAllowed(IRunState runState)
		{
			if (!VegetaModConfig.DisableExtraEvents || !RunManager.Instance.IsSingleplayerOrFakeMultiplayer)
			{
				return VegetaEventEligibility.HasVegeta(runState);
			}
			return false;
		}

		public static VegetaSaiyanScouter ScouterOf(Player owner)
		{
			if (owner == null)
			{
				return null;
			}
			VegetaSaiyanScouter relic = owner.GetRelic<VegetaSaiyanScouter>();
			if (relic == null)
			{
				return owner.GetRelic<VegetaRoyalPedigree>();
			}
			return relic;
		}

		public static void MarkTransformFollowup(Player player)
		{
			VegetaMod.VegetaCode.Patches.VegetaCoreHooks.MarkFollowup(player);
		}

		public static decimal PedigreeEnergy(VegetaRoyalPedigree relic, Player player, decimal amount)
		{
			if (player != ((RelicModel)relic).Owner)
			{
				return amount;
			}
			return amount + ((DynamicVar)((RelicModel)relic).DynamicVars.Energy).BaseValue;
		}

		public static Task AttackBallRoom(VegetaAttackBall relic, AbstractRoom room)
		{
			if (room is CombatRoom)
			{
				relic._triggeredThisCombat = false;
				((RelicModel)relic).Status = (RelicStatus)0;
			}
			return Done;
		}

		public static void TouchOfOrobas(RelicModel starterRelic, ref RelicModel __result)
		{
			if (((AbstractModel)starterRelic).Id == ((AbstractModel)ModelDb.Relic<VegetaSaiyanScouter>()).Id)
			{
				__result = (RelicModel)(object)ModelDb.Relic<VegetaRoyalPedigree>();
			}
		}

		public static Task RefreshLook(PowerModel power, Creature applier, CardModel cardSource)
		{
			VegetaFormVisuals.Refresh(power.Owner);
			return Done;
		}

		public static Task Ss4Applied(PowerModel power, Creature applier, CardModel cardSource)
		{
			Player player = power.Owner.Player;
			if (player != null)
			{
				VegetaEgoHelper.UpgradeAllEgoCardsInCombat(player);
			}
			VegetaFormVisuals.Refresh(power.Owner);
			return Done;
		}

		public static Task SsTurnStartEarly(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaFormRules.SsTurnStartEarly(power, ctx, player);
		}

		public static string SsTextKey(PowerModel power, string defaultKey)
		{
			return VegetaSupremacy.SsTextKey(power, defaultKey);
		}

		public static decimal EnergyCap(PowerModel power, Player player, decimal amount)
		{
			if (!OwnedBy(player, power))
			{
				return amount;
			}
			return amount + (decimal)power.Amount;
		}

		public static int DoubleNextAttack(PowerModel power, CardModel card, Creature target, int playCount)
		{
			if ((int)card.Type != 1 || !OwnedBy(card.Owner, power))
			{
				return playCount;
			}
			return playCount + power.Amount;
		}

		public static decimal TempStrengthDamage(PowerModel power, Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource)
		{
			if (dealer == null || dealer != power.Owner || !ValuePropExtensions.IsPoweredAttack(props))
			{
				return 0m;
			}
			return power.Amount;
		}

		public static Task ShowStrengthAmount(PowerModel power, Creature applier, CardModel cardSource)
		{
			SetVar(power, "Strength", power.Amount);
			return Done;
		}

		public static Task StrengthAmountChanged(PowerModel power, PlayerChoiceContext ctx, PowerModel changed, decimal amount, Creature applier, CardModel cardSource)
		{
			SetVar(power, "Strength", power.Amount);
			return Done;
		}

		public static Task StrengthBefore(PowerModel power, Creature target, decimal amount, Creature applier, CardModel cardSource)
		{
			SetVar(power, "Strength", amount);
			return Done;
		}

		public static Task BlutzWaveApplied(VegetaBlutzWaveEnergyPower power, Creature applier, CardModel cardSource)
		{
			SetVar((PowerModel)(object)power, "Progress", power.Progress);
			ShowAmount((PowerModel)(object)power);
			return Done;
		}

		public static Task PrideApplied(VegetaSaiyanPridePower power, Creature applier, CardModel cardSource)
		{
			SetVar((PowerModel)(object)power, "Progress", power.Progress);
			ShowAmount((PowerModel)(object)power);
			return Done;
		}

		public static Task SupremacyApplied(VegetaSaiyanSupremacyPower power, Creature applier, CardModel cardSource)
		{
			SetVar((PowerModel)(object)power, "Supremacy", power.SupremacyCount);
			ShowAmount((PowerModel)(object)power);
			return Done;
		}

		public static void SupremacySet(VegetaSaiyanSupremacyPower power, int stacks)
		{
			((AbstractModel)power).AssertMutable();
			SetVar((PowerModel)(object)power, "Supremacy", (stacks >= 0) ? stacks : 0);
		}

		public static Task BeerusApplied(VegetaBeerusWisdomPower power, Creature applier, CardModel cardSource)
		{
			SetVar((PowerModel)(object)power, "EgoMultiplier", ((PowerModel)power).Amount);
			ShowAmount((PowerModel)(object)power);
			return Done;
		}

		public static void BeerusSet(VegetaBeerusWisdomPower power, int ritualProgressAtTurnStart)
		{
			((AbstractModel)power).AssertMutable();
			SetVar((PowerModel)(object)power, "PrideGain", (ritualProgressAtTurnStart < 1) ? 1 : ritualProgressAtTurnStart);
		}

		public static int BeerusProgress(VegetaBeerusWisdomPower power)
		{
			int intValue = ((PowerModel)power).DynamicVars["PrideGain"].IntValue;
			if (intValue >= 1)
			{
				return intValue;
			}
			return 1;
		}

		public static void MutationSet(VegetaIAmTheHypePower power, decimal damageBonus)
		{
			((AbstractModel)power).AssertMutable();
			power._damageBonus = damageBonus;
			SetVar((PowerModel)(object)power, "DamageBonus", damageBonus);
		}

		public static Task EchoTurnStart(VegetaNaturalConfidencePower power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaEgoCards.EchoTurnStart(power, ctx, player);
		}

		public static Task InsightChanged(VegetaInsightUltraEgoPower power, PlayerChoiceContext ctx, PowerModel changed, decimal amount, Creature applier, CardModel cardSource)
		{
			if ((object)changed == power)
			{
				InsightShow(power);
			}
			return Done;
		}

		public static void InsightShow(VegetaInsightUltraEgoPower power)
		{
			SetVar((PowerModel)(object)power, "Bonus", power.TotalBonus);
			ShowAmount((PowerModel)(object)power);
		}

		private static int Stacks(PowerModel power)
		{
			if (power.Amount >= 1)
			{
				return power.Amount;
			}
			return 1;
		}

		public static decimal HyperEnergy(VegetaRoomOfSpiritAndTimePower power)
		{
			return power._energyPerStack * (decimal)Stacks((PowerModel)(object)power);
		}

		public static decimal HyperStars(VegetaRoomOfSpiritAndTimePower power)
		{
			return power._starsPerStack * (decimal)Stacks((PowerModel)(object)power);
		}

		public static decimal HyperDraw(VegetaRoomOfSpiritAndTimePower power)
		{
			return power._drawPerStack * (decimal)Stacks((PowerModel)(object)power);
		}

		public static void HyperVars(VegetaRoomOfSpiritAndTimePower power)
		{
			SetVar((PowerModel)(object)power, "Energy", HyperEnergy(power));
			SetVar((PowerModel)(object)power, "Stars", HyperStars(power));
			SetVar((PowerModel)(object)power, "Draw", HyperDraw(power));
		}

		public static Task HyperApplied(VegetaRoomOfSpiritAndTimePower power, Creature applier, CardModel cardSource)
		{
			HyperVars(power);
			ShowAmount((PowerModel)(object)power);
			return Done;
		}

		private static decimal NotBelowZero(int amount)
		{
			if (amount >= 0)
			{
				return amount;
			}
			return 0m;
		}

		public static decimal BlutzStrength(VegetaPowerOfEgoPower power)
		{
			return NotBelowZero(((PowerModel)power).Amount);
		}

		public static void BlutzShow(VegetaPowerOfEgoPower power)
		{
			VegetaEgoPlating.Show(power);
		}

		public static Task BlutzChanged(VegetaPowerOfEgoPower power, PlayerChoiceContext ctx, PowerModel changed, decimal amount, Creature applier, CardModel cardSource)
		{
			if ((object)changed == power || (changed is VegetaPowerOfEgoBonusPlatingPower && changed.Owner == ((PowerModel)power).Owner))
			{
				BlutzShow(power);
			}
			return Done;
		}

		public static string BlutzWaveBig(PowerModel power)
		{
			return FirstImage(VegetaBasics.BigPowerImagePath("vegeta_blutz_wave_energy_power.png"), VegetaBasics.BigPowerImagePath("vegeta_blutz_wave_energy_power.png"), StrengthBig());
		}

		public static string BlutzWavePacked(PowerModel power)
		{
			return FirstImage(VegetaBasics.PowerImagePath("vegeta_blutz_wave_energy_power.png"), VegetaBasics.PowerImagePath("vegeta_blutz_wave_energy_power.png"), StrengthPacked());
		}

		private static string PotionFile(VegetaPotion potion, string suffix)
		{
			return VegetaBasics.PotionImagePath(BaseLib.Extensions.StringExtensions.RemovePrefix(((AbstractModel)potion).Id.Entry).ToLowerInvariant() + suffix);
		}

		public static string PotionImage(VegetaPotion potion)
		{
			return FirstImage(PotionFile(potion, ".png"), null, VegetaPotion.FallbackImage);
		}

		public static string PotionOutline(VegetaPotion potion)
		{
			return FirstImage(PotionFile(potion, "_outline.png"), null, VegetaPotion.FallbackOutline);
		}

		public static bool CoopPlayable(VegetaCoopColorlessCard card, bool usual)
		{
			if (usual)
			{
				return VegetaBasics.HasTeammate((CardModel)(object)card);
			}
			return false;
		}

		public static bool HasEgo(CardModel card)
		{
			IReadOnlySet<CardKeyword> readOnlySet = ((card == null) ? null : card.Keywords);
			if (readOnlySet == null)
			{
				return false;
			}
			return readOnlySet.Contains(VegetaEgoKeyword.Ego);
		}

		public static Action FaceHandler(NCard card)
		{
			Action value;
			if (!VegetaEgoCardFaceHook.Handlers.TryGetValue(card, out value))
			{
				NCard face = card;
				value = delegate
				{
					VegetaPatchCode.RedrawCard(face);
				};
				VegetaEgoCardFaceHook.Handlers.Add(card, value);
			}
			return value;
		}

		public static void AbandonCancelled(NAbandonRunConfirmPopup __instance)
		{
			try
			{
				VegetaStaticModelVisibility.ShowAllActiveModels(SceneRoot((Node)(object)__instance));
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaSmallCode");
			}
		}

		public static void AbandonOpened(NAbandonRunConfirmPopup __instance)
		{
			try
			{
				VegetaStaticModelVisibility.HideAll(SceneRoot((Node)(object)__instance));
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaSmallCode");
			}
		}

		public static void RewardsClosed(NRewardsScreen __instance)
		{
			try
			{
				VegetaStaticModelVisibility.ShowRoomModelsOnly(SceneRoot((Node)(object)__instance));
			}
			catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaSmallCode");
			}
		}

		public static void RewardsOpened(NRewardsScreen __instance)
		{
			try
			{
				VegetaStaticModelVisibility.HideRoomModelsOnly(SceneRoot((Node)(object)__instance));
			}
			catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaSmallCode");
			}
		}

		public static void CardRewardClosed(NCardRewardSelectionScreen __instance)
		{
			try
			{
				Node root = SceneRoot((Node)(object)__instance);
				VegetaStaticModelVisibility.RestoreVegetaCreatureLayers(root);
				VegetaStaticModelVisibility.ShowRoomModelsOnly(root);
			}
			catch (Exception __caught5) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught5, "VegetaSmallCode");
			}
		}

		public static void CardRewardOpened(NCardRewardSelectionScreen __instance)
		{
			try
			{
				VegetaStaticModelVisibility.HideRoomModelsOnly(SceneRoot((Node)(object)__instance));
				VegetaStaticModelVisibility.NormalizeRaisedVegetaCreatureLayers(SceneRoot((Node)(object)__instance));
			}
			catch (Exception __caught6) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught6, "VegetaSmallCode");
			}
		}

		public static void CardPickOpening()
		{
			Node val = MainRoot();
			if (val != null)
			{
				VegetaStaticModelVisibility.HideAll(val);
			}
		}

		public static void CardPickDone()
		{
			Node val = MainRoot();
			if (val != null)
			{
				VegetaStaticModelVisibility.ShowAllActiveModels(val);
			}
		}

		public static void GameOverShown(NGameOverScreen __instance)
		{
			try
			{
				Node val = SceneRoot((Node)(object)__instance);
				if (val != null)
				{
					VegetaStaticModelVisibility.PrepareGameOverVisuals(val, (Node)(object)__instance);
				}
			}
			catch (Exception __caught7) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught7, "VegetaSmallCode");
			}
		}

		public static void PlayerStateIcon(NMultiplayerPlayerState __instance)
		{
			try
			{
				VegetaCoopPortraitReadyHook.ApplyPresentation(__instance);
			}
			catch (Exception __caught8) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught8, "VegetaSmallCode");
			}
		}

		public static void CreatureLook(NCreature __instance)
		{
			if (__instance != null && __instance.Entity != null)
			{
				VegetaFormVisuals.Refresh(__instance.Entity);
			}
		}

		public static bool DetailsSafe(CharacterModel __instance, LocString str)
		{
			if (__instance != null)
			{
				return !LocString.IsNullOrWhitespace(str);
			}
			return false;
		}

		public static void TomeBeforeObtained(DustyTome __instance)
		{
			Player owner = ((RelicModel)__instance).Owner;
			if (owner != null && IsVegeta(owner))
			{
				__instance.AncientCard = ((AbstractModel)ModelDb.Card<VegetaFatherSonGalickGun>()).Id;
			}
		}

		public static void TomeAncientCard(DustyTome __instance, Player player)
		{
			if (IsVegeta(player))
			{
				__instance.AncientCard = ((AbstractModel)ModelDb.Card<VegetaFatherSonGalickGun>()).Id;
			}
		}

		public static void SfxFallback(ref string streamName)
		{
			if (!(streamName != "blunt_attack.mp3") && VegetaSfxGate.VegetaInCombat())
			{
				streamName = "heavy_attack.mp3";
				if (!VegetaDebugSoundHook._hasLoggedFallback)
				{
					VegetaDebugSoundHook._hasLoggedFallback = true;
					GD.Print("[Vegeta] in his fights the blunt attack sound plays as the heavy attack sound (blunt_attack.mp3 -> heavy_attack.mp3)");
				}
			}
		}

		public static bool OwnTexture(Texture2D texture)
		{
			if (texture == null)
			{
				return false;
			}
			string text = ((Resource)texture).ResourcePath ?? string.Empty;
			return text.IndexOf("res://Vegeta/", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		public static void ClampRect(Node owner, string nodePath, float maxScale)
		{
			TextureRect nodeOrNull = owner.GetNodeOrNull<TextureRect>((NodePath)(nodePath));
			if (nodeOrNull != null && OwnTexture(nodeOrNull.Texture) && ((Control)nodeOrNull).Scale.X > maxScale)
			{
				((Control)nodeOrNull).Scale = Vector2.One * maxScale;
			}
		}

		public static void PowerFlashReady(NPowerFlashVfx __instance)
		{
			Sprite2D nodeOrNull = ((Node)__instance).GetNodeOrNull<Sprite2D>((NodePath)("Sprite2D"));
			if (nodeOrNull != null && OwnTexture(nodeOrNull.Texture) && ((Node2D)nodeOrNull).Scale.X > 0.3f)
			{
				((Node2D)nodeOrNull).Scale = Vector2.One * 0.3f;
			}
		}

		public static void RelicFlashReady(NRelicFlashVfx __instance)
		{
			string[] array = new string[3] { "Image1", "Image2", "Image3" };
			foreach (string nodePath in array)
			{
				ClampRect((Node)(object)__instance, nodePath, 0.55f);
			}
		}

		public static void Sfx(string name, float volumeDb)
		{
			try
			{
				AudioStream val = VegetaAudio.Load(name);
				if (val != null)
				{
					VegetaAudio.Spawn(val, volumeDb);
				}
			}
			catch (Exception __caught9) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught9, "VegetaSmallCode");
			}
		}

		public static void Voice(string name, float volumeDb)
		{
			try
			{
				AudioStreamPlayer voicePlayer = VegetaAudio._voicePlayer;
				if (voicePlayer == null || !GodotObject.IsInstanceValid((GodotObject)(object)voicePlayer) || !voicePlayer.Playing)
				{
					AudioStream val = VegetaAudio.Load(name);
					if (val != null)
					{
						VegetaAudio._voicePlayer = VegetaAudio.Spawn(val, volumeDb);
					}
				}
			}
			catch (Exception __caught10) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught10, "VegetaSmallCode");
			}
		}
	}
}
