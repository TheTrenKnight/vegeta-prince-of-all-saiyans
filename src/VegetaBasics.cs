using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Patches
{
	public static class VegetaBasics
	{

		private static readonly ConcurrentDictionary<string, string> CardArt;

		private static readonly ConcurrentDictionary<string, string> ColorlessArt;

		private static readonly ConcurrentDictionary<string, string> BigArt;

		public static readonly Dictionary<string, AudioStream> Sounds;

		private static readonly LocString PickFromHand;

		public static async Task SenzuBag(PotionModel bag, PlayerChoiceContext ctx, Creature target)
		{
			Player owner = bag.Owner;
			CardModel bean = (CardModel)(object)owner.Creature.CombatState.CreateCard<VegetaSenzuBean>(owner);
			await CardPileCmd.AddGeneratedCardToCombat(bean, (PileType)2, owner, (CardPilePosition)1);
		}

		public static IEnumerable<CardKeyword> WithBlutz(CardModel card, IEnumerable<CardKeyword> keywords)
		{
			return VegetaEgoCards.WithEgo(card, keywords);
		}

		private static string FileName(CardModel card, string ext)
		{
			return BaseLib.Extensions.StringExtensions.RemovePrefix(((AbstractModel)card).Id.Entry).ToLowerInvariant() + ext;
		}

		public static string CardPortrait(CardModel card)
		{
			string entry = ((AbstractModel)card).Id.Entry;
			string imagePath = ImageHelper.GetImagePath(((int)card.Type == 1) ? "packed/card_portraits/ironclad/strike_ironclad.png" : "packed/card_portraits/ironclad/defend_ironclad.png");
			if (string.IsNullOrEmpty(entry))
			{
				return imagePath;
			}
			string orAdd = CardArt.GetOrAdd(entry, delegate
			{
				string text = CardImagePath(FileName(card, ".png"));
				return (!ResourceLoader.Exists(text, "")) ? "" : text;
			});
			if (orAdd.Length <= 0)
			{
				return imagePath;
			}
			return orAdd;
		}

		public static string ColorlessPortrait(CardModel card)
		{
			string entry = ((AbstractModel)card).Id.Entry;
			string imagePath = ImageHelper.GetImagePath(((int)card.Type == 1) ? "packed/card_portraits/colorless/panic_button.png" : "packed/card_portraits/colorless/jack_of_all_trades.png");
			if (string.IsNullOrEmpty(entry))
			{
				return imagePath;
			}
			string orAdd = ColorlessArt.GetOrAdd(entry, delegate
			{
				string text = CardImagePath(FileName(card, ".png"));
				return (!ResourceLoader.Exists(text, "")) ? "" : text;
			});
			if (orAdd.Length <= 0)
			{
				return imagePath;
			}
			return orAdd;
		}

		public static string BigPortrait(CardModel card)
		{
			string entry = ((AbstractModel)card).Id.Entry;
			if (string.IsNullOrEmpty(entry))
			{
				return card.PortraitPath;
			}
			string orAdd = BigArt.GetOrAdd(entry, delegate
			{
				string text = FramedBigCardImagePath(FileName(card, ".tres"));
				if (ResourceLoader.Exists(text, ""))
				{
					return text;
				}
				string text2 = BigCardImagePath(FileName(card, ".png"));
				return (!ResourceLoader.Exists(text2, "")) ? "" : text2;
			});
			if (orAdd.Length <= 0)
			{
				return card.PortraitPath;
			}
			return orAdd;
		}

		public static bool HasTeammate(CardModel card)
		{
			Player owner = card.Owner;
			ICombatState val = ((owner != null && owner.Creature != null) ? owner.Creature.CombatState : null);
			if (val == null)
			{
				return false;
			}
			foreach (Player player in val.Players)
			{
				if (player != null && player != owner)
				{
					return true;
				}
			}
			return false;
		}

		public static async Task<IEnumerable<CardModel>> DiscardFromHand(PlayerChoiceContext ctx, Player player, int count, AbstractModel source)
		{
			return await CardSelectCmd.FromHandForDiscard(ctx, player, new CardSelectorPrefs(PickFromHand, count), (Func<CardModel, bool>)null, source);
		}

		public static async Task<IEnumerable<CardModel>> PickInHand(PlayerChoiceContext ctx, Player player, int count, AbstractModel source)
		{
			return await CardSelectCmd.FromHand(ctx, player, new CardSelectorPrefs(PickFromHand, count), (Func<CardModel, bool>)null, source);
		}

		public static async Task<IEnumerable<CardModel>> PickInHandRange(PlayerChoiceContext ctx, Player player, int min, int max, AbstractModel source)
		{
			CardSelectorPrefs prefs = new CardSelectorPrefs(PickFromHand, min, max);
			if (min == 0)
			{
				return await CardSelectCmd.FromHandForDiscard(ctx, player, prefs, (Func<CardModel, bool>)null, source);
			}
			return await CardSelectCmd.FromHand(ctx, player, prefs, (Func<CardModel, bool>)null, source);
		}

		public static AudioStream LoadSound(string name)
		{
			return VegetaHookWorks.SoundNamed(name);
		}

		public static AudioStreamPlayer PlayOnce(AudioStream stream, float volumeDb)
		{
			MainLoop mainLoop = Engine.GetMainLoop();
			SceneTree val = (SceneTree)(object)((mainLoop is SceneTree) ? mainLoop : null);
			if (val == null || val.Root == null)
			{
				return null;
			}
			AudioStreamPlayer player = new AudioStreamPlayer();
			player.Bus = VegetaMod.VegetaCode.Helpers.VegetaSoundVolume.BusFor(stream);
			player.Stream = stream;
			player.VolumeDb = 0f;
			((Node)val.Root).AddChild((Node)(object)player, false, (Node.InternalMode)0);
			player.Finished += delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)player))
				{
					((Node)player).QueueFree();
				}
			};
			player.Play(0f);
			return player;
		}

		private static string Under(string folder, string file)
		{
			return folder + file.Replace('\\', '/').Trim('/');
		}

		public static string CardImagePath(string file)
		{
			return Under("Vegeta/Images/Cards/", file);
		}

		public static string BigCardImagePath(string file)
		{
			return Under("Vegeta/Images/Cards/Big/", file);
		}

		public static string FramedBigCardImagePath(string file)
		{
			return Under("Vegeta/Images/Cards/Big/Framed/", file);
		}

		public static string RelicImagePath(string file)
		{
			return Under("Vegeta/Images/Relics/", file);
		}

		public static string BigRelicImagePath(string file)
		{
			return Under("Vegeta/Images/Relics/Big/", file);
		}

		public static string PotionImagePath(string file)
		{
			return Under("Vegeta/Images/Potions/", file);
		}

		public static string PowerImagePath(string file)
		{
			return Under("Vegeta/Images/Powers/", file);
		}

		public static string BigPowerImagePath(string file)
		{
			return Under("Vegeta/Images/Powers/Big/", file);
		}

		static VegetaBasics()
		{
			CardArt = new ConcurrentDictionary<string, string>();
			ColorlessArt = new ConcurrentDictionary<string, string>();
			BigArt = new ConcurrentDictionary<string, string>();
			Sounds = new Dictionary<string, AudioStream>();
			PickFromHand = new LocString("combat_messages", "VEGETAMOD_HAND_SELECT");
		}
	}
}
