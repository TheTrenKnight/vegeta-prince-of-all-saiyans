using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaTurnEndFix
	{
		private static readonly string[] s_transformCards = new string[5] { "VEGETAMOD-VEGETA_MAJIN", "VEGETAMOD-VEGETA_SUPER_SAIYAN_GOD_TRANSFORM", "VEGETAMOD-VEGETA_ARTIFICIAL_MUTATION", "VEGETAMOD-VEGETA_ULTRA_EGO", "VEGETAMOD-VEGETA_ULTRA_EGO_DESTROYER" };

		private static readonly VegetaAuraForm[] s_transformGoals = new VegetaAuraForm[5]
		{
			VegetaAuraForm.Majin,
			VegetaAuraForm.SuperSaiyanGod,
			VegetaAuraForm.SuperSaiyan4,
			VegetaAuraForm.UltraEgo,
			VegetaAuraForm.UltraEgoDestroyer
		};

		private static readonly string[] s_powerCards = new string[12]
		{
			"VEGETAMOD-VEGETA_MAJIN_ENERGY", "VEGETAMOD-VEGETA_DEFENSIVE_HEAD_MOVEMENT", "VEGETAMOD-VEGETA_HYPER_MODE", "VEGETAMOD-VEGETA_NATURAL_CONFIDENCE", "VEGETAMOD-VEGETA_ZENKAI_BOOST", "VEGETAMOD-VEGETA_DRAGON_BALL_WISH_IMMORTALITY", "VEGETAMOD-VEGETA_FAMILY_OUTING", "VEGETAMOD-VEGETA_ME_VEGETA", "VEGETAMOD-VEGETA_PURE_RAGE", "VEGETAMOD-VEGETA_SADISTIC",
			"VEGETAMOD-VEGETA_INSIGHT_ULTRA_EGO",
			"VEGETAMOD-VEGETA_UNLOCKED_POTENTIAL"
		};

		private static readonly string[] s_chargePoseSkills = new string[20]
		{
			"VEGETAMOD-VEGETA_GRAVITY_TRAINING", "VEGETAMOD-VEGETA_HIGH_CLASS_WARRIOR", "VEGETAMOD-VEGETA_I_AM_THE_HYPE", "VEGETAMOD-VEGETA_POTENTIAL", "VEGETAMOD-VEGETA_ELITE_TRAINING", "VEGETAMOD-VEGETA_SAIYAN_WRATH", "VEGETAMOD-VEGETA_DIVINE_TRAINING", "VEGETAMOD-VEGETA_EGO_CHARGE", "VEGETAMOD-VEGETA_HUMBLING_EXPERIENCE", "VEGETAMOD-VEGETA_SUPER_ELITE",
			"VEGETAMOD-VEGETA_INTENSE_SPARRING", "VEGETAMOD-VEGETA_PRINCES_RAMPAGE", "VEGETAMOD-VEGETA_RELUCTANT_PEACE", "VEGETAMOD-VEGETA_ROAR", "VEGETAMOD-VEGETA_BLACK_STAR_DRAGON_BALLS", "VEGETAMOD-VEGETA_AWAKENING_TO_THE_DIVINE_REALM", "VEGETAMOD-VEGETA_EGO_BOOST", "VEGETAMOD-VEGETA_HYPERBOLIC_TIME_CHAMBER", "VEGETAMOD-VEGETA_MY_BULMA", "VEGETAMOD-VEGETA_POWER_THROUGH_RAGE"
		};

		private static readonly string[] s_chargeCards = new string[5] { "VEGETAMOD-VEGETA_CHARGE_KI", "VEGETAMOD-VEGETA_BORN_A_PRINCE", "VEGETAMOD-VEGETA_GOD_KI", "VEGETAMOD-VEGETA_POWER_BALL", "VEGETAMOD-VEGETA_DRAGON_BALL_WISH_POWER" };

		private static readonly Dictionary<string, ImageTexture> s_round = new Dictionary<string, ImageTexture>();

		private static NoiseTexture2D s_warpNoise;

		public static async Task GoneAtMyTurnEnd(PowerModel power, PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
		{
			if (power.Owner != null && side == power.Owner.Side && participants != null && participants.Contains(power.Owner))
			{
				await PowerCmd.Remove(power);
			}
		}

		public static async Task FadesAtMyTurnEnd(PowerModel power, PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
		{
			if (power.Owner != null && side == power.Owner.Side && participants != null && participants.Contains(power.Owner))
			{
				Flash(power);
				await PowerCmd.Remove(power);
			}
		}

		public static void ApplyScale(Creature creature, bool atOnce = false)
		{
			try
			{
				if (creature == null || NCombatRoom.Instance == null || !VegetaSpriteChooser.IsVegeta(creature))
				{
					return;
				}
				NCreature creatureNode = NCombatRoom.Instance.GetCreatureNode(creature);
				if (creatureNode != null && creatureNode.Visuals != null)
				{
					float num = ((!creature.IsDead && creature.HasPower<VegetaGreatApePower>()) ? 1.5f : 1f);
					if (Math.Abs(creatureNode.Visuals.DefaultScale - num) > 0.01f)
					{
						creatureNode.SetDefaultScaleTo(num, creature.IsDead || atOnce ? 0f : 0.35f);
					}
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Great Ape scale skipped: " + ex.Message);
			}
		}

		public static void AuraCardPlayed(Sprite2D model, Creature c, string cardId)
		{
			try
			{
				if (c != null && ((!(cardId == "VEGETAMOD-VEGETA_CHARGE_KI") && !(cardId == "VEGETAMOD-VEGETA_BORN_A_PRINCE") && !(cardId == "VEGETAMOD-VEGETA_POWER_BALL") && !(cardId == "VEGETAMOD-VEGETA_DRAGON_BALL_WISH_POWER")) || (!c.HasPower<VegetaSuperSaiyanGodPower>() && !VegetaBlueEvolvedRules.BlueOrEvolved(c))))
				{
					VegetaAura.Play(model, c, cardId);
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] charge aura skipped: " + ex.Message);
			}
		}

		public static bool CardFlare(string id, Creature c, out bool transform, out VegetaAuraForm target, out bool waitForForm)
		{
			transform = false;
			waitForForm = false;
			target = VegetaLookCraft.CurrentForm(c);
			if (string.Equals(id, "VEGETAMOD-VEGETA_SUPER_VEGETA", StringComparison.OrdinalIgnoreCase))
			{
				VegetaTransformRules.PlaybackId(id);
				transform = true;
				target = VegetaAuraForm.SuperSaiyan1;
				return true;
			}
			string text = VegetaTransformRules.PlaybackId(id);
			if (string.IsNullOrWhiteSpace(text))
			{
				return false;
			}
			text = text.ToUpperInvariant();
			if (text == "VEGETAMOD-VEGETA_THE_LEGENDARY_SUPER_SAIYAN")
			{
				transform = true;
				VegetaSuperSaiyanPower vegetaSuperSaiyanPower = ((c != null) ? c.GetPower<VegetaSuperSaiyanPower>() : null);
				int val = ((vegetaSuperSaiyanPower != null) ? ((PowerModel)vegetaSuperSaiyanPower).Amount : 0) + 1;
				target = (VegetaAuraForm)(Math.Max(1, Math.Min(val, 3)) + 1);
				return true;
			}
			if (Array.IndexOf(s_powerCards, text) >= 0 || Array.IndexOf(s_chargePoseSkills, text) >= 0)
			{
				return true;
			}
			int num = Array.IndexOf(s_transformCards, text);
			if (num < 0)
			{
				return Array.IndexOf(s_chargeCards, text) >= 0;
			}
			transform = true;
			target = s_transformGoals[num];
			if (text == "VEGETAMOD-VEGETA_SUPER_SAIYAN_GOD_TRANSFORM" && c != null && VegetaGodPride.Stage(c) >= 1)
			{
				target = VegetaAuraForm.SuperSaiyanBlue;
			}
			waitForForm = target == VegetaAuraForm.UltraEgoDestroyer;
			return true;
		}

		private static ImageTexture Round(int size, VegetaFxKit.Paint kind, Color inner, Color outer, float a, float b, float c)
		{
			string key = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}|{11}|{12}|{13}", size, (int)kind, inner.R, inner.G, inner.B, inner.A, outer.R, outer.G, outer.B, outer.A, a, b, c, 0);
			ImageTexture value;
			if (s_round.TryGetValue(key, out value) && value != null && GodotObject.IsInstanceValid((GodotObject)(object)value))
			{
				return value;
			}
			value = VegetaFxCraft.PaintRound(size, (int)kind, inner, outer, a, b, c);
			if (s_round.Count > 256)
			{
				s_round.Clear();
			}
			s_round[key] = value;
			return value;
		}

		public static ImageTexture GlowTexture(int size, Color inner, Color outer)
		{
			return Round(size, VegetaFxKit.Paint.Glow, inner, outer, 0.55f, 3.2f, 0f);
		}

		public static ImageTexture SoftGlowTexture(int size, Color inner, Color outer, float coreBoost, float falloff)
		{
			return Round(size, VegetaFxKit.Paint.Glow, inner, outer, coreBoost, falloff, 0f);
		}

		public static ImageTexture RingTexture(int size, float width, Color inner, Color outer)
		{
			return Round(size, VegetaFxKit.Paint.Ring, inner, outer, width, 0f, 0f);
		}

		public static ShaderMaterial DragonWarp(Sprite2D sprite)
		{
			try
			{
				if (!ResourceLoader.Exists("res://Vegeta/Shaders/vegeta_dragon_warp.gdshader", ""))
				{
					GD.PrintErr("[Vegeta][Vfx] dragon warp shader missing: res://Vegeta/Shaders/vegeta_dragon_warp.gdshader");
					return null;
				}
				Shader val = ResourceLoader.Load<Shader>("res://Vegeta/Shaders/vegeta_dragon_warp.gdshader", (string)null, (ResourceLoader.CacheMode)1);
				if (val == null)
				{
					return null;
				}
				if (s_warpNoise == null || !GodotObject.IsInstanceValid((GodotObject)(object)s_warpNoise))
				{
					FastNoiseLite val2 = new FastNoiseLite();
					val2.NoiseType = (FastNoiseLite.NoiseTypeEnum)1;
					val2.Frequency = 0.02f;
					val2.FractalOctaves = 3;
					s_warpNoise = new NoiseTexture2D();
					s_warpNoise.Width = 256;
					s_warpNoise.Height = 256;
					s_warpNoise.Seamless = true;
					s_warpNoise.Noise = (Noise)(object)val2;
				}
				ShaderMaterial val3 = new ShaderMaterial();
				val3.Shader = val;
				val3.SetShaderParameter((StringName)("noise_tex"), (Variant)((GodotObject)(object)s_warpNoise));
				val3.SetShaderParameter((StringName)("stretch"), (Variant)(1f));
				val3.SetShaderParameter((StringName)("progress"), (Variant)(0f));
				((CanvasItem)sprite).Material = (Material)(object)val3;
				return val3;
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] dragon warp shader failed: " + ex);
				return null;
			}
		}

		public static Task<AttackCommand> PlainHit(CardModel card, PlayerChoiceContext ctx, CardPlay play, Creature target)
		{
			return DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, play).Targeting(target)
				.Execute(ctx);
		}

		public static async Task Prince(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, card.Owner, 1, card);
			await DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, play).TargetingAllOpponents(card.CombatState)
				.WithHitFx((string)null, (string)null, "blunt_attack.mp3")
				.Execute(ctx);
		}

		private static void Flash(PowerModel power)
		{
			VegetaPowerCode.FlashPower(power);
		}
	}
}
