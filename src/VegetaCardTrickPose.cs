using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's card-trick pose for Alien World, Prince's Step, Spirit Training and Sleep.
    public static class VegetaCardTrickPose
    {
        private const float Hold = 0.8f;
        private static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
        private static readonly HashSet<string> Cards = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VEGETAMOD-VEGETA_ALIEN_WORLD", "VEGETAMOD-VEGETA_PRINCE_STEP", "VEGETAMOD-VEGETA_SPIRIT_TRAINING", "VEGETAMOD-VEGETA_SLEEP"
        };

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || id == null || !Cards.Contains(id) || card.Owner != player) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                Trick(me);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] card-trick pose skipped: " + ex.Message);
            }
        }

        private static void Trick(Creature me)
        {
            if (me == null || me.IsDead) { return; }
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
            string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
            if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
            string stem = attack.Substring(0, attack.Length - "_attack_pose.png".Length);
            string name = stem.Substring(stem.LastIndexOf('/') + 1);
            string pose = stem + (ResourceLoader.Exists(stem + "_power_ball_pose.png", "") ? "_power_ball_pose.png" : "_charge_pose.png");
            if (!ResourceLoader.Exists(pose, "")) { return; }
            VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
            VegetaPowerBallOrb.Tint(model, Gold);
            Vector2 f;
            if (!VegetaSupportPose.Ball.TryGetValue(name, out f)) { f = new Vector2(0.5f, 0.42f); }
            if (model.FlipH) { f.X = 1f - f.X; }
            Rect2 rect = model.GetRect();
            Vector2 hand = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * f.X, rect.Size.Y * f.Y));
            VegetaBallThrow.After(me, model, pose, VegetaBallThrow.OpenHandsPose(pose), 0.12f, Hold - 0.12f);
            Cardfan(room, model, hand, VegetaPowerBallOrb.Has(pose));
        }

        private static void Cardfan(NCombatRoom room, Sprite2D model, Vector2 hand, bool held)
        {
            CanvasItem canvas = room == null ? null : (Node)room.CombatVfxContainer as CanvasItem;
            if (canvas == null) { return; }
            // the card hand: the bottom left of the screen
            Rect2 vis = canvas.GetViewportRect();
            Vector2 sink = canvas.GetGlobalTransform() * (canvas.GetGlobalTransformWithCanvas().AffineInverse() * new Vector2(40f, vis.Size.Y + 40f));
            VegetaKiBuffs.Cards(canvas, model, hand, sink, held);
        }
    }
}
