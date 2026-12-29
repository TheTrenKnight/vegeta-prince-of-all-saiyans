using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaPoseEventAndVfxFixes
	{
		private sealed class PodSound
		{
			private readonly VegetaPodIntro.Session _session;

			private readonly Node _parent;

			private readonly SceneTree _tree;

			private readonly ulong _startMs;

			private AudioStreamPlayer _whoosh;

			private bool _whooshDone;

			private bool _crashDone;

			private bool _fading;

			public PodSound(VegetaPodIntro.Session session, Node parent, SceneTree tree)
			{
				_session = session;
				_parent = parent;
				_tree = tree;
				_startMs = Time.GetTicksMsec();
			}

			public void Start()
			{
				_tree.ProcessFrame += Tick;
			}

			private void Stop()
			{
				_tree.ProcessFrame -= Tick;
			}

			private void Tick()
			{
				try
				{
					float num = _session.Clock;
					bool flag = _session.Skipping;
					bool flag2 = _session.Finished;
					if (flag || (flag2 && num < 3f))
					{
						FadeWhoosh();
						Stop();
						return;
					}
					if (!_whooshDone && num >= 0.3f)
					{
						_whooshDone = true;
						_whoosh = Play("res://Vegeta/Audio/sfx/ui/pod_whoosh.wav", -2f);
					}
					if (!_crashDone && num >= 3f)
					{
						_crashDone = true;
						Play("res://Vegeta/Audio/sfx/ui/pod_crash.wav", 0f);
					}
					if ((_whooshDone && _crashDone) || flag2 || Time.GetTicksMsec() - _startMs > 12000)
					{
						Stop();
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] pod intro sound stopped: " + ex.Message);
					Stop();
				}
			}

			private void FadeWhoosh()
			{
				if (!_fading && _whoosh != null && GodotObject.IsInstanceValid((GodotObject)(object)_whoosh))
				{
					_fading = true;
					AudioStreamPlayer whoosh = _whoosh;
					Tween val = ((Node)whoosh).CreateTween();
					val.TweenProperty((GodotObject)(object)whoosh, (NodePath)("volume_db"), (Variant)(-60f), 0.25);
					val.TweenCallback(Callable.From((Action)((Node)whoosh).QueueFree));
				}
			}

			private AudioStreamPlayer Play(string path, float volumeDb)
			{
				AudioStream val = ResourceLoader.Load<AudioStream>(path, (string)null, (ResourceLoader.CacheMode)1);
				if (val == null || !GodotObject.IsInstanceValid((GodotObject)(object)_parent))
				{
					return null;
				}
				AudioStreamPlayer p = new AudioStreamPlayer();
				p.Bus = VegetaMod.VegetaCode.Helpers.VegetaSoundVolume.BusFor(val);
				p.Stream = val;
				p.VolumeDb = 0f;
				_parent.AddChild((Node)(object)p, false, (Node.InternalMode)0);
				p.Finished += delegate
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)p))
					{
						((Node)p).QueueFree();
					}
				};
				p.Play(0f);
				return p;
			}
		}

		private const string DirtyFireworksId = "VEGETAMOD-VEGETA_DIRTY_FIREWORKS";

		private static string s_pbPose = "res://Vegeta/Images/Charui/vegeta_combat_model_power_ball_pose.png";

		public static ulong s_dfUntilMs;

		public static void Bump(Sprite2D staticModel, string posePath, float durationSeconds)
		{
			VegetaPoseHold.Bump(staticModel, posePath, durationSeconds);
		}

		public static void RestoreIfLatest(Sprite2D staticModel, bool crossfade)
		{
			VegetaPoseHold.RestoreIfLatest(staticModel, crossfade);
		}

		public static string PbProbe(Creature creature)
		{
			string text = VegetaFormVisuals.ResolveAttackPosePath(creature);
			s_pbPose = "res://Vegeta/Images/Charui/vegeta_combat_model_power_ball_pose.png";
			try
			{
				if (!string.IsNullOrEmpty(text) && text != "res://Vegeta/Images/Charui/vegeta_combat_model_attack_pose.png" && text.EndsWith("_attack_pose.png", StringComparison.Ordinal))
				{
					string text2 = text.Substring(0, text.Length - "_attack_pose.png".Length) + "_power_ball_pose.png";
					if (ResourceLoader.Exists(text2, ""))
					{
						s_pbPose = text2;
						return "res://Vegeta/Images/Charui/vegeta_combat_model_attack_pose.png";
					}
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaPoseEventAndVfxFixes");
			}
			return text;
		}

		public static string PbLast()
		{
			return s_pbPose;
		}

		public static string IconOverride(PowerModel power, bool big)
		{
			return VegetaGodPride.IconOverride(power, big);
		}

		public static void ScheduleMelee(Sprite2D staticModel, Node visualsRoot, Player player, CardPlay cardPlay, int repeatCount)
		{
			VegetaFormRetrieval.ScheduleMelee(staticModel, visualsRoot, player, cardPlay, repeatCount);
		}

		public static void MeleeImpact(Creature enemy, float side)
		{
			VegetaFxPunch.Impact(enemy, side);
		}

		public static void CellAura(Creature creature, bool on, Color color)
		{
			try
			{
				CellVfxKit.EnsureDarkAura(creature, on, color);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Cell] dark aura skipped: " + ex.Message);
			}
			VegetaCellLightning.Set(creature, on);   // Super Perfect Cell's live bolts
		}

		public static async Task KorinTakeout(EventModel ev)
		{
			Player owner = ev.Owner;
			await PlayerCmd.LoseGold(50m, owner, (GoldLossType)1);
			CardModel card = ((ICardScope)owner.RunState).CreateCard((CardModel)(object)ModelDb.Card<VegetaSenzuBean>(), owner);
			await AddShown(card, owner, (AbstractModel)(object)ev);
			Finish(ev, "TAKEOUT");
		}

		public static async Task RitualImmortality(EventModel ev)
		{
			Player owner = ev.Owner;
			IReadOnlyList<CardModel> cards = PileTypeExtensions.GetPile((PileType)6, owner).Cards;
			List<CardModel> down = cards.Where((CardModel c) => c.IsUpgraded).ToList();
			if (down.Count > 0)
			{
				await DowngradeShown(ev.Rng.NextItem<CardModel>((IEnumerable<CardModel>)down));
			}
			CardModel card = ((ICardScope)owner.RunState).CreateCard((CardModel)(object)ModelDb.Card<VegetaDragonBallWishImmortality>(), owner);
			await AddShown(card, owner, (AbstractModel)(object)ev);
			Finish(ev, "AMBITIONS_OF_IMMORTALITY");
		}

		public static async Task SaibamenObtained(RelicModel relic)
		{
			Player owner = relic.Owner;
			if (owner != null)
			{
				relic.Flash();
				CardModel card = ((ICardScope)owner.RunState).CreateCard((CardModel)(object)ModelDb.Card<VegetaSaibamenGames>(), owner);
				CardPileAddResult result = await CardPileCmd.Add(card, owner.Deck, (CardPilePosition)1, (AbstractModel)(object)relic, false);
				CardCmd.Upgrade(card, (CardPreviewStyle)0);
				owner.Deck.InvokeCardAddFinished();
				CardCmd.PreviewCardPileAdd(result, 2f, (CardPreviewStyle)1);
			}
		}

		private static async Task AddShown(CardModel card, Player owner, AbstractModel source)
		{
			CardPileAddResult result = await CardPileCmd.Add(card, owner.Deck, (CardPilePosition)1, source, false);
			owner.Deck.InvokeCardAddFinished();
			CardCmd.PreviewCardPileAdd(result, 2f, (CardPreviewStyle)1);
		}

		private static async Task DowngradeShown(CardModel card)
		{
			CardCmd.Downgrade(card);
			CardCmd.Preview(card, 1.2f, (CardPreviewStyle)2);
			await Cmd.CustomScaledWait(0.3f, 0.5f, false, default(CancellationToken));
		}

		private static void Finish(EventModel ev, string page)
		{
			VegetaMod.VegetaCode.Events.VegetaEventModel.Of(ev).FinishOn(page);
		}

		public static void PodSfx(object session, Node parent)
		{
			try
			{
				VegetaPodIntro.Session pod = session as VegetaPodIntro.Session;
				if (pod != null && parent != null && ResourceLoader.Exists("res://Vegeta/Audio/sfx/ui/pod_whoosh.wav", "") && ResourceLoader.Exists("res://Vegeta/Audio/sfx/ui/pod_crash.wav", ""))
				{
					SceneTree tree = parent.GetTree();
					if (tree != null)
					{
						new PodSound(pod, parent, tree).Start();
					}
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] pod intro sound skipped: " + ex.Message);
			}
		}
	}
}
