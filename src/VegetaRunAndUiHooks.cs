using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Events;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Patches
{
	public static class VegetaRunAndUiHooks
	{

		private static readonly StringName MapHidMeta;

		private static readonly List<ulong> s_hiddenArena;

		private static readonly string[] StarNodes;

		private static readonly string[] VegetaStars;

		private static readonly StringName OriginalMeta;

		private static readonly Dictionary<string, Texture2D> s_textures;

		private static readonly StringName StarScaledMeta;

		private static readonly StringName StarCheckedMeta;

		private static readonly StringName AutoFreeMeta;

		private static readonly Dictionary<float, NoiseTexture2D> s_ripples;

		public static Task Str(Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent)
		{
			if (FromTheDead(target, amount))
			{
				return Task.CompletedTask;
			}
			if (OwnStatBack(target, amount, applier))
			{
				return Lower(true, null, target, amount, cardSource, silent);
			}
			return VegetaPowerCmd.Apply<StrengthPower>(target, amount, applier, cardSource, silent);
		}

		public static Task StrCtx(PlayerChoiceContext ctx, Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent)
		{
			if (FromTheDead(target, amount))
			{
				return Task.CompletedTask;
			}
			if (OwnStatBack(target, amount, applier))
			{
				return Lower(true, ctx, target, amount, cardSource, silent);
			}
			return VegetaPowerCmd.Apply<StrengthPower>(ctx, target, amount, applier, cardSource, silent);
		}

		public static Task Dex(Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent)
		{
			if (FromTheDead(target, amount))
			{
				return Task.CompletedTask;
			}
			if (OwnStatBack(target, amount, applier))
			{
				return Lower(false, null, target, amount, cardSource, silent);
			}
			return VegetaPowerCmd.Apply<DexterityPower>(target, amount, applier, cardSource, silent);
		}

		public static Task DexCtx(PlayerChoiceContext ctx, Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent)
		{
			if (FromTheDead(target, amount))
			{
				return Task.CompletedTask;
			}
			if (OwnStatBack(target, amount, applier))
			{
				return Lower(false, ctx, target, amount, cardSource, silent);
			}
			return VegetaPowerCmd.Apply<DexterityPower>(ctx, target, amount, applier, cardSource, silent);
		}

		private static bool FromTheDead(Creature target, decimal amount)
		{
			return amount < 0m && target != null && target.IsDead;
		}

		private static bool OwnStatBack(Creature target, decimal amount, Creature applier)
		{
			if (amount < 0m && target != null && target.IsPlayer)
			{
				return object.ReferenceEquals(target, applier);
			}
			return false;
		}

		public static async Task Lower(bool strength, PlayerChoiceContext ctx, Creature target, decimal amount, CardModel cardSource, bool silent)
		{
			if (target == null || amount == 0m || CombatManager.Instance == null || CombatManager.Instance.IsEnding || !target.CanReceivePowers)
			{
				return;
			}
			ICombatState fight = target.CombatState;
			if (fight == null)
			{
				return;
			}
			if (ctx == null)
			{
				ctx = (PlayerChoiceContext)new ThrowingPlayerChoiceContext();
			}
			PowerModel power = (PowerModel)(strength ? ((object)target.GetPower<StrengthPower>()) : ((object)target.GetPower<DexterityPower>()));
			if (power != null)
			{
				await Hook.BeforePowerAmountChanged(fight, power, amount, target, target, cardSource);
				power.SetAmount(power.Amount + (int)amount, silent);
				await Hook.AfterPowerAmountChanged(fight, ctx, power, amount, target, cardSource);
				if (power.ShouldRemoveDueToAmount())
				{
					await PowerCmd.Remove(power);
				}
			}
			else
			{
				PowerModel fresh = ((PowerModel)(strength ? ((object)ModelDb.Power<StrengthPower>()) : ((object)ModelDb.Power<DexterityPower>()))).ToMutable(0);
				fresh.Applier = target;
				await Hook.BeforePowerAmountChanged(fight, fresh, amount, target, target, cardSource);
				fresh.ApplyInternal(target, amount, silent);
				await fresh.AfterApplied(target, cardSource);
				await Hook.AfterPowerAmountChanged(fight, ctx, fresh, amount, target, cardSource);
			}
		}

		public static async Task FinishFullPowerMove(CellBoss self)
		{
			if (self.Phase != 2 || self.FullPowerStrengthRemaining <= 0)
			{
				return;
			}
			self.FullPowerStrengthRemaining--;
			Creature boss = ((MonsterModel)self).Creature;
			await Lower(true, null, boss, -1m, null, false);
			PowerModel surge = (PowerModel)(object)boss.GetPower<CellFullPowerSurgePower>();
			if (surge != null)
			{
				surge.SetAmount(self.FullPowerStrengthRemaining, false);
				if (surge.ShouldRemoveDueToAmount())
				{
					await PowerCmd.Remove(surge);
				}
			}
		}

		public static bool CellGate(AbstractRoom room, RunManager run, ref Task result)
		{
			try
			{
				EventRoom val = (EventRoom)(object)((room is EventRoom) ? room : null);
				if (val != null && val.CanonicalEvent is TheArchitect)
				{
					RunState val2 = CurrentRun();
					if (val2 != null)
					{
						if (InCellGames(val2))
						{
							val2.AddVisitedEvent((EventModel)(object)ModelDb.Event<CellGames>());
						}
						else if (CellBeaten(val2))
						{
							GD.Print("[Vegeta] CellGate: Cell already beaten this run -> SKIP");
							return true;
						}
					}
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] CellGate check failed: " + ex.Message);
			}
			return VegetaFriezaChain.CellGate(room, run, ref result);
		}

		public static bool FriezaGatePrefix(ref bool __result)
		{
			RunState val = CurrentRun();
			if (val != null && (InCellGames(val) || CellBeaten(val)))
			{
				GD.Print("[Vegeta] Frieza gate skipped: Frieza and Cell already fought.");
				__result = true;
				return false;
			}
			return true;
		}

		private static bool InCellGames(RunState state)
		{
			AbstractRoom currentRoom = state.CurrentRoom;
			EventRoom val = (EventRoom)(object)((currentRoom is EventRoom) ? currentRoom : null);
			if (val != null)
			{
				return val.CanonicalEvent is CellGames;
			}
			return false;
		}

		private static bool CellBeaten(RunState state)
		{
			if (state.VisitedEventIds != null)
			{
				return state.VisitedEventIds.Contains(((AbstractModel)ModelDb.Event<CellGames>()).Id);
			}
			return false;
		}

		public static bool ArchitectIsVegeta(TheArchitect architect)
		{
			Player val = ((architect == null) ? null : ((EventModel)architect).Owner);
			if (val != null)
			{
				return VegetaPatchCode.IsVegeta(val);
			}
			return false;
		}

		public static void ArchitectDialogue(AncientDialogueSet __result)
		{
			try
			{
				Dictionary<string, IReadOnlyList<AncientDialogue>> dictionary = ((__result == null) ? null : __result.CharacterDialogues);
				if (dictionary == null)
				{
					return;
				}
				string entry = ((AbstractModel)ModelDb.Character<VegetaMod.VegetaCode.Characters.Vegeta>()).Id.Entry;
				if (dictionary.ContainsKey(entry))
				{
					return;
				}
				int i;
				for (i = 0; i < 20; i++)
				{
					if (!LocString.Exists("ancients", "THE_ARCHITECT.talk." + entry + ".0-" + i + "r.ancient") && !LocString.Exists("ancients", "THE_ARCHITECT.talk." + entry + ".0-" + i + "r.char"))
					{
						break;
					}
				}
				if (i != 0)
				{
					string[] array = new string[i];
					for (int j = 0; j < array.Length; j++)
					{
						array[j] = "";
					}
					AncientDialogue val = new AncientDialogue(array) { EndAttackers = ArchitectAttackers.Both };
					dictionary[entry] = (IReadOnlyList<AncientDialogue>)(object)new AncientDialogue[1] { val };
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Architect dialogue not added: " + ex.Message);
			}
		}

		internal static bool s_arenaMade;   // set by CellBossEncounter, whose background holds the arena

		public static void MapOpened()
		{
			NRun instance = NRun.Instance;
			if (instance == null)
			{
				return;
			}
			NEventRoom eventRoom = instance.EventRoom;
			if (eventRoom != null && ((CanvasItem)eventRoom).Visible && (VegetaInRun() || OurEventShowing()))
			{
				((CanvasItem)eventRoom).Visible = false;
				((GodotObject)eventRoom).SetMeta(MapHidMeta, (Variant)(true));
			}
			try
			{
				if (!s_arenaMade) { return; }
				List<CanvasItem> list = new List<CanvasItem>();
				FindArena((Node)(object)instance, list);
				s_arenaMade = list.Count > 0;
				foreach (CanvasItem item in list)
				{
					if (item.Visible)
					{
						item.Visible = false;
						((GodotObject)item).SetMeta(MapHidMeta, (Variant)(true));
						s_hiddenArena.Add(((GodotObject)item).GetInstanceId());
					}
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaRunAndUiHooks");
			}
		}

		public static void MapClosed()
		{
			NEventRoom val = ((NRun.Instance == null) ? null : NRun.Instance.EventRoom);
			if (val != null && ((GodotObject)val).HasMeta(MapHidMeta))
			{
				((GodotObject)val).RemoveMeta(MapHidMeta);
				((CanvasItem)val).Visible = true;
			}
			foreach (ulong item in s_hiddenArena)
			{
				GodotObject obj = GodotObject.InstanceFromId(item);
				CanvasItem val2 = (CanvasItem)(object)((obj is CanvasItem) ? obj : null);
				if (val2 != null && GodotObject.IsInstanceValid((GodotObject)(object)val2) && ((GodotObject)val2).HasMeta(MapHidMeta))
				{
					((GodotObject)val2).RemoveMeta(MapHidMeta);
					val2.Visible = true;
				}
			}
			s_hiddenArena.Clear();
		}

		private static void FindArena(Node node, List<CanvasItem> found)
		{
			TextureRect val = (TextureRect)(object)((node is TextureRect) ? node : null);
			if (val != null && val.Texture != null && (((Resource)val.Texture).ResourcePath ?? "").IndexOf("cell_games_arena_bg", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				found.Add((CanvasItem)(object)val);
				return;
			}
			foreach (Node child in node.GetChildren(false))
			{
				FindArena(child, found);
			}
		}

		private static bool OurEventShowing()
		{
			RunState val = CurrentRun();
			object obj;
			if (val != null)
			{
				AbstractRoom currentRoom = val.CurrentRoom;
				obj = ((currentRoom is EventRoom) ? currentRoom : null);
			}
			else
			{
				obj = null;
			}
			EventRoom val2 = (EventRoom)obj;
			object obj2 = ((val2 == null) ? null : val2.CanonicalEvent);
			if (obj2 != null)
			{
				return (obj2.GetType().Namespace ?? "").StartsWith("VegetaMod", StringComparison.Ordinal);
			}
			return false;
		}

		private static bool VegetaInRun()
		{
			RunState val = CurrentRun();
			if (val == null)
			{
				return false;
			}
			foreach (Player player in val.Players)
			{
				if (player != null && player.Character is VegetaMod.VegetaCode.Characters.Vegeta)
				{
					return true;
				}
			}
			return false;
		}

		public static void CardIcons(NCard card)
		{
			try
			{
				CardModel model = card.Model;
				string text = ((model != null && model.Pool != null && ((AbstractModel)model.Pool).Id != (ModelId)null) ? ((AbstractModel)model.Pool).Id.Entry : null);
				bool flag = !string.IsNullOrWhiteSpace(text) && text.IndexOf("VEGETAMOD-", StringComparison.OrdinalIgnoreCase) >= 0;
				if (flag)
				{
					SetIcon((Node)(object)card, "%EnergyIcon", "res://images/packed/sprite_fonts/vegeta_energy_icon.png");
					VegetaMod.VegetaCode.Presentation.VegetaOrbFx.Card((Node)(object)card);
				}
				else
				{
					VegetaMod.VegetaCode.Presentation.VegetaOrbFx.Hide((Node)(object)card, "%EnergyIcon");
					VegetaMod.VegetaCode.Presentation.VegetaOrbFx.Hide((Node)(object)card, "%StarIcon");
				}
				for (int i = 0; i < StarNodes.Length; i++)
				{
					TextureRect nodeOrNull = ((Node)card).GetNodeOrNull<TextureRect>((NodePath)(StarNodes[i]));
					if (nodeOrNull == null)
					{
						continue;
					}
					if (flag)
					{
						if (!((GodotObject)nodeOrNull).HasMeta(OriginalMeta))
						{
							((GodotObject)nodeOrNull).SetMeta(OriginalMeta, (Variant)((GodotObject)(object)nodeOrNull.Texture));
						}
						Texture2D val = Tex(VegetaStars[i]);
						if (val != null)
						{
							nodeOrNull.Texture = val;
						}
					}
					else if (((GodotObject)nodeOrNull).HasMeta(OriginalMeta))
					{
						Variant meta = ((GodotObject)nodeOrNull).GetMeta(OriginalMeta, default(Variant));
						nodeOrNull.Texture = meta.As<Texture2D>();
						((GodotObject)nodeOrNull).RemoveMeta(OriginalMeta);
					}
				}
				if (flag && VegetaMod.VegetaCode.Presentation.VegetaOrbFx.Show((Node)(object)card, "%StarIcon", "card_ki"))
				{
					SetIcon((Node)(object)card, "%StarIcon/RotationLayers/Layer1", "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_2.png");
					SetIcon((Node)(object)card, "%StarIcon/RotationLayers/Layer2", "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_2.png");
				}
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaRunAndUiHooks");
			}
		}

		private static void SetIcon(Node root, string nodePath, string path)
		{
			TextureRect nodeOrNull = root.GetNodeOrNull<TextureRect>((NodePath)(nodePath));
			Texture2D val = Tex(path);
			if (nodeOrNull != null && val != null)
			{
				nodeOrNull.Texture = val;
			}
		}

		private static Texture2D Tex(string path)
		{
			Texture2D value;
			if (s_textures.TryGetValue(path, out value) && value != null && GodotObject.IsInstanceValid((GodotObject)(object)value))
			{
				return value;
			}
			value = (ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, (string)null, (ResourceLoader.CacheMode)1) : null);
			if (value != null)
			{
				s_textures[path] = value;
			}
			return value;
		}

		public static void StarCounterFrame(NStarCounter counter)
		{
			try
			{
				if (((GodotObject)counter).HasMeta(StarScaledMeta) || ((GodotObject)counter).HasMeta(StarCheckedMeta))
				{
					return;
				}
				Player value = VegetaGameInternals.Get<Player>(VegetaGameInternals.StarCounterPlayer, counter);
				if (value != null)
				{
					((GodotObject)counter).SetMeta(StarCheckedMeta, (Variant)(true));
					if (VegetaPatchCode.IsVegeta(value))
					{
						VegetaPatchCode.KiStar(counter);
					}
				}
			}
			catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaRunAndUiHooks");
			}
		}

		public static Node2D HolderAtChest(string name, Creature enemy)
		{
			Node2D holder = new Node2D();
			((Node)holder).Name = (StringName)(name);
			((CanvasItem)holder).ZIndex = 31;
			Vector2 chest;
			if (VegetaFxKit.ChestOf(enemy, out chest))
			{
				((Node)holder).TreeEntered += delegate
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)holder))
					{
						holder.GlobalPosition = chest;
					}
				};
			}
			AutoFree(holder);
			return holder;
		}

		public static void AutoFree(Node2D holder)
		{
			if (holder == null)
			{
				return;
			}
			((Node)holder).TreeEntered += delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)holder) && !((GodotObject)holder).HasMeta(AutoFreeMeta))
				{
					((GodotObject)holder).SetMeta(AutoFreeMeta, (Variant)(true));
					SceneTree tree = ((Node)holder).GetTree();
					if (tree != null)
					{
						tree.CreateTimer(4.0, false, false, false).Timeout += delegate
						{
							if (GodotObject.IsInstanceValid((GodotObject)(object)holder))
							{
								((Node)holder).QueueFree();
							}
						};
					}
				}
			};
		}

		public static NoiseTexture2D Ripples(float frequency)
		{
			NoiseTexture2D value;
			if (s_ripples.TryGetValue(frequency, out value) && value != null && GodotObject.IsInstanceValid((GodotObject)(object)value))
			{
				return value;
			}
			FastNoiseLite val = new FastNoiseLite();
			val.NoiseType = (FastNoiseLite.NoiseTypeEnum)1;
			val.Frequency = frequency;
			val.FractalOctaves = 3;
			value = new NoiseTexture2D();
			value.Width = 256;
			value.Height = 256;
			value.Seamless = true;
			value.Noise = (Noise)(object)val;
			s_ripples[frequency] = value;
			return value;
		}

		public static void WarmBeam()
		{
			try
			{
				Ripples(0.014f);
			}
			catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaRunAndUiHooks");
			}
		}

		public static bool HitByMyAttackThisTurn(CardModel card, Creature target)
		{
			return VegetaSkillDoubling.HitByMyAttackThisTurn(card, target);
		}

		public static Task CapsuleRoom(RelicModel relic, AbstractRoom room)
		{
			if (room is RestSiteRoom)
			{
				VegetaRadarCapsuleAndEvents.SetCapsuleCharged(relic, true);
			}
			if (VegetaRadarCapsuleAndEvents.CapsuleCharged(relic))
			{
				relic.Status = (RelicStatus)1;
			}
			return Task.CompletedTask;
		}

		public static async Task RadarCombatEnd(RelicModel relic, CombatRoom room)
		{
			Player owner = relic.Owner;
			if (owner == null)
			{
				return;
			}
			int n = VegetaRadarCapsuleAndEvents.RadarCombats(relic);
			if (n >= 7)
			{
				return;
			}
			n++;
			VegetaRadarCapsuleAndEvents.SetRadarCombats(relic, n);
			VegetaRelic own = relic as VegetaRelic;
			if (own != null) { own.RedrawAmount(); }
			if (n < 7)
			{
				return;
			}
			relic.Flash();
			CardModel card = ((ICardScope)owner.RunState).CreateCard((CardModel)(object)ModelDb.Card<VegetaDragonBallWishImmortality>(), owner);
			CardPileAddResult added = await CardPileCmd.Add(card, owner.Deck, (CardPilePosition)1, (AbstractModel)(object)relic, false);
			if (added.success)
			{
				CardModel val = added.cardAdded ?? card;
				if (val.IsUpgradable)
				{
					CardCmd.Upgrade(val, (CardPreviewStyle)0);
				}
				owner.Deck.InvokeCardAddFinished();
			}
		}

		public static RunState CurrentRun()
		{
			return CurrentRun(RunManager.Instance);
		}

		public static RunState CurrentRun(RunManager run)
		{
			return (run == null) ? null : run.DebugOnlyGetState();
		}

		public static CombatState CurrentCombat()
		{
			CombatManager fight = CombatManager.Instance;
			return (fight == null) ? null : fight.DebugOnlyGetState();
		}

		public static void PatchEach(Harmony harmony, Assembly assembly)
		{
			Type[] typesFromAssembly = AccessTools.GetTypesFromAssembly(assembly);
			foreach (Type type in typesFromAssembly)
			{
				if (GeneralExtensions.HasHarmonyAttribute(type))
				{
					try
					{
						harmony.CreateClassProcessor(type).Patch();
					}
					catch (Exception ex)
					{
						GD.PrintErr("[Vegeta] patch skipped: " + type.FullName + ": " + ex.Message);
					}
				}
			}
		}

		static VegetaRunAndUiHooks()
		{
			MapHidMeta = (StringName)("vegeta_map_hid");
			s_hiddenArena = new List<ulong>();
			StarNodes = new string[3] { "%StarIcon", "%StarIcon/RotationLayers/Layer1", "%StarIcon/RotationLayers/Layer2" };
			VegetaStars = new string[3] { "res://images/ui/combat/vegeta_energy_star.png", "res://images/ui/combat/vegeta_energy_star_layer_2.png", "res://images/ui/combat/vegeta_energy_star_layer_3.png" };
			OriginalMeta = (StringName)("vegeta_original_texture");
			s_textures = new Dictionary<string, Texture2D>();
			StarScaledMeta = (StringName)("vegeta_star_scaled");
			StarCheckedMeta = (StringName)("vegeta_star_checked");
			AutoFreeMeta = (StringName)("vegeta_auto_free");
			s_ripples = new Dictionary<float, NoiseTexture2D>();
		}
	}
}
