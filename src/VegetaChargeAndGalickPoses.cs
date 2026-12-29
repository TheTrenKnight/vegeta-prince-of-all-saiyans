using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaChargeAndGalickPoses
	{

		private const string FireSuffix = "_galick_gun_pose.png";

		private const string EvolvedFire = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved_galick_gun_pose.png";

		private const string Ssj4Fire = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_4_galick_gun_pose.png";

		private static readonly Dictionary<ulong, string> s_pending = new Dictionary<ulong, string>();

		// the game resets the fight: the old fight's sprites are let go
		public static void ForgetSprites()
		{
			s_pending.Clear();
			if (VegetaCombatPresentation.GalickGunPoseOriginalTextures != null) { VegetaCombatPresentation.GalickGunPoseOriginalTextures.Clear(); }
			if (VegetaCombatPresentation.GalickGunPoseOriginalPositions != null) { VegetaCombatPresentation.GalickGunPoseOriginalPositions.Clear(); }
			if (VegetaCombatPresentation.GalickGunPoseOriginalScales != null) { VegetaCombatPresentation.GalickGunPoseOriginalScales.Clear(); }
		}

		public static float PoseZoom = 1f;

		private static bool IsChargeCard(CardModel card)
		{
			if (card == null || ((AbstractModel)card).Id == (ModelId)null)
			{
				return false;
			}
			string entry = ((AbstractModel)card).Id.Entry;
			if (!string.Equals(entry, "VEGETAMOD-VEGETA_GALICK_GUN", StringComparison.OrdinalIgnoreCase))
			{
				return string.Equals(entry, "VEGETAMOD-VEGETA_FATHER_SON_GALICK_GUN", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}

		public static string ChargePath(Creature creature, out string firePath)
		{
			firePath = null;
			try
			{
				if (creature == null || creature.IsDead)
				{
					return null;
				}
				string text = VegetaFormVisuals.ResolveGalickGunPosePath(creature);
				if (string.IsNullOrEmpty(text) || !text.EndsWith("_galick_gun_pose.png", StringComparison.Ordinal))
				{
					return null;
				}
				string text2 = text.Substring(0, text.Length - "_galick_gun_pose.png".Length) + "_galick_gun_charge_pose.png";
				if (!ResourceLoader.Exists(text2, "") || !ResourceLoader.Exists(text, ""))
				{
					return null;
				}
				firePath = text;
				return text2;
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaChargeAndGalickPoses");
				return null;
			}
		}

		public static AttackCommand FromCard(AttackCommand command, CardModel card, CardPlay cardPlay)
		{
			AttackCommand val = command.FromVegetaCard(card, cardPlay);
			try
			{
				string firePath;
				if (IsChargeCard(card) && card.Owner != null && ChargePath(card.Owner.Creature, out firePath) != null)
				{
					val = val.WithWaitBeforeHit(0.75f, 0.75f);
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Galick charge wait skipped: " + ex.Message);
			}
			return val;
		}

		public static void GalickSwap(Creature creature, Sprite2D model, CardPlay cardPlay)
		{
			try
			{
				string firePath = null;
				string text = ((model != null && cardPlay != null && IsChargeCard(cardPlay.Card)) ? ChargePath(creature, out firePath) : null);
				if (text != null)
				{
					Texture2D val = ResourceLoader.Load<Texture2D>(text, (string)null, (ResourceLoader.CacheMode)1);
					if (val != null && Remember(creature, model))
					{
						Do("CrossfadeTexture", () => VegetaCombatPresentation.CrossfadeTexture(model, val, 0.1f));
						VegetaPoseHold.Bump(model, null, 1.6f);
						s_pending[((GodotObject)model).GetInstanceId()] = firePath;
						VegetaChargeOrb.Show(model, text);
						return;
					}
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Galick charge pose skipped: " + ex.Message);
			}
			VegetaSsj4ShineBeams.GalickSwap(creature, model, cardPlay);
		}

		public static void GalickBeam(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D model)
		{
			string fire = null;
			if (model != null && s_pending.TryGetValue(((GodotObject)model).GetInstanceId(), out fire))
			{
				s_pending.Remove(((GodotObject)model).GetInstanceId());
			}
			SceneTree val = ((model != null) ? ((Node)model).GetTree() : null);
			if (fire == null || val == null)
			{
				VegetaSsj4ShineBeams.GalickBeam(player, cardPlay, visualsRoot, model);
				return;
			}
			val.CreateTimer(0.75, true, false, false).Timeout += delegate
			{
				Fire(player, cardPlay, visualsRoot, model, fire);
			};
		}

		private static void Fire(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D model, string fire)
		{
			try
			{
				if (model == null || !GodotObject.IsInstanceValid((GodotObject)(object)model))
				{
					return;
				}
				string text = fire.Substring(0, fire.Length - "_galick_gun_pose.png".Length) + "_galick_gun_charge_pose.png";
				bool flag = model.Texture != null && ((Resource)model.Texture).ResourcePath == text;
				Texture2D tex = (flag ? ResourceLoader.Load<Texture2D>(fire, (string)null, (ResourceLoader.CacheMode)1) : null);
				if (tex != null)
				{
					Do("CrossfadeTexture", () => VegetaCombatPresentation.CrossfadeTexture(model, tex, 0.08f));
				}
				if (visualsRoot != null && GodotObject.IsInstanceValid((GodotObject)(object)visualsRoot))
				{
					Do("TryPlayGalickGunBeamVfx", () => VegetaCombatPresentation.TryPlayGalickGunBeamVfx(player, cardPlay, visualsRoot, model));
				}
				if (!flag)
				{
					return;
				}
				SceneTree tree = ((Node)model).GetTree();
				if (tree != null)
				{
					tree.CreateTimer(0.8999999761581421, true, false, false).Timeout += delegate
					{
						Restore(model, tex);
					};
				}
				else
				{
					Restore(model, tex);
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Galick fire failed: " + ex.Message);
				Restore(model, null);
			}
		}

		private static void Restore(Sprite2D model, Texture2D fireTex)
		{
			if (model != null && GodotObject.IsInstanceValid((GodotObject)(object)model) && (fireTex == null || model.Texture == fireTex))
			{
				Do("TryRestoreFromGalickGunPose", () => VegetaCombatPresentation.TryRestoreFromGalickGunPose(model, true));
			}
		}

		private static bool Remember(Creature creature, Sprite2D model)
		{
			IDictionary<ulong, Texture2D> dictionary = VegetaCombatPresentation.GalickGunPoseOriginalTextures;
			IDictionary<ulong, Vector2> dictionary2 = VegetaCombatPresentation.GalickGunPoseOriginalPositions;
			IDictionary<ulong, Vector2> dictionary3 = VegetaCombatPresentation.GalickGunPoseOriginalScales;
			if (dictionary == null || dictionary2 == null || dictionary3 == null)
			{
				GD.PrintErr("[Vegeta][Vfx] Galick pose dictionaries not found");
				return false;
			}
			ulong instanceId = ((GodotObject)model).GetInstanceId();
			if (!dictionary.ContainsKey(instanceId))
			{
				dictionary[instanceId] = model.Texture;
			}
			if (!dictionary3.ContainsKey(instanceId))
			{
				ValueTuple<Vector2, Vector2> restTransform = VegetaFormVisuals.GetRestTransform(creature);
				dictionary2[instanceId] = restTransform.Item1;
				dictionary3[instanceId] = restTransform.Item2;
			}
			((Node2D)model).Scale = dictionary3[instanceId];
			return true;
		}

		public static bool TryOrigin(Sprite2D staticModel, Creature caster, out Vector2 origin)
		{
			return VegetaFrames.TryOrigin(staticModel, caster, out origin);
		}

		private static void Do(string name, Action call)
		{
			try
			{
				call();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Galick helper " + name + " skipped: " + ex.Message);
			}
		}

	}
}
