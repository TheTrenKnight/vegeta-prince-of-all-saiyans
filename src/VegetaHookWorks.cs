using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Exceptions;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Events;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Compatibility;

namespace VegetaMod.VegetaCode.Patches
{
	public static class VegetaHookWorks
	{
		private sealed class FaceRedraw
		{
			public NCard Card;

			public void Run()
			{
				try
				{
					if (CanRedraw(Card))
					{
						Card.UpdateVisuals(Card.DisplayingPile, (CardPreviewMode)1);
					}
				}
				catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaHookWorks");
					Warn("Ego face refresh failed: " + ex.Message);
				}
			}
		}

		private const string ModId = "Vegeta";

		private static readonly string OriginalTextureKey;

		private static readonly Vector2 ShopPlace;

		private static readonly Vector2 ShopScale;

		private static readonly Vector2 RestPlace;

		private static readonly Vector2 RestScale;

		private static readonly string[] OverlayHookPairs;

		private static void Say(string text)
		{
			GD.Print("[Vegeta] " + text);
		}

		private static void Warn(string text)
		{
			GD.PrintErr("[Vegeta] " + text);
		}

		private static bool Mentions(string text, string part)
		{
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
			}
			return false;
		}

		private static Texture2D LoadArt(string path)
		{
			if (string.IsNullOrWhiteSpace(path) || !ResourceLoader.Exists(path, ""))
			{
				return null;
			}
			return ResourceLoader.Load<Texture2D>(path, (string)null, (ResourceLoader.CacheMode)1);
		}

		private static void UpgradeNow(CardModel card)
		{
			VegetaBetaCompat.UpgradeInternal(card);
			card.FinalizeUpgradeInternal();
		}

		private static List<CardModel> CardsNow(Player player)
		{
			return new List<CardModel>(player.PlayerCombatState.AllCards);
		}

		public static void SetTexture(Node root, string nodePath, string path)
		{
			TextureRect val = TextureSlot(root, nodePath, path);
			if (val != null)
			{
				Texture2D val2 = LoadArt(path);
				if (val2 != null)
				{
					val.Texture = val2;
				}
			}
		}

		private static TextureRect TextureSlot(Node root, string nodePath, string path)
		{
			if (root == null)
			{
				return null;
			}
			if (!ResourceLoader.Exists(path, ""))
			{
				return null;
			}
			return root.GetNodeOrNull<TextureRect>((NodePath)(nodePath));
		}

		public static void RestoreTexture(TextureRect r, Texture2D fallback)
		{
			if (r != null)
			{
				Texture2D val = RememberedTexture((GodotObject)(object)r) ?? fallback;
				if (val != null)
				{
					r.Texture = val;
				}
				DropRemembered((GodotObject)(object)r);
			}
		}

		private static Texture2D RememberedTexture(GodotObject holder)
		{
			if (!holder.HasMeta((StringName)(OriginalTextureKey)))
			{
				return null;
			}
			Variant meta = holder.GetMeta((StringName)(OriginalTextureKey), default(Variant));
			GodotObject obj = meta.AsGodotObject();
			return (Texture2D)(object)((obj is Texture2D) ? obj : null);
		}

		private static void DropRemembered(GodotObject holder)
		{
			if (holder.HasMeta((StringName)(OriginalTextureKey)))
			{
				holder.RemoveMeta((StringName)(OriginalTextureKey));
			}
		}

		public static void ApplyOverlayPatches(Harmony harmony)
		{
			Type[] array = new Type[2]
			{
				typeof(NRewardsScreen),
				typeof(NCardRewardSelectionScreen)
			};
			Type[] array2 = new Type[2]
			{
				typeof(VegetaRewardScreenClosedHook),
				typeof(VegetaCardRewardClosedHook)
			};
			for (int i = 0; i < array.Length; i++)
			{
				for (int j = 0; j < OverlayHookPairs.Length; j += 2)
				{
					ApplyOverlayPatch(harmony, array[i], OverlayHookPairs[j], array2[i], OverlayHookPairs[j + 1]);
				}
			}
		}

		public static void ApplyOverlayPatch(Harmony harmony, Type target, string targetName, Type patch, string patchName)
		{
			try
			{
				if (!PatchWhenBothFound(harmony, AccessTools.Method(target, targetName, (Type[])null, (Type[])null), AccessTools.Method(patch, patchName, (Type[])null, (Type[])null)))
				{
					Say("Skipped optional static-model overlay patch: " + Label(target, targetName));
				}
			}
			catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaHookWorks");
				Warn("Optional static-model overlay patch failed for " + Label(target, targetName) + ": " + ex.Message);
			}
		}

		private static bool PatchWhenBothFound(Harmony harmony, MethodInfo original, MethodInfo hook)
		{
			if (original == null || hook == null)
			{
				return false;
			}
			harmony.Patch((MethodBase)original, (HarmonyMethod)null, new HarmonyMethod(hook), (HarmonyMethod)null, (HarmonyMethod)null);
			return true;
		}

		private static string Label(Type type, string member)
		{
			return type.Name + "." + member;
		}

		public static Sprite2D RoomPicture(Node holder, Vector2 spot, Vector2 size, string preferred)
		{
			Sprite2D val = holder.GetNodeOrNull<Sprite2D>((NodePath)("VegetaStaticModel")) ?? NewRoomPicture(holder, spot, size);
			Place((Node2D)(object)val, spot, size);
			string path = (ResourceLoader.Exists(preferred, "") ? preferred : "res://Vegeta/Images/Charui/vegeta_combat_model.png");
			Texture2D val2 = LoadArt(path);
			if (val2 != null)
			{
				val.Texture = val2;
			}
			return val;
		}

		private static Sprite2D NewRoomPicture(Node holder, Vector2 spot, Vector2 size)
		{
			Sprite2D val = new Sprite2D();
			((Node)val).Name = (StringName)("VegetaStaticModel");
			Place((Node2D)(object)val, spot, size);
			holder.AddChild((Node)(object)val, false, (Node.InternalMode)0);
			return val;
		}

		private static void Place(Node2D node, Vector2 spot, Vector2 size)
		{
			node.Position = spot;
			node.Scale = size;
		}

		public static void ShopRoom(NMerchantRoom room)
		{
			try
			{
				IList list = ShopPeople(room);
				IReadOnlyList<NMerchantCharacter> playerVisuals = room.PlayerVisuals;
				if (list != null && playerVisuals != null)
				{
					ShopPictures(list, playerVisuals);
				}
			}
			catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaHookWorks");
			}
		}

		private static IList ShopPeople(NMerchantRoom room)
		{
			return VegetaGameInternals.Get<IList>(VegetaGameInternals.MerchantRoomPlayers, room);
		}

		private static void ShopPictures(IList people, IReadOnlyList<NMerchantCharacter> bodies)
		{
			for (int i = 0; i < Math.Min(people.Count, bodies.Count); i++)
			{
				ShopPictureFor(people[i], bodies, i);
			}
		}

		private static void ShopPictureFor(object person, IReadOnlyList<NMerchantCharacter> bodies, int slot)
		{
			if (VegetaPatchCode.IsVegeta((Player)((person is Player) ? person : null)))
			{
				VegetaPatchCode.HideSpine((Node)(object)bodies[slot]);
				Sprite2D staticModel = RoomPicture((Node)(object)bodies[slot], ShopPlace, ShopScale, "res://Vegeta/Images/Charui/vegeta_merchant_model.png");
				VegetaCombatPresentation.StartIdleBreathing(staticModel, ShopPlace, ShopScale, 1.006f, 0.8f, 1.8f);
			}
		}

		public static void RestRoom(NRestSiteRoom room)
		{
			try
			{
				foreach (NRestSiteCharacter character in room.Characters)
				{
					RestPictureFor(character);
				}
			}
			catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaHookWorks");
			}
		}

		private static void RestPictureFor(NRestSiteCharacter who)
		{
			if (who != null && VegetaPatchCode.IsVegeta(who.Player))
			{
				VegetaPatchCode.HideSpine((Node)(object)who);
				Control val = RestHolderOf(who);
				if (val != null)
				{
					Sprite2D val2 = RoomPicture((Node)(object)val, RestPlace, RestScale, "res://Vegeta/Images/Charui/vegeta_rest_site_model.png");
					((CanvasItem)val2).ZIndex = 0;
					((CanvasItem)val2).TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;   // his smooth campfire picture is shown at about a quarter of its size
				}
			}
		}

		private static Control RestHolderOf(NRestSiteCharacter who)
		{
			if (who != null)
			{
				return ((Node)who).GetNodeOrNull<Control>((NodePath)("ControlRoot"));
			}
			return null;
		}

		public static void RestPictureVisible(NRestSiteRoom room, bool visible)
		{
			try
			{
				foreach (NRestSiteCharacter character in room.Characters)
				{
					SetShown(PictureAtRest(character), visible);
				}
			}
			catch (Exception __caught5) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught5, "VegetaHookWorks");
			}
		}

		private static CanvasItem PictureAtRest(NRestSiteCharacter who)
		{
			Control val = RestHolderOf(who);
			if (val != null)
			{
				return ((Node)val).GetNodeOrNull<CanvasItem>((NodePath)("VegetaStaticModel"));
			}
			return null;
		}

		private static void SetShown(CanvasItem item, bool visible)
		{
			if (item != null)
			{
				item.Visible = visible;
			}
		}

		public static bool AnyVegetaSign(Player p)
		{
			CharacterModel val = ((p != null) ? p.Character : null);
			if (VegetaPatchCode.IsVegeta(p))
			{
				return true;
			}
			if (val == null)
			{
				return false;
			}
			if (TypeIsOurs(val))
			{
				return true;
			}
			if (val.CardPool != null)
			{
				return TypeIsOurs(val.CardPool);
			}
			return false;
		}

		private static bool TypeIsOurs(object thing)
		{
			return Mentions(thing.GetType().FullName, "VegetaMod.");
		}

		public static MethodBase PortraitHookTarget()
		{
			return AccessTools.Method(typeof(MegaCrit.sts2.Core.Nodes.TopBar.NTopBarPortrait), nameof(MegaCrit.sts2.Core.Nodes.TopBar.NTopBarPortrait.Initialize), new Type[1] { typeof(Player) }, (Type[])null);
		}

		public static void PortraitChildrenBefore(Node portrait, out HashSet<ulong> before)
		{
			before = new HashSet<ulong>();
			NoteChildIds(portrait, before);
		}

		private static void NoteChildIds(Node parent, HashSet<ulong> into)
		{
			foreach (Node child in parent.GetChildren(false))
			{
				into.Add(((GodotObject)child).GetInstanceId());
			}
		}

		private static bool CanRedraw(NCard card)
		{
			if (GodotObject.IsInstanceValid((GodotObject)(object)card) && card.Model != null)
			{
				return ((Node)card).IsNodeReady();
			}
			return false;
		}

		public static void QueueCardRedraw(NCard card)
		{
			FaceRedraw faceRedraw = new FaceRedraw();
			faceRedraw.Card = card;
			Callable val = Callable.From((Action)faceRedraw.Run);
			val.CallDeferred((Variant[])(object)new Variant[0]);
		}

		public static void PoolModEvents(RunManager run)
		{
			RunState value = VegetaRunAndUiHooks.CurrentRun(run);
			if (value == null || !VegetaInParty(value.Players))
			{
				return;
			}
			EventModel[] ours = ModEvents();
			foreach (ActModel act in value.Acts)
			{
				AddMissingEvents(act, ours);
			}
		}

		private static EventModel[] ModEvents()
		{
			return (EventModel[])(object)new EventModel[3]
			{
				(EventModel)ModelDb.Event<VegetaSenzuBeansAtKorinsTower>(),
				(EventModel)ModelDb.Event<VegetaMemoriesOfCruelty>(),
				(EventModel)ModelDb.Event<VegetaShenronDragonRitual>()
			};
		}

		private static bool VegetaInParty(IEnumerable<Player> players)
		{
			foreach (Player player in players)
			{
				if (player.Character is VegetaMod.VegetaCode.Characters.Vegeta)
				{
					return true;
				}
			}
			return false;
		}

		private static void AddMissingEvents(ActModel act, EventModel[] ours)
		{
			RoomSet value = VegetaGameInternals.Get<RoomSet>(VegetaGameInternals.ActRooms, act);
			if (value == null)
			{
				return;
			}
			List<EventModel> events = value.events;
			for (int i = 0; i < ours.Length; i++)
			{
				if (!PoolHas(events, ours[i]))
				{
					events.Add(ours[i]);
				}
			}
		}

		private static bool PoolHas(List<EventModel> pool, EventModel ev)
		{
			foreach (EventModel item in pool)
			{
				if (((AbstractModel)item).Id == ((AbstractModel)ev).Id)
				{
					return true;
				}
			}
			return false;
		}

		public static bool ConsoleEventJump(Player player, string[] args, ref CmdResult result)
		{
			if (!CanJump(player, args))
			{
				return true;
			}
			EventModel val = ModEventNamed(args[0].ToUpperInvariant());
			if (val == null)
			{
				return true;
			}
			result = JumpInto(player, val);
			return false;
		}

		private static bool CanJump(Player player, string[] args)
		{
			if (args.Length != 0 && player != null)
			{
				return RunManager.Instance.IsInProgress;
			}
			return false;
		}

		private static EventModel ModEventNamed(string name)
		{
			IEnumerable<EventModel> allEvents = ModelDb.AllEvents;
			IEnumerable<EventModel> allAncients = (IEnumerable<EventModel>)ModelDb.AllAncients;
			if (EntryAmong(allEvents, name) || EntryAmong(allAncients, name))
			{
				return null;
			}
			ModelId id;
			if (!TryEventId(name, out id))
			{
				return null;
			}
			EventModel byIdOrNull = ModelDb.GetByIdOrNull<EventModel>(id);
			if (!(byIdOrNull is DeprecatedEvent))
			{
				return byIdOrNull;
			}
			return null;
		}

		private static bool EntryAmong(IEnumerable<EventModel> events, string name)
		{
			foreach (EventModel @event in events)
			{
				if (((AbstractModel)@event).Id.Entry == name)
				{
					return true;
				}
			}
			return false;
		}

		private static bool TryEventId(string name, out ModelId id)
		{
			try
			{
				id = new ModelId(ModelDb.GetCategory(typeof(EventModel)), name);
				return true;
			}
			catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaHookWorks");
				Warn("event console: failed to resolve EventModel category for '" + name + "': " + ex.Message);
				id = null;
				return false;
			}
		}

		private static CmdResult JumpInto(Player player, EventModel ev)
		{
			MapPointType val = (MapPointType)((!(ev is AncientEventModel)) ? 1 : 8);
			player.RunState.AppendToMapPointHistory(val, (RoomType)6, ((AbstractModel)ev).Id);
			Task task = RunManager.Instance.EnterRoom((AbstractRoom)new EventRoom(ev));
			return new CmdResult(task, true, "Jumped to event: '" + ((AbstractModel)ev).Id.Entry + "'");
		}

		public static void BorrowArchitectLine(TheArchitect architect)
		{
			if (!VegetaRunAndUiHooks.ArchitectIsVegeta(architect))
			{
				return;
			}
			TheArchitect access = architect;
			Player owner = ((EventModel)architect).Owner;
			LetHimHit(CurrentLine(access));
			if (CurrentLine(access) == null && owner != null)
			{
				List<AncientDialogue> list = IroncladLines(access, WinsWith(owner), VegetaGameInternals.AllWins(SaveManager.Instance.Progress));
				if (list.Count != 0)
				{
					KeepLine(access, ((EventModel)architect).Rng.NextItem<AncientDialogue>((IEnumerable<AncientDialogue>)list));
				}
			}
		}

		private static readonly System.Reflection.MethodInfo WhoEnds = HarmonyLib.AccessTools.PropertySetter(typeof(AncientDialogue), "EndAttackers");

		private static void LetHimHit(AncientDialogue line)
		{
			if (line == null || WhoEnds == null || line.EndAttackers == ArchitectAttackers.Both || line.EndAttackers == ArchitectAttackers.Player || line.StartAttackers == ArchitectAttackers.Player || line.StartAttackers == ArchitectAttackers.Both) { return; }
			WhoEnds.Invoke(line, new object[] { ArchitectAttackers.Both });
		}

		private static AncientDialogue CurrentLine(TheArchitect access)
		{
			return VegetaGameInternals.Get<AncientDialogue>(VegetaGameInternals.ArchitectDialogue, access);
		}

		private static void KeepLine(TheArchitect access, AncientDialogue pick)
		{
			if (pick != null)
			{
				VegetaGameInternals.Set(VegetaGameInternals.ArchitectDialogue, access, pick);
			}
		}

		private static int WinsWith(Player owner)
		{
			return VegetaGameInternals.WinsOf(SaveManager.Instance.Progress.GetStatsForCharacter(((AbstractModel)owner.Character).Id));
		}

		private static List<AncientDialogue> IroncladLines(TheArchitect access, int heroWins, int allWins)
		{
			AncientDialogueSet value = access.DialogueSet;
			ModelId id = ((AbstractModel)ModelDb.Character<Ironclad>()).Id;
			List<AncientDialogue> list = null;
			for (int i = 0; i < 2; i++)
			{
				list = value.GetValidDialogues(id, heroWins, allWins, i == 1).ToList();
				if (list.Count != 0)
				{
					break;
				}
			}
			return list;
		}

		public static void ModStart()
		{
			Harmony harmony = new Harmony("Vegeta");
			VegetaRunAndUiHooks.PatchEach(harmony, typeof(VegetaStartup).Assembly);
			StartStep(LoadAndRegisterConfig);
			StartStep(KeyArtCheck);
			StartStep(delegate { OptionalPatches(harmony); });
			StartStep(delegate
			{
				GD.Print("[Vegeta] game version: " + VegetaMod.VegetaCode.Compatibility.VegetaBetaCompat.Report() + "; "
					+ VegetaMod.VegetaCode.Compatibility.VegetaGameVersionBridges.Apply(harmony));
			});
			StartStep(CellReportLater);
			StartStep(VegetaGameInternals.Check);
		}

		private static void StartStep(Action step)
		{
			try { step(); }
			catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaHookWorks.ModStart (" + step.Method.Name + ")"); }
		}

		private static void LoadAndRegisterConfig()
		{
			VegetaModConfig vegetaModConfig = new VegetaModConfig();
			((ModConfig)vegetaModConfig).Load();
			ModConfigRegistry.Register("Vegeta", (ModConfig)(object)vegetaModConfig);
		}

		private static void OptionalPatches(Harmony harmony)
		{
			try
			{
				VegetaStaticModelVisibility.TryApplyOverlayPatches(harmony);
				VegetaEgoKeywordFaceHooks.TryApply(harmony);
			}
			catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaHookWorks");
				Warn("Optional patch probe failed: " + ex.Message);
			}
		}

		private static void CellReportLater()
		{
			MainLoop mainLoop = Engine.GetMainLoop();
			SceneTree val = (SceneTree)(object)((mainLoop is SceneTree) ? mainLoop : null);
			if (val != null)
			{
				SceneTreeTimer val2 = val.CreateTimer(1.0, true, false, false);
				val2.Timeout += VegetaStartup.ReportCell;
			}
		}

		public static void KeyArtCheck()
		{
			List<string> list = new List<string>();
			string[] keyArt = VegetaStartup.KeyArt;
			foreach (string path in keyArt)
			{
				string text = ArtProblem(path);
				if (text != null)
				{
					list.Add(text);
				}
			}
			ReportArt(list);
		}

		private static string ArtProblem(string path)
		{
			if (!ResourceLoader.Exists(path, ""))
			{
				return path;
			}
			Resource val = ResourceLoader.Load(path, "", (ResourceLoader.CacheMode)1);
			if (val != null)
			{
				return null;
			}
			return path + " (exists but failed to load)";
		}

		private static void ReportArt(List<string> problems)
		{
			if (problems.Count == 0)
			{
				Say("Resource check passed (all critical files found).");
				return;
			}
			Warn("Resource check: " + problems.Count + " critical file(s) missing.");
			for (int i = 0; i < problems.Count; i++)
			{
				Warn("Missing: " + problems[i]);
			}
		}

		public static void BlutzUpgradeIfSs4(Player player, CardModel card)
		{
			if (!InSuperSaiyan4(player) || !BlutzCanUpgrade(card))
			{
				return;
			}
			try
			{
				UpgradeNow(card);
			}
			catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaHookWorks");
				Warn("Skip Ego auto-upgrade for " + ((AbstractModel)card).Id.Entry + ": " + ex.Message);
			}
		}

		public static void BlutzUpgradeAllIfSs4(Player player)
		{
			if (InSuperSaiyan4(player))
			{
				List<CardModel> list = CardsNow(player);
				for (int i = 0; i < list.Count; i++)
				{
					BlutzUpgradeIfSs4(player, list[i]);
				}
			}
		}

		private static bool InSuperSaiyan4(Player player)
		{
			if (player == null)
			{
				return false;
			}
			Creature creature = player.Creature;
			if (creature != null)
			{
				return creature.GetPower<VegetaSuperSaiyan4Power>() != null;
			}
			return false;
		}

		private static bool BlutzCanUpgrade(CardModel card)
		{
			return VegetaSs4Blutz.CanUpgrade(card);
		}

		public static void UpgradeAllOfKind(Player player, Type kind)
		{
			foreach (CardModel item in CardsNow(player))
			{
				if (IsUnupgraded(kind, item))
				{
					UpgradeNow(item);
				}
			}
		}

		private static bool IsUnupgraded(Type kind, CardModel card)
		{
			if (kind.IsInstanceOfType(card))
			{
				return !card.IsUpgraded;
			}
			return false;
		}

		public static AudioStream SoundNamed(string name)
		{
			string path = "res://Vegeta/Audio/" + name;
			try
			{
				return CachedSound(path);
			}
			catch (Exception __caught10) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught10, "VegetaHookWorks");
				return null;
			}
		}

		private static AudioStream CachedSound(string path)
		{
			path = VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.FileFor(path);
			Dictionary<string, AudioStream> sounds = VegetaBasics.Sounds;
			AudioStream value;
			if (sounds.TryGetValue(path, out value))
			{
				return value;
			}
			return sounds[path] = (ResourceLoader.Exists(path, "") ? GD.Load<AudioStream>(path) : null);
		}

		public static Control CharacterIcon(VegetaMod.VegetaCode.Characters.Vegeta self)
		{
			TextureRect val = new TextureRect();
			val.Texture = PreloadManager.Cache.GetTexture2D(((CustomCharacterModel)self).CustomIconTexturePath);
			FitWhole(val);
			return (Control)(object)val;
		}

		private static void FitWhole(TextureRect icon)
		{
			icon.ExpandMode = (TextureRect.ExpandModeEnum)1;
			icon.StretchMode = (TextureRect.StretchModeEnum)5;
			((Control)icon).MouseFilter = (Control.MouseFilterEnum)2;
			((Control)icon).SetAnchorsPreset((Control.LayoutPreset)15, false);
		}

		public static decimal LingeringBlock(PowerModel self, Creature target, decimal block, ValueProp props, CardModel cardSource, CardPlay cardPlay)
		{
			VegetaTemporaryDexterityPower vegetaTemporaryDexterityPower = (VegetaTemporaryDexterityPower)(object)self;
			if (BlockerOf(target, cardSource) != ((PowerModel)vegetaTemporaryDexterityPower).Owner)
			{
				return 0m;
			}
			if (!ValuePropExtensions.IsPoweredCardOrMonsterMoveBlock(props))
			{
				return 0m;
			}
			return ((PowerModel)vegetaTemporaryDexterityPower).Amount;
		}

		private static Creature BlockerOf(Creature target, CardModel cardSource)
		{
			if (cardSource != null)
			{
				return cardSource.Owner.Creature;
			}
			return target;
		}

		static VegetaHookWorks()
		{
			OriginalTextureKey = "vegeta_original_texture";
			ShopPlace = new Vector2(-70f, -195f);
			ShopScale = new Vector2(0.192f, 0.192f);
			RestPlace = new Vector2(175f, -52f);
			RestScale = new Vector2(0.29f, 0.29f);
			OverlayHookPairs = new string[4] { "AfterOverlayOpened", "Postfix", "AfterOverlayClosed", "AfterClosed" };
		}
	}
}
