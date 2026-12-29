using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Patches
{
	public static class VegetaPatchCode
	{
		private const string Prefix = "VEGETAMOD-";

		private const string EnergyIcon = "res://images/packed/sprite_fonts/vegeta_energy_icon.png";

		private const string KiIcon = "res://images/packed/sprite_fonts/vegeta_star_icon.png";

		private const string Star1 = "res://images/ui/combat/vegeta_energy_star.png";

		private const string Star2 = "res://images/ui/combat/vegeta_energy_star_layer_2.png";

		private const string Star3 = "res://images/ui/combat/vegeta_energy_star_layer_3.png";

		private static readonly Vector2 ShopSpot;

		private static readonly Vector2 ShopSize;

		private static readonly Vector2 GameOverSpot;

		private static readonly Vector2 GameOverSize;

		private static readonly Color Gold;

		private static readonly Color GoldDim;

		private static readonly Color GoldOutline;

		private static MethodInfo s_keywordText;

		private static bool s_keywordTextLooked;

		private static FieldInfo s_barCreature;

		public static bool IsVegeta(Player p)
		{
			string text = ((p != null && p.Character != null) ? ((AbstractModel)p.Character).Id.Entry : null);
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text.IndexOf("VEGETAMOD-", StringComparison.OrdinalIgnoreCase) >= 0;
			}
			return false;
		}

		private static Texture2D Tex(string path)
		{
			if (string.IsNullOrWhiteSpace(path) || !ResourceLoader.Exists(path, ""))
			{
				return null;
			}
			return ResourceLoader.Load<Texture2D>(path, (string)null, (ResourceLoader.CacheMode)1);
		}

		private static void SetTex(Node root, string nodePath, string path)
		{
			VegetaHookWorks.SetTexture(root, nodePath, path);
		}

		private static IEnumerable<Node> Below(Node root)
		{
			Stack<Node> todo = new Stack<Node>();
			todo.Push(root);
			while (todo.Count > 0)
			{
				foreach (Node c in todo.Pop().GetChildren(false))
				{
					yield return c;
					todo.Push(c);
				}
			}
		}

		private static bool Under(Node node, Node ancestor)
		{
			for (Node parent = node.GetParent(); parent != null; parent = parent.GetParent())
			{
				if (parent == ancestor)
				{
					return true;
				}
			}
			return false;
		}

		public static bool IsVegetaVisual(Node node)
		{
			if (node == null)
			{
				return false;
			}
			string file = node.SceneFilePath;
			if (!string.IsNullOrEmpty(file))
			{
				return file.EndsWith("/VegetaVisual.tscn", StringComparison.Ordinal);
			}
			string name = ((string)node.Name).TrimStart('@');
			if (!name.StartsWith("VegetaVisual", StringComparison.Ordinal))
			{
				return false;
			}
			foreach (char c in name.Substring("VegetaVisual".Length))
			{
				if (c != '@' && !char.IsDigit(c))
				{
					return false;
				}
			}
			return true;
		}

		private static bool UnderVegetaVisual(Node node)
		{
			for (Node parent = node.GetParent(); parent != null; parent = parent.GetParent())
			{
				if (IsVegetaVisual(parent))
				{
					return true;
				}
			}
			return false;
		}

		private static bool UnderNamed(Node node, string name)
		{
			for (Node parent = node.GetParent(); parent != null; parent = parent.GetParent())
			{
				if (parent.Name == (StringName)(name))
				{
					return true;
				}
			}
			return false;
		}

		public static void SetRoomModels(Node root, bool visible)
		{
			if (root == null)
			{
				return;
			}
			foreach (Node item in Below(root))
			{
				CanvasItem val = (CanvasItem)(object)((item is CanvasItem) ? item : null);
				if (val != null && item.Name == (StringName)("VegetaStaticModel"))
				{
					val.Visible = visible;
				}
			}
		}

		public static void SetModels(Node root, bool visible, bool rooms)
		{
			if (root == null)
			{
				return;
			}
			foreach (Node item in Below(root))
			{
				CanvasItem val = (CanvasItem)(object)((item is CanvasItem) ? item : null);
				if (val != null && ((item.Name == (StringName)("StaticModel") && UnderVegetaVisual(item)) || (rooms && item.Name == (StringName)("VegetaStaticModel"))))
				{
					val.Visible = visible;
				}
			}
		}

		public static void GameOverBodies(Node root, Node kept)
		{
			if (root == null || kept == null)
			{
				return;
			}
			foreach (Node item in Below(root))
			{
				bool flag = Under(item, kept);
				CanvasItem val = (CanvasItem)(object)((item is CanvasItem) ? item : null);
				if (val != null && IsVegetaVisual(item))
				{
					val.Visible = flag;
					Sprite2D val2 = (flag ? item.GetNodeOrNull<Sprite2D>((NodePath)("StaticModel")) : null);
					if (val2 != null && !VegetaMod.VegetaCode.Presentation.VegetaFrames.FallAgain(val2))
					{
						VegetaFormVisuals.ApplyDeadVisual(val2);
					}
					continue;
				}
				Sprite2D val3 = (Sprite2D)(object)((item is Sprite2D) ? item : null);
				if (val3 != null && item.Name == (StringName)("VegetaStaticModel"))
				{
					((CanvasItem)val3).Visible = flag;
					if (flag)
					{
						VegetaFormVisuals.ApplyDeadVisual(val3, GameOverSpot, GameOverSize);
					}
				}
			}
		}

		private static NCreature CreatureAbove(Node n)
		{
			for (Node parent = n.GetParent(); parent != null; parent = parent.GetParent())
			{
				NCreature val = (NCreature)(object)((parent is NCreature) ? parent : null);
				if (val != null)
				{
					return val;
				}
			}
			return null;
		}

		public static void LowerBodies(Node root)
		{
			if (root == null)
			{
				return;
			}
			foreach (Node item in Below(root))
			{
				if (IsVegetaVisual(item))
				{
					NCreature val = CreatureAbove(item);
					if (val != null && !((GodotObject)val).HasMeta((StringName)("vegeta_original_creature_z_index")))
					{
						((GodotObject)val).SetMeta((StringName)("vegeta_original_creature_z_index"), (Variant)(((CanvasItem)val).ZIndex));
						((GodotObject)val).SetMeta((StringName)("vegeta_original_creature_z_relative"), (Variant)(((CanvasItem)val).ZAsRelative));
						((CanvasItem)val).ZIndex = 0;
						((CanvasItem)val).ZAsRelative = false;
					}
				}
			}
		}

		public static void RestoreBodies(Node root)
		{
			if (root == null)
			{
				return;
			}
			List<Node> list = new List<Node>(Below(root));
			list.Insert(0, root);
			foreach (Node item in list)
			{
				NCreature val = (NCreature)(object)((item is NCreature) ? item : null);
				if (val != null && ((GodotObject)val).HasMeta((StringName)("vegeta_original_creature_z_index")))
				{
					Variant meta = ((GodotObject)val).GetMeta((StringName)("vegeta_original_creature_z_index"), default(Variant));
					((CanvasItem)val).ZIndex = meta.AsInt32();
					Variant meta2 = ((GodotObject)val).GetMeta((StringName)("vegeta_original_creature_z_relative"), default(Variant));
					((CanvasItem)val).ZAsRelative = meta2.AsBool();
					((GodotObject)val).RemoveMeta((StringName)("vegeta_original_creature_z_index"));
					((GodotObject)val).RemoveMeta((StringName)("vegeta_original_creature_z_relative"));
				}
			}
		}

		public static void PatchOverlays(Harmony harmony)
		{
			VegetaHookWorks.ApplyOverlayPatches(harmony);
		}

		private static Sprite2D Picture(Node holder, Vector2 spot, Vector2 size, string preferred)
		{
			return VegetaHookWorks.RoomPicture(holder, spot, size, preferred);
		}

		public static void HideSpine(Node holder)
		{
			foreach (Node child in holder.GetChildren(false))
			{
				Node2D val = (Node2D)(object)((child is Node2D) ? child : null);
				if (val != null && ((GodotObject)val).GetClass() == "SpineSprite")
				{
					((CanvasItem)val).Visible = false;
				}
			}
		}

		public static void MerchantRoom(NMerchantRoom room)
		{
			VegetaHookWorks.ShopRoom(room);
		}

		public static void FakeMerchant(NFakeMerchant merchant)
		{
			try
			{
				IList value = VegetaGameInternals.Get<IList>(VegetaGameInternals.FakeMerchantPlayers, merchant);
				Control value2 = VegetaGameInternals.Get<Control>(VegetaGameInternals.FakeMerchantCharacters, merchant);
				if (value == null || value2 == null || value.Count != 1)
				{
					return;
				}
				object obj = value[0];
				if (!IsVegeta((Player)((obj is Player) ? obj : null)))
				{
					return;
				}
				Node2D val = ((IEnumerable)((Node)value2).GetChildren(false)).OfType<Node2D>().FirstOrDefault();
				if (val == null)
				{
					return;
				}
				foreach (Node item in Below((Node)(object)val))
				{
					CanvasItem val2 = (CanvasItem)(object)((item is CanvasItem) ? item : null);
					if (val2 != null && item.Name != (StringName)("VegetaStaticModel"))
					{
						val2.Visible = false;
					}
				}
				Sprite2D val3 = Picture((Node)(object)val, ShopSpot, ShopSize, "res://Vegeta/Images/Charui/vegeta_merchant_model.png");
				((CanvasItem)val3).Visible = true;
				((CanvasItem)val3).ZIndex = 100;
				VegetaCombatPresentation.StartIdleBreathing(val3, ShopSpot, ShopSize, 1.006f, 0.8f, 1.8f);
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaPatchCode");
			}
		}

		public static void RestSite(NRestSiteRoom room)
		{
			VegetaHookWorks.RestRoom(room);
		}

		public static void ShowAtRest(NRestSiteRoom room, bool visible)
		{
			VegetaHookWorks.RestPictureVisible(room, visible);
		}

		public static void RestChoicesHidden(NRestSiteRoom room)
		{
			ShowAtRest(room, true);
		}

		public static void RestChoicesShown(NRestSiteRoom room)
		{
			ShowAtRest(room, true);
		}

		public static void MapOpened()
		{
			CombatManager instance = CombatManager.Instance;
			if (instance == null || instance.IsOverOrEnding)
			{
				MainLoop mainLoop = Engine.GetMainLoop();
				SceneTree val = (SceneTree)(object)((mainLoop is SceneTree) ? mainLoop : null);
				if (val != null && val.Root != null)
				{
					SetRoomModels((Node)(object)val.Root, false);
					VegetaFormRetrieval.HideCombatBodyForMap((Node)(object)val.Root);
				}
			}
		}

		private static bool IsVegetaAnyHow(Player p)
		{
			return VegetaHookWorks.AnyVegetaSign(p);
		}

		private static TextureRect Counter(Node root, string box)
		{
			Control nodeOrNull = root.GetNodeOrNull<Control>((NodePath)(box));
			if (nodeOrNull == null)
			{
				return null;
			}
			return ((Node)nodeOrNull).GetNodeOrNull<TextureRect>((NodePath)("Image"));
		}

		private static TextureRect PortraitOf(NMultiplayerPlayerState state)
		{
			TextureRect nodeOrNull = ((Node)state).GetNodeOrNull<TextureRect>((NodePath)("%CharacterIcon"));
			object obj = nodeOrNull;
			if (obj == null)
			{
				Node obj2 = ((Node)state).FindChild("CharacterIcon", true, false);
				obj = ((obj2 is TextureRect) ? obj2 : null);
			}
			return (TextureRect)obj;
		}

		private static void Remember(TextureRect r)
		{
			if (r != null && r.Texture != null && !((GodotObject)r).HasMeta((StringName)("vegeta_original_texture")))
			{
				((GodotObject)r).SetMeta((StringName)("vegeta_original_texture"), (Variant)((GodotObject)(object)r.Texture));
			}
		}

		private static void PutBack(TextureRect r, Texture2D fallback)
		{
			VegetaHookWorks.RestoreTexture(r, fallback);
		}

		public static void PlayerStateReady(NMultiplayerPlayerState state)
		{
			try
			{
				PlayerState(state);
				Callable val = Callable.From((Action)delegate
				{
					PlayerState(state);
				});
				val.CallDeferred((Variant[])(object)new Variant[0]);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[VegetaMod] Failed to refresh multiplayer player icon: " + ex.Message);
			}
		}

		public static void PlayerState(NMultiplayerPlayerState state)
		{
			if (state == null || !GodotObject.IsInstanceValid((GodotObject)(object)state))
			{
				return;
			}
			TextureRect val = PortraitOf(state);
			TextureRect val2 = Counter((Node)(object)state, "%EnergyCountContainer");
			TextureRect val3 = Counter((Node)(object)state, "%StarCountContainer");
			if (!IsVegetaAnyHow(state.Player))
			{
				if (((GodotObject)state).HasMeta((StringName)("vegeta_multiplayer_presentation_applied")))
				{
					CharacterModel val4 = ((state.Player != null) ? state.Player.Character : null);
					PutBack(val, (val4 != null) ? val4.IconTexture : null);
					PutBack(val2, Tex((val4 != null && val4.CardPool != null) ? val4.CardPool.EnergyIconPath : null));
					PutBack(val3, Tex("res://images/packed/sprite_fonts/star_icon.png"));
					((GodotObject)state).RemoveMeta((StringName)("vegeta_multiplayer_presentation_applied"));
				}
				return;
			}
			if (!((GodotObject)state).HasMeta((StringName)("vegeta_multiplayer_presentation_applied")))
			{
				Remember(val);
				Remember(val2);
				Remember(val3);
				((GodotObject)state).SetMeta((StringName)("vegeta_multiplayer_presentation_applied"), (Variant)(true));
			}
			Texture2D val5 = Tex("res://Vegeta/Images/Charui/character_icon_char_name.png") ?? Tex("res://images/ui/top_panel/character_icon_vegetamod-vegeta.png");
			if (val != null && val5 != null)
			{
				val.Texture = val5;
			}
			Texture2D val6 = Tex("res://images/packed/sprite_fonts/vegeta_energy_icon.png");
			Texture2D val7 = Tex("res://images/packed/sprite_fonts/vegeta_star_icon.png");
			if (val2 != null && val6 != null)
			{
				val2.Texture = val6;
			}
			if (val3 != null && val7 != null)
			{
				val3.Texture = val7;
			}
		}

		public static void EnergyCounter(NEnergyCounter counter)
		{
			try
			{
				if (!IsVegeta(VegetaGameInternals.Get<Player>(VegetaGameInternals.EnergyCounterPlayer, counter)))
				{
					return;
				}
				string text = "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_";
				SetTex((Node)(object)counter, "Layers/Layer1", text + "1.png");
				SetTex((Node)(object)counter, "Layers/RotationLayers/Layer2", text + "2.png");
				SetTex((Node)(object)counter, "Layers/RotationLayers/Layer3", text + "3.png");
				SetTex((Node)(object)counter, "Layers/Layer4", text + "4.png");
				SetTex((Node)(object)counter, "Layers/Layer5", text + "5.png");
				VegetaMod.VegetaCode.Presentation.VegetaOrbFx.Show((Node)(object)counter, "Layers/Layer1", "db_ball");
				VegetaMod.VegetaCode.Presentation.VegetaOrbFx.Show((Node)(object)counter, "Layers/Layer5", "db_shine");
				string[] array = new string[2] { "%Layers", "%RotationLayers" };
				foreach (string text2 in array)
				{
					Node nodeOrNull = (Node)(object)((Node)counter).GetNodeOrNull<Control>((NodePath)(text2));
					if (nodeOrNull == null)
					{
						continue;
					}
					List<Node> list = new List<Node>(Below(nodeOrNull));
					list.Insert(0, nodeOrNull);
					foreach (Node item in list)
					{
						CanvasItem val = (CanvasItem)(object)((item is CanvasItem) ? item : null);
						if (val != null)
						{
							val.Modulate = ((((object)item.Name).ToString().IndexOf("Rotation", StringComparison.OrdinalIgnoreCase) >= 0) ? GoldDim : Gold);
						}
					}
				}
				Label nodeOrNull2 = ((Node)counter).GetNodeOrNull<Label>((NodePath)("Label"));
				if (nodeOrNull2 != null)
				{
					((Control)nodeOrNull2).AddThemeColorOverride((StringName)("font_outline_color"), GoldOutline);
				}
				string[] array2 = new string[2] { "%BurstBack", "%BurstFront" };
				foreach (string text3 in array2)
				{
					CpuParticles2D nodeOrNull3 = ((Node)counter).GetNodeOrNull<CpuParticles2D>((NodePath)(text3));
					if (nodeOrNull3 != null)
					{
						nodeOrNull3.Color = Gold;
					}
				}
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaPatchCode");
			}
		}

		public static void KiStar(NStarCounter counter)
		{
			LocString val = new LocString("static_hover_tips", "VEGETA_STAR_COUNT.description");
			val.Add("singleStarIcon", "[img]res://images/packed/sprite_fonts/vegeta_star_icon.png[/img]");
			VegetaGameInternals.Set(VegetaGameInternals.StarCounterHoverTip, counter, new HoverTip(new LocString("static_hover_tips", "VEGETA_STAR_COUNT.title"), val, (Texture2D)null));
			SetTex((Node)(object)counter, "Icon", "res://images/ui/combat/vegeta_energy_star.png");
			SetTex((Node)(object)counter, "Icon/RotationLayers/Layer1", "res://images/ui/combat/vegeta_energy_star_layer_2.png");
			SetTex((Node)(object)counter, "Icon/RotationLayers/Layer2", "res://images/ui/combat/vegeta_energy_star_layer_3.png");
			if (VegetaMod.VegetaCode.Presentation.VegetaOrbFx.Show((Node)(object)counter, "Icon", "ki_orb"))
			{
				SetTex((Node)(object)counter, "Icon/RotationLayers/Layer1", "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_2.png");
				SetTex((Node)(object)counter, "Icon/RotationLayers/Layer2", "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_2.png");
			}
			((Control)counter).Scale = new Vector2(0.62f, 0.62f);
			((Control)counter).Position = ((Control)counter).Position + new Vector2(0f, 16f);
			((GodotObject)counter).SetMeta((StringName)("vegeta_star_scaled"), (Variant)(true));
		}

		public static void StarCounterFrame(NStarCounter counter)
		{
			VegetaRunAndUiHooks.StarCounterFrame(counter);
		}

		public static void StarCounterSetUp(NStarCounter counter, Player player)
		{
			try
			{
				if (IsVegeta(player) && !((GodotObject)counter).HasMeta((StringName)("vegeta_star_scaled")))
				{
					KiStar(counter);
				}
			}
			catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaPatchCode");
			}
		}

		public static void CardIcons(NCard card)
		{
			VegetaRunAndUiHooks.CardIcons(card);
		}

		public static MethodBase TopBarTarget()
		{
			return VegetaHookWorks.PortraitHookTarget();
		}

		public static void TopBarBefore(Node portrait, out HashSet<ulong> before)
		{
			VegetaHookWorks.PortraitChildrenBefore(portrait, out before);
		}

		public static void TopBarAfter(Node portrait, Player player, HashSet<ulong> before)
		{
			if (!IsVegeta(player))
			{
				return;
			}
			Texture2D val = Tex("res://Vegeta/Images/Charui/character_icon_char_name.png") ?? Tex("res://images/ui/top_panel/character_icon_vegetamod-vegeta.png");
			if (val == null)
			{
				return;
			}
			foreach (Node child in portrait.GetChildren(false))
			{
				TextureRect val2 = (TextureRect)(object)((child is TextureRect) ? child : null);
				if (val2 != null && !before.Contains(((GodotObject)child).GetInstanceId()))
				{
					val2.Texture = val;
					break;
				}
			}
		}

		public static void BlutzOnFaceSetUp(Harmony harmony)
		{
			MethodInfo methodInfo = AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.CanonicalKeywords));
			if (methodInfo == null)
			{
				GD.PrintErr("[Vegeta] Ego face: CardModel.CanonicalKeywords getter not found.");
			}
			else
			{
				try
				{
					harmony.Patch((MethodBase)methodInfo, (HarmonyMethod)null, new HarmonyMethod(typeof(VegetaEgoKeywordFaceHooks), "CanonicalKeywordsPostfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null);
					GD.Print("[Vegeta] Ego face: patched CardModel.CanonicalKeywords getter.");
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] Ego face: CanonicalKeywords patch failed: " + ex.Message);
				}
			}
		}

		public static void AddBlutz(CardModel card, ref IEnumerable<CardKeyword> keywords)
		{
			if (card != null && card.Keywords != null && keywords != null && card.Keywords.Contains(VegetaEgoKeyword.Ego) && !keywords.Contains(VegetaEgoKeyword.Ego))
			{
				List<CardKeyword> list = new List<CardKeyword>(keywords);
				list.Add(VegetaEgoKeyword.Ego);
				keywords = list;
			}
		}

		public static IEnumerable<MethodBase> CardTextMethods()
		{
			try
			{
				MethodInfo[] methods = typeof(CardModel).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (MethodInfo m in methods)
				{
					ParameterInfo[] ps = m.GetParameters();
					if (m.Name == "GetDescriptionForPile" && m.ReturnType == typeof(string) && ps.Length >= 2 && ps[0].ParameterType == typeof(PileType))
					{
						yield return m;
					}
				}
			}
			finally
			{
			}
		}

		public static void BlutzLine(CardModel card, ref string text)
		{
			if (card.Keywords == null || !card.Keywords.Contains(VegetaEgoKeyword.Ego))
			{
				return;
			}
			if (!s_keywordTextLooked)
			{
				s_keywordTextLooked = true;
				try
				{
					s_keywordText = VegetaGameInternals.KeywordCardText;
					if (s_keywordText == null)
					{
						GD.PrintErr("[Vegeta] Ego card text: GetCardText(CardKeyword) not found; Ego keyword line will be skipped.");
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] Ego card text reflection failed: " + ex.Message);
				}
			}
			if (!(s_keywordText == null))
			{
				string text2;
				try
				{
					text2 = s_keywordText.Invoke(null, new object[1] { (object)VegetaEgoKeyword.Ego }) as string;
				}
				catch (Exception ex2)
				{
					GD.PrintErr("[Vegeta] Ego card text invoke failed: " + ex2.Message);
					return;
				}
				string text3 = text ?? string.Empty;
				if (!string.IsNullOrEmpty(text2) && !text3.StartsWith(text2, StringComparison.Ordinal))
				{
					text = ((text3.Length == 0) ? text2 : (text2 + "\n" + text3));
				}
			}
		}

		public static void RedrawCard(NCard card)
		{
			VegetaHookWorks.QueueCardRedraw(card);
		}

		public static bool CellGate(AbstractRoom room, RunManager run, ref Task result)
		{
			return VegetaRunAndUiHooks.CellGate(room, run, ref result);
		}

		public static void AddEventsToPool(RunManager run)
		{
			VegetaHookWorks.PoolModEvents(run);
		}

		public static void CellHpBar(NHealthBar bar)
		{
			try
			{
				if (s_barCreature == null)
				{
					s_barCreature = VegetaGameInternals.HealthBarCreature;
				}
				object obj;
				if (!(s_barCreature != null))
				{
					obj = null;
				}
				else
				{
					object value = s_barCreature.GetValue(bar);
					obj = ((value is Creature) ? value : null);
				}
				Creature val = (Creature)obj;
				CellBoss cellBoss = ((val != null) ? (val.Monster as CellBoss) : null);
				if (cellBoss == null || !cellBoss.IsAwaitingFullPowerTransformation)
				{
					return;
				}
				string[] array = new string[4] { "%HpForeground", "%PoisonForeground", "%DoomForeground", "%HpMiddleground" };
				foreach (string text in array)
				{
					Control nodeOrNull = ((Node)bar).GetNodeOrNull<Control>((NodePath)(text));
					if (nodeOrNull != null)
					{
						((CanvasItem)nodeOrNull).Hide();
					}
				}
				MegaLabel nodeOrNull2 = ((Node)bar).GetNodeOrNull<MegaLabel>((NodePath)("%HpLabel"));
				if (nodeOrNull2 != null)
				{
					nodeOrNull2.SetTextAutoSize("0/" + val.MaxHp);
				}
			}
			catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaPatchCode");
			}
		}

		public static bool TransitionSound(string sfx)
		{
			try
			{
				if (!string.IsNullOrEmpty(sfx) && sfx.IndexOf("wipe_vegeta", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					VegetaAudio.PlaySfx("sfx/ui/transition.wav");
					return false;
				}
			}
			catch (Exception __caught5) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught5, "VegetaPatchCode");
			}
			return true;
		}

		public static void SelectVoice(NCharacterSelectButton button)
		{
			try
			{
				string a = ((button != null && button.Character != null) ? ((AbstractModel)button.Character).Id.Entry : null);
				if (string.Equals(a, "VEGETAMOD-VEGETA", StringComparison.OrdinalIgnoreCase))
				{
					VegetaAudio.PlayVoice("voice/select_voice.wav");
				}
			}
			catch (Exception __caught6) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught6, "VegetaPatchCode");
			}
		}

		public static bool EventCommand(Player player, string[] args, ref CmdResult result)
		{
			return VegetaHookWorks.ConsoleEventJump(player, args, ref result);
		}

		public static void ArchitectDialogue(TheArchitect architect)
		{
			try
			{
				VegetaHookWorks.BorrowArchitectLine(architect);
			}
			catch (Exception ex)
			{
				VegetaLog.Caught(ex, "VegetaPatchCode");
			}
		}

		static VegetaPatchCode()
		{
			ShopSpot = new Vector2(-70f, -195f);
			ShopSize = new Vector2(0.192f, 0.192f);
			GameOverSpot = new Vector2(-70f, -83f);
			GameOverSize = new Vector2(0.327f, 0.327f);
			Gold = new Color("f3c44f");
			GoldDim = new Color("c79a31");
			GoldOutline = new Color("7a4f12");
		}
	}
}
