using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Events;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxDirector
	{
		private static Sprite2D ModelOf(Creature c, out NCreatureVisuals visuals)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			NCreature val = ((instance != null) ? instance.GetCreatureNode(c) : null);
			visuals = ((val != null) ? val.Visuals : null);
			if (visuals == null)
			{
				return null;
			}
			return ((Node)visuals).GetNodeOrNull<Sprite2D>((NodePath)("StaticModel"));
		}

		private static bool Is(string id, string other)
		{
			return string.Equals(id, other, StringComparison.OrdinalIgnoreCase);
		}

		private static void Face(Player player, CardPlay cardPlay)
		{
			if (cardPlay.Target != null)
			{
				VegetaFormVisuals.RefreshFacingToTarget(player.Creature, cardPlay.Target);
			}
			else
			{
				VegetaFormVisuals.RefreshFacing(player.Creature);
			}
		}

		public static void CardPlayed(Player player, CardPlay cardPlay)
		{
			Effects(player, cardPlay);
			VegetaCardPoses.AfterCardPlayed(player, cardPlay);
		}

		private static void Effects(Player player, CardPlay cardPlay)
		{
			try
			{
				CardModel val = ((cardPlay != null) ? cardPlay.Card : null);
				if (player == null || player.Creature == null || val == null || val.Owner != player || !VegetaFxKit.IsVegeta(player.Creature))
				{
					return;
				}
				NCreatureVisuals visuals;
				Sprite2D val2 = ModelOf(player.Creature, out visuals);
				if (val2 != null)
				{
					ModelId id = ((AbstractModel)val).Id;
					string text = ((id != (ModelId)null) ? id.Entry : null);
					if (text == "VEGETAMOD-VEGETA_GOD_FINAL_FLASH")
					{
						text = "VEGETAMOD-VEGETA_FINAL_FLASH";
					}
					if ((int)val.Type == 1)
					{
						Attack(player, cardPlay, text, visuals, val2);
					}
					else
					{
						Skill(player, cardPlay, val, text, visuals, val2);
					}
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFxDirector");
			}
		}

		private static void Attack(Player player, CardPlay cardPlay, string id, NCreatureVisuals visuals, Sprite2D model)
		{
			if (VegetaGogetaPunisherDrive.SkipDirector(id))
			{
				return;
			}
			Face(player, cardPlay);
			int punches = VegetaHakaiVfx.RepeatCount(id);
			ValueTuple<Vector2, Vector2> restTransform = VegetaFormVisuals.GetRestTransform(player.Creature);
			bool flag = !string.IsNullOrWhiteSpace(id) && VegetaCombatPresentation.GalickGunPoseCardIds.Contains(id);
			bool flag2 = Is(id, "VEGETAMOD-VEGETA_FINAL_FLASH");
			float zoom = (flag && Is(id, "VEGETAMOD-VEGETA_FINAL_SHINE_ATTACK")) ? 1.12f : 1f;
			VegetaRunUp.Go(id, player.Creature, cardPlay);
			VegetaChargeAndGalickPoses.PoseZoom = zoom;
			if (!flag2)
			{
				VegetaFormRetrieval.Windup(model, punches, restTransform.Item1, restTransform.Item2, zoom, cardPlay);
			}
			ValueTuple<string, string, float> value;
			if (!string.IsNullOrWhiteSpace(id) && VegetaCombatPresentation.SpecialAttackSfxOverrides.TryGetValue(id, out value))
			{
				VegetaFxKit.Play((Node)(object)visuals, value.Item2, value.Item1, value.Item3, true);
				if (Is(value.Item2, "GalickGunSfx"))
				{
					if (flag)
					{
						VegetaChargeAndGalickPoses.GalickSwap(player.Creature, model, cardPlay);
					}
					VegetaChargeAndGalickPoses.GalickBeam(player, cardPlay, (Node)(object)visuals, model);
				}
				else if (Is(id, "VEGETAMOD-VEGETA_BIG_BANG_ATTACK"))
				{
					VegetaHakaiVfx.SwapPose(player.Creature, model, VegetaBigBangPose.For(player.Creature), VegetaBigBangPose.Hold);
					VegetaFxBlast.BigBang(player, cardPlay, (Node)(object)visuals, model, null);
				}
				else if (Is(id, "VEGETAMOD-VEGETA_ENERGY_RINGS"))
				{
					VegetaRapidFireShots.RapidSwap(player.Creature, model, VegetaRapidFirePose.RapidPose(player.Creature), 0.42f);
					VegetaRapidFireShots.RapidShot(player, cardPlay, false);
					VegetaRapidFireShots.RapidShot(player, cardPlay, true);
				}
			}
			else if (!flag2)
			{
				Punch(player, cardPlay, id, visuals, model, punches);
			}
			if (flag2)
			{
				VegetaCombatPresentation.PlayFinalFlashVfx(player, cardPlay, (Node)(object)visuals, model);
			}
		}

		private static void Punch(Player player, CardPlay cardPlay, string id, NCreatureVisuals visuals, Sprite2D model, int punches)
		{
			VegetaFxKit.Play((Node)(object)visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(id), -4f, true);
			float durationSeconds = 0.14f * (float)Math.Max(1, Math.Min(5, punches)) + 0.12f;
			durationSeconds = Math.Max(durationSeconds, VegetaRunUp.Hold(id));   // his fist stays out as long as he is at the enemy
			VegetaHakaiVfx.SwapPose(player.Creature, model, VegetaFormVisuals.ResolveAttackPosePath(player.Creature), durationSeconds);
			VegetaHakaiVfx.ScheduleMelee(model, (Node)(object)visuals, player, cardPlay, punches);
			if (Is(id, "VEGETAMOD-VEGETA_HAKAI"))
			{
				VegetaHakaiVfx.HakaiVfx(player, cardPlay, (Node)(object)visuals, model);
			}
			if (Is(id, "VEGETAMOD-VEGETA_FINAL_EXPLOSION"))
			{
				VegetaFxBlast.FinalExplosion(player, (Node)(object)visuals, model);
			}
			if (Is(id, "VEGETAMOD-VEGETA_FULL_POWER_FINAL_EXPLOSION"))
			{
				VegetaCombatPresentation._full_power_final_explosionCaster = player.Creature;
				VegetaCombatPresentation._full_power_final_explosionCasterModel = model;
			}
		}

		private static void Skill(Player player, CardPlay cardPlay, CardModel card, string id, NCreatureVisuals visuals, Sprite2D model)
		{
			VegetaFinalExplosionVfx.AuraTryPlay(model, player.Creature, id);
			if (Is(id, "VEGETAMOD-VEGETA_SAIBAMEN_GAMES"))
			{
				Face(player, cardPlay);
				VegetaHakaiVfx.SwapPose(player.Creature, model, VegetaFormVisuals.ResolveAttackPosePath(player.Creature), 0.32f);
				VegetaSaibamenVfx.Saibamen(player, cardPlay, (Node)(object)visuals, model, VegetaCombatPresentation.DragonTint);
			}
			if (Is(id, "VEGETAMOD-VEGETA_COUNTER_BLAST"))
			{
				VegetaFxKit.Play((Node)(object)visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(id), -4f, false);
				VegetaCounterBlastVfx.CounterBlast((Node)(object)visuals, model, player, cardPlay);
			}
			if (VegetaSoundPicks.LineDue(player.Creature, id))
			{
				return;
			}
			if (VegetaFxKit.IsGuardCard(card, id))
			{
				VegetaFxKit.Play((Node)(object)visuals, "DefendSfx", "res://Vegeta/Audio/sfx/combat/defend/sfx_defend_a.wav", -5f, true);
				return;
			}
			if (VegetaFxKit.IsChargeCard(card, id))
			{
				VegetaFxKit.Play((Node)(object)visuals, "ChargeSfx", "res://Vegeta/Audio/sfx/combat/charge/sfx_charge_up_a.wav", -4f, true);
				return;
			}
			ValueTuple<string, string> value;
			if (!string.IsNullOrWhiteSpace(id) && VegetaCombatPresentation.SpecialSkillSfxOverrides.TryGetValue(id, out value))
			{
				VegetaFxKit.Play((Node)(object)visuals, value.Item2, value.Item1, Is(id, "VEGETAMOD-VEGETA_BATTLE_ARMOR") ? 0f : (-4f), true);
				return;
			}
			int num = (int)card.Type;
			if ((num == 2 || num == 3) && !VegetaSoundPicks.OwnSound(id))
			{
				VegetaFxKit.Play((Node)(object)visuals, "SkillSfx", "res://Vegeta/Audio/sfx/combat/skill/sfx_skill_generic_a.wav", -5f, true);
			}
		}

		public static void GotHit(Creature creature)
		{
			VegetaVoiceLines.NoteHit(creature);
			VegetaTransformScene.Cut(creature);
			try
			{
				if (creature != null && VegetaFxKit.IsVegeta(creature))
				{
					NCreatureVisuals visuals;
					Sprite2D val = ModelOf(creature, out visuals);
					if (val != null)
					{
						if (creature.IsDead)
						{
							return;
						}
						ValueTuple<Vector2, Vector2> restTransform = VegetaFormVisuals.GetRestTransform(creature);
						VegetaFxMotion.Flinch(val, restTransform.Item1, restTransform.Item2);
						VegetaFxKit.Play((Node)(object)visuals, "HitSfx", "res://Vegeta/Audio/sfx/combat/hit/sfx_hit_light_a.wav", -5f, false);
						VegetaFxMotion.SwapPose(creature, val, VegetaFormVisuals.ResolveHurtPosePath(creature), VegetaHurtTiming.HurtSeconds(creature));
					}
				}
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaFxDirector");
			}
		}
	}
}
