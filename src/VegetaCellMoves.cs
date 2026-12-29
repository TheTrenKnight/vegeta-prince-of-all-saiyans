using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
	public static class VegetaCellMoves
	{
		private enum Blow
		{
			Pressure,
			Finger,
			Cannon,
			Order,
			Barrage,
			Heavy,
			Strike,
			Burst,
			Barrier,
			Kame,
			SolarStart,
			SolarCharge
		}

		public static Task SolarKamehamehaDetonate(CellBoss self, IReadOnlyList<Creature> _)
		{
			return CloseSolar(self, true);
		}

		private static async Task HandOut(CellBoss self, PileType pile)
		{
			foreach (Player player in ((MonsterModel)self).CombatState.Players)
			{
				if (player.Creature.IsAlive)
				{
					List<CardPileAddResult> added = new List<CardPileAddResult>();
					int left = 2;
					while (left-- > 0)
					{
						CardModel card = (CardModel)(object)((MonsterModel)self).CombatState.CreateCard<VegetaKiExhaustion>(player);
						added.Add(await CardPileCmd.AddGeneratedCardToCombat(card, pile, player, (CardPilePosition)1));
					}
					VegetaPileCounts.Show(added);
				}
			}
		}

		private static async Task CloseSolar(CellBoss self, bool detonate)
		{
			if (detonate)
			{
				await Detonate(self, ((MonsterModel)self).Creature);
			}
			await PowerCmd.Remove<CellBeamStrugglePower>(((MonsterModel)self).Creature);
		}

		private static async Task Detonate(CellBoss self, Creature boss)
		{
			foreach (Creature item in self.LivingPlayerCreatures())
			{
				VegetaCellSolarKamehamehaBeam.QueueDetonate(item);
			}
			VegetaCellSolarKamehamehaBeam.ThrowShockwave(boss, new Color(1.5f, 0.35f, 0.05f, 1f), 1.65f);
			WindupBeforeBeam(boss);
			ValueProp blast = (ValueProp)8;
			await VegetaCellSolarKamehamehaBeam.DetonateDamage((PlayerChoiceContext)new ThrowingPlayerChoiceContext(), new List<Creature>(self.LivingPlayerCreatures()), (decimal)CellBoss.SolarKamehamehaDamage, blast, boss);
			CellBossVisuals.PlayHitStop(true);
			await HandOut(self, (PileType)3);
		}

		private static void WindupBeforeBeam(Creature boss)
		{
			SceneTree tree = Engine.GetMainLoop() as SceneTree;
			if (tree == null) { return; }
			tree.CreateTimer(VegetaCellBeamEffects.Lead - 0.35f, false, false, false).Timeout += delegate { if (!boss.IsDead) { CellBossVisuals.PlayHeavyWindup(boss, true); } };
		}

		public static Task FinishFullPowerMove(CellBoss self)
		{
			return VegetaRunAndUiHooks.FinishFullPowerMove(self);
		}

		public static async Task Attack(CellBoss self, int damage, int hits, string hitFx, string fallbackSfx, bool hitVfxAtBase)
		{
			AttackCommand command = Build(self, damage, hits, hitFx, fallbackSfx);
			if (hitVfxAtBase)
			{
				command.WithHitVfxSpawnedAtBase();
			}
			await command.Execute((PlayerChoiceContext)null);
		}

		private static AttackCommand Build(CellBoss self, int damage, int hits, string hitFx, string fallbackSfx)
		{
			AttackCommand val = DamageCmd.Attack((decimal)damage).WithHitCount(hits);
			val = val.FromMonster((MonsterModel)(object)self).WithNoAttackerAnim().WithHitFx((string)null, (string)null, fallbackSfx);
			return val.WithHitVfxNode(ResolveHitVfx(self, hitFx));
		}

		private static string FxPath(int look)
		{
			switch (look)
			{
			case 1:
				return "vfx/vfx_attack_lightning";
			case 2:
				return "vfx/vfx_heavy_blunt";
			case 3:
				return "vfx/vfx_giant_horizontal_slash";
			case 4:
				return "vfx/vfx_starry_impact";
			default:
				return "vfx/vfx_attack_blunt";
			}
		}

		public static Func<Creature, Node2D> ResolveHitVfx(CellBoss self, string vanillaHitFx)
		{
			int num = 4;
			while (num > 0 && FxPath(num) != vanillaHitFx)
			{
				num--;
			}
			KiHitStyle style = KiHitStyle.Fist;
			float size = 1.05f;
			switch (num)
			{
			case 1:
				style = KiHitStyle.Palm;
				break;
			case 2:
				size = 1.45f;
				break;
			case 3:
				style = KiHitStyle.Slash;
				size = 1.55f;
				break;
			case 4:
				style = KiHitStyle.Palm;
				size = 1.7f;
				break;
			}
			return VegetaCombatPresentation.KiHit(style, size, self.PhaseKiColor, -1f);
		}
	}
}
