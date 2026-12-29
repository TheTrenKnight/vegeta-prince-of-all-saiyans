using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaPowerBallPose
	{

		public static async Task PowerBallPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Throw(card.Owner);
			await Cmd.CustomScaledWait(0.45f, 1.05f, false, default(CancellationToken));
			CardModel ape = (CardModel)(object)card.CombatState.CreateCard<VegetaGreatApeForm>(card.Owner);
			if (card.IsUpgraded)
			{
				await CardPileCmd.AddGeneratedCardToCombat(ape, (PileType)2, card.Owner, (CardPilePosition)1);
			}
			else
			{
				CardCmd.PreviewCardPileAdd(await CardPileCmd.AddGeneratedCardToCombat(ape, (PileType)1, card.Owner, (CardPilePosition)2), 1.2f, (CardPreviewStyle)1);
			}
		}

		public static void Throw(Player player)
		{
			try
			{
				if (player == null || player.Creature == null || NCombatRoom.Instance == null)
				{
					return;
				}
				NCreature creatureNode = NCombatRoom.Instance.GetCreatureNode(player.Creature);
				if (creatureNode != null && creatureNode.Visuals != null)
				{
					Sprite2D nodeOrNull = ((Node)creatureNode.Visuals).GetNodeOrNull<Sprite2D>((NodePath)("StaticModel"));
					string thrown = null;
					string text = VegetaPoseEventAndVfxFixes.PbProbe(player.Creature);
					bool flag = text == "res://Vegeta/Images/Charui/vegeta_combat_model_attack_pose.png" && ResourceLoader.Exists("res://Vegeta/Images/Charui/vegeta_combat_model_power_ball_pose.png", "");
					SwapToPose(player.Creature, nodeOrNull, flag ? VegetaPoseEventAndVfxFixes.PbLast() : text, flag ? 0.24f : 1.3f);
					if (nodeOrNull != null)
					{
						string shown = flag ? VegetaPoseEventAndVfxFixes.PbLast() : text;
						thrown = VegetaPowerBallOrb.Has(shown) ? shown : null;
						VegetaBallThrow.After(player.Creature, nodeOrNull, shown, VegetaBallThrow.ThrowPose(nodeOrNull, shown), 0.2f, 0.5f);
					}
					float num = ((nodeOrNull != null && nodeOrNull.FlipH) ? (-1f) : 1f);
					Vector2 val;
					if (nodeOrNull != null && nodeOrNull.Texture != null)
					{
						Rect2 rect = nodeOrNull.GetRect();
						float num2 = (flag ? VegetaFrames.PowerBallHandX() : VegetaThrowHand.ThrowHx(player));
						float num3 = (flag ? VegetaFrames.PowerBallHandY() : VegetaThrowHand.ThrowHy(player));
						val = ((Node2D)nodeOrNull).ToGlobal(new Vector2(rect.Position.X + rect.Size.X * (0.5f + num2 * num), rect.Position.Y + rect.Size.Y * num3));
					}
					else
					{
						val = ((Node2D)creatureNode.Visuals).GlobalPosition + new Vector2(60f * num, -260f);
					}
					Node2D val2 = new Node2D();
					((Node)val2).Name = (StringName)("VegetaPowerBallFx");
					((CanvasItem)val2).ZIndex = 30;
					((CanvasItem)val2).ZAsRelative = false;
					((Node)NCombatRoom.Instance).AddChild((Node)(object)val2, false, (Node.InternalMode)0);
					val2.GlobalPosition = Vector2.Zero;
					Transform2D canvasTransform = ((CanvasItem)val2).GetCanvasTransform();
					Vector2 val3 = canvasTransform * val;
					Rect2 viewportRect = ((CanvasItem)val2).GetViewportRect();
					Vector2 size = viewportRect.Size;
					Vector2 val4 = default(Vector2);
					val4 = new Vector2(Mathf.Clamp(val3.X + 160f * num, size.X * 0.12f, size.X * 0.88f), size.Y * 0.14f);
					Vector2 globalPosition = canvasTransform.AffineInverse() * val4;
					CanvasItemMaterial val5 = new CanvasItemMaterial();
					val5.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
					Sprite2D val6 = new Sprite2D();
					val6.Texture = (Texture2D)(object)Glow();
					((CanvasItem)val6).Material = (Material)(object)val5;
					((CanvasItem)val6).Modulate = new Color(0.8f, 0.9f, 1f, 0f);
					((Node2D)val6).Scale = Vector2.One * 0.2f;
					((Node)val2).AddChild((Node)(object)val6, false, (Node.InternalMode)0);
					((Node2D)val6).GlobalPosition = globalPosition;
					Sprite2D val7 = new Sprite2D();
					val7.Texture = (Texture2D)(object)Glow();
					((CanvasItem)val7).Material = (Material)(object)val5;
					((CanvasItem)val7).Modulate = new Color(1f, 1f, 1f, 1f);
					((Node2D)val7).Scale = Vector2.One * 0.04f;
					((Node)val2).AddChild((Node)(object)val7, false, (Node.InternalMode)0);
					((Node2D)val7).GlobalPosition = val;
					if (thrown != null)
					{
						((CanvasItem)val7).Visible = false;
						val6.Texture = (Texture2D)(object)VegetaLookCraft.FinalFlashGlow();   // the same glow in plain white
						val7.Texture = val6.Texture;
						((CanvasItem)val6).Modulate = new Color(1f, 1f, 1f, 0f);
						((Node)val2).CreateTween().TweenCallback(Callable.From((Action)((CanvasItem)val7).Show)).SetDelay(0.2);
						VegetaPowerBallOrb.Fly(nodeOrNull, thrown, val7, 0.2f, 0.84f, 1f, null);
					}
					Tween val8 = ((Node)val2).CreateTween();
					val8.TweenProperty((GodotObject)(object)val7, (NodePath)("scale"), (Variant)(Vector2.One * 0.8f), 0.22).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
					val8.TweenProperty((GodotObject)(object)val7, (NodePath)("global_position:x"), (Variant)(globalPosition.X), 0.5).SetTrans((Tween.TransitionType)0);
					val8.Parallel().TweenProperty((GodotObject)(object)val7, (NodePath)("global_position:y"), (Variant)(globalPosition.Y), 0.5).SetTrans((Tween.TransitionType)4)
						.SetEase((Tween.EaseType)1);
					val8.TweenProperty((GodotObject)(object)val7, (NodePath)("scale"), (Variant)(Vector2.One * 2.6f), 0.24).SetTrans((Tween.TransitionType)10).SetEase((Tween.EaseType)1);
					val8.Parallel().TweenProperty((GodotObject)(object)val6, (NodePath)("scale"), (Variant)(Vector2.One * 5.4f), 0.34).SetTrans((Tween.TransitionType)1)
						.SetEase((Tween.EaseType)1);
					val8.Parallel().TweenProperty((GodotObject)(object)val6, (NodePath)("modulate:a"), (Variant)(0.65f), 0.24);
					val8.TweenProperty((GodotObject)(object)val6, (NodePath)("scale"), (Variant)(Vector2.One * 5f), 0.35).SetTrans((Tween.TransitionType)1);
					val8.TweenProperty((GodotObject)(object)val6, (NodePath)("scale"), (Variant)(Vector2.One * 5.4f), 0.35).SetTrans((Tween.TransitionType)1);
					val8.TweenProperty((GodotObject)(object)val7, (NodePath)("modulate:a"), (Variant)(0f), 0.5);
					val8.Parallel().TweenProperty((GodotObject)(object)val6, (NodePath)("modulate:a"), (Variant)(0f), 0.5);
					val8.TweenCallback(Callable.From((Action)((Node)val2).QueueFree));
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Power Ball throw effect skipped: " + ex.Message);
			}
		}

		private static ImageTexture Glow()
		{
			return VegetaLookCraft.PowerBallThrowGlow();
		}

		private static void SwapToPose(Creature creature, Sprite2D model, string posePath, float seconds)
		{
			try
			{
				if (model == null)
				{
					return;
				}
				VegetaCombatPresentation.TrySwapToPose(creature, model, posePath, seconds);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Power Ball pose skipped: " + ex.Message);
			}
		}
	}
}
