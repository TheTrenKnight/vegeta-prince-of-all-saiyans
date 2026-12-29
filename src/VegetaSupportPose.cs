using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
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
    // Vegeta's teammate-support pose.
    // Run from VegetaCardPoses, right after VegetaFxDirector.CardPlayed; not on fused Gogeta.
    public static class VegetaSupportPose
    {
        private const float Hold = 0.8f;
        private const float Length = 1.4f;
        private static readonly Color Green = new Color(0.45f, 1f, 0.55f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        private static readonly Dictionary<string, Color> Cards = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
        {
            { "VEGETAMOD-VEGETA_BEST_BUDDIES", Green }, { "VEGETAMOD-VEGETA_DRAGON_BALL_WISH_RESTORATION", Green },
            { "VEGETAMOD-VEGETA_BESTOW_KI", Gold }, { "VEGETAMOD-VEGETA_SAIYAN_SPEECH", Gold }
        };
        // the ki ball in the UNMIRRORED pose, as fractions of the picture; also VegetaCardTrickPose's
        public static readonly Dictionary<string, Vector2> Ball = new Dictionary<string, Vector2>(StringComparer.Ordinal)
        {
            { "vegeta_combat_model", new Vector2(0.5943f, 0.2335f) }, { "vegeta_combat_model_majin", new Vector2(0.5435f, 0.5659f) },
            { "vegeta_combat_model_super_saiyan_1", new Vector2(0.5435f, 0.5659f) }, { "vegeta_combat_model_super_vegeta", new Vector2(0.6177f, 0.2515f) },
            { "vegeta_combat_model_super_saiyan_2", new Vector2(0.5435f, 0.5659f) }, { "vegeta_combat_model_super_saiyan_3", new Vector2(0.5352f, 0.4910f) },
            { "vegeta_combat_model_super_saiyan_god", new Vector2(0.6396f, 0.2285f) }, { "vegeta_combat_model_super_saiyan_blue", new Vector2(0.6616f, 0.2441f) },
            { "vegeta_combat_model_super_saiyan_blue_evolved", new Vector2(0.6592f, 0.2271f) }, { "vegeta_combat_model_super_saiyan_4", new Vector2(0.6138f, 0.5176f) },
            { "vegeta_combat_model_ultra_ego", new Vector2(0.5435f, 0.5659f) }, { "vegeta_combat_model_ultra_ego_destroyer", new Vector2(0.4688f, 0.4346f) },
            { "vegeta_combat_model_great_ape", new Vector2(0.82f, 0.464f) }
        };

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                Color color;
                if (player == null || player.Creature == null || id == null || !Cards.TryGetValue(id, out color) || card.Owner != player) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                bool restoration = string.Equals(id, "VEGETAMOD-VEGETA_DRAGON_BALL_WISH_RESTORATION", StringComparison.OrdinalIgnoreCase);
                if (restoration && Fallen(player)) { return; }      // Restored, once the choice is made
                Creature to = restoration ? null : cardPlay.Target;
                Support(me, to == me ? null : to, color);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] support pose skipped: " + ex.Message);
            }
        }

        // Restoration's choice is made: <revived> = the teammate he brings back, null = he heals himself
        public static void Restored(Creature me, Creature revived)
        {
            try
            {
                if (me == null || !VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                Support(me, revived, Green);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] support pose skipped: " + ex.Message);
            }
        }

        // the choice comes up (VegetaRestorationRules.DeadTeammate)
        private static bool Fallen(Player owner)
        {
            ICombatState fight = owner.Creature.CombatState;
            if (fight == null) { return false; }
            foreach (Player other in fight.Players)
            {
                if (other != null && other != owner && other.Creature != null && other.Creature.IsDead) { return true; }
            }
            return false;
        }

        private static void Support(Creature me, Creature mate, Color color)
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
            NCreature mateNode = mate == null ? null : room.GetCreatureNode(mate);
            Vector2 to = mateNode != null ? mateNode.VfxSpawnPosition : node.VfxSpawnPosition;
            bool left = mateNode != null ? mateNode.VfxSpawnPosition.X < node.VfxSpawnPosition.X : model.FlipH;
            string pose = left != model.FlipH ? stem + "_support_pose.png" : stem + (ResourceLoader.Exists(stem + "_power_ball_pose.png", "") ? "_power_ball_pose.png" : "_charge_pose.png");
            if (!ResourceLoader.Exists(pose, "")) { return; }
            VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
            VegetaPowerBallOrb.Tint(model, color);
            // the ball's place on screen: the pose fills the sprite's rect (the same canvas as the standing picture)
            Vector2 f;
            if (!Ball.TryGetValue(name, out f)) { f = new Vector2(0.5f, 0.42f); }
            if (left) { f.X = 1f - f.X; }
            Rect2 rect = model.GetRect();
            Vector2 hand = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * f.X, rect.Size.Y * f.Y));
            VegetaBallThrow.After(me, model, pose, VegetaBallThrow.ThrowPose(model, pose), 0.28f, Hold - 0.28f);
            Orb(room, model, pose, hand, VegetaBallThrow.Palms(model, pose, hand), to, color, (mateNode ?? node).GlobalPosition.Y);
        }

        private static void Orb(NCombatRoom room, Sprite2D model, string pose, Vector2 hand, Vector2 palms, Vector2 to, Color col, float floor)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            bool own = VegetaPowerBallOrb.Has(pose);
            Node2D mark = null;
            if (own)
            {
                mark = new Node2D(); layer.AddChild(mark); mark.GlobalPosition = hand;
                VegetaPowerBallOrb.Fly(model, pose, mark, 0.28f, 0.72f, 0.8f, col);
                Tween gone = mark.CreateTween(); gone.TweenInterval(Length); gone.TweenCallback(Callable.From(new Action(mark.QueueFree)));
            }
            Color pale = col.Lerp(Colors.White, 0.7f);
            VegetaKiHits.Support(layer, model, hand, palms, to, floor, Length + 0.1f, new Vector3[] { new Vector3(col.R, col.G, col.B), new Vector3(pale.R, pale.G, pale.B) }, own, pose.Contains("great_ape"), mark);
        }
    }
}
