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
            { "vegeta_combat_model", new Vector2(0.5943f, 0.2335f) }, { "vegeta_combat_model_majin", new Vector2(0.5511f, 0.5592f) },
            { "vegeta_combat_model_super_saiyan_1", new Vector2(0.5510f, 0.5591f) }, { "vegeta_combat_model_super_vegeta", new Vector2(0.5934f, 0.2343f) },
            { "vegeta_combat_model_super_saiyan_2", new Vector2(0.5545f, 0.5570f) }, { "vegeta_combat_model_super_saiyan_3", new Vector2(0.5298f, 0.4989f) },
            { "vegeta_combat_model_super_saiyan_god", new Vector2(0.5943f, 0.2335f) }, { "vegeta_combat_model_super_saiyan_blue", new Vector2(0.5943f, 0.2335f) },
            { "vegeta_combat_model_super_saiyan_blue_evolved", new Vector2(0.5943f, 0.2335f) }, { "vegeta_combat_model_super_saiyan_4", new Vector2(0.6035f, 0.5280f) },
            { "vegeta_combat_model_ultra_ego", new Vector2(0.5045f, 0.5527f) }, { "vegeta_combat_model_ultra_ego_destroyer", new Vector2(0.4826f, 0.4209f) },
            { "vegeta_combat_model_great_ape", new Vector2(0.81f, 0.39f) }
        };
        private static GradientTexture2D s_glow;
        private static CanvasItemMaterial s_add;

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
                Support(me, Mate(player, restoration), color);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] support pose skipped: " + ex.Message);
            }
        }

        // the teammate the ball goes to: the first other player still standing (Restoration: the first fallen one), or null
        private static Creature Mate(Player owner, bool fallen)
        {
            ICombatState fight = owner.Creature.CombatState;
            if (fight == null) { return null; }
            foreach (Player other in fight.Players)
            {
                if (other == null || other == owner || other.Creature == null) { continue; }
                if (fallen ? other.Creature.IsDead : other.Creature.IsAlive) { return other.Creature; }
            }
            return null;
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
            bool left = mateNode != null && mateNode.VfxSpawnPosition.X < node.VfxSpawnPosition.X;
            string pose = left ? stem + "_support_pose.png" : stem + (ResourceLoader.Exists(stem + "_power_ball_pose.png", "") ? "_power_ball_pose.png" : "_charge_pose.png");
            if (!ResourceLoader.Exists(pose, "")) { return; }
            VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
            // the ball's place on screen: the pose fills the sprite's rect (the same canvas as the standing picture)
            Vector2 f;
            if (!Ball.TryGetValue(name, out f)) { f = new Vector2(0.5f, 0.42f); }
            if (left) { f.X = 1f - f.X; }
            Rect2 rect = model.GetRect();
            Vector2 hand = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * f.X, rect.Size.Y * f.Y));
            Orb(room, model, hand, to, color);
        }

        // the ball, its trail, the ring and the sparkles: one tween over 1.4 s
        private static void Orb(NCombatRoom room, Sprite2D model, Vector2 hand, Vector2 to, Color col)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            if (s_glow == null)
            {
                Gradient g = new Gradient();
                g.SetColor(0, new Color(1f, 1f, 1f, 1f)); g.SetOffset(0, 0f);
                g.SetColor(1, new Color(1f, 1f, 1f, 0f)); g.SetOffset(1, 1f);
                g.AddPoint(0.35f, new Color(1f, 1f, 1f, 0.6f));
                s_glow = new GradientTexture2D();
                s_glow.Gradient = g; s_glow.Fill = GradientTexture2D.FillEnum.Radial;
                s_glow.FillFrom = new Vector2(0.5f, 0.5f); s_glow.FillTo = new Vector2(1f, 0.5f); s_glow.Width = 128; s_glow.Height = 128;
                s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
            }
            float k = Mathf.Abs(model.GlobalScale.Y) / 0.075f;
            Node2D root = new Node2D();
            root.ZIndex = 30;
            layer.AddChild(root);
            Sprite2D orb = Glow(root, col); Sprite2D core = Glow(root, new Color(1f, 1f, 1f)); Sprite2D ring = Glow(root, col);
            Sprite2D[] trail = new Sprite2D[5]; for (int i = 0; i < trail.Length; i++) { trail[i] = Glow(root, col); }
            Sprite2D[] sparks = new Sprite2D[7]; for (int i = 0; i < sparks.Length; i++) { sparks[i] = Glow(root, col); }
            Tween tw = root.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                if (!GodotObject.IsInstanceValid(root)) { return; }
                float size = 0f; Vector2 at = Vector2.Zero;
                for (int i = 0; i < trail.Length; i++) { trail[i].Modulate = Fade(col, 0f); }
                if (u >= 0.05f && u < 0.30f) { at = hand; size = 0.35f + 0.35f * (u - 0.05f) / 0.25f; }
                else if (u >= 0.30f && u < 0.72f)
                {
                    float s = (u - 0.30f) / 0.42f; float e = s * s * (3f - 2f * s);
                    at = Flight(hand, to, e, k); size = 0.7f - 0.15f * e;
                    for (int i = 0; i < trail.Length; i++)
                    {
                        float te = Mathf.Max(0f, e - 0.06f * (i + 1));
                        trail[i].GlobalPosition = Flight(hand, to, te, k); trail[i].Scale = Vector2.One * size * (0.8f - 0.12f * i) * k;
                        trail[i].Modulate = Fade(col, 0.55f - 0.1f * i);
                    }
                }
                orb.Modulate = Fade(col, size > 0f ? 1f : 0f); core.Modulate = Fade(new Color(1f, 1f, 1f), size > 0f ? 1f : 0f);
                if (size > 0f)
                {
                    orb.GlobalPosition = at; orb.Scale = Vector2.One * size * k;
                    core.GlobalPosition = at; core.Scale = Vector2.One * size * 0.4f * k;
                }
                float bt = (u - 0.72f) / 0.45f;
                ring.Modulate = Fade(col, 0f);
                if (bt >= 0f && bt <= 1f)
                {
                    ring.GlobalPosition = to; ring.Scale = new Vector2(1f, 0.85f) * (0.6f + 2f * bt) * k; ring.Modulate = Fade(col, 1f - bt);
                }
                for (int i = 0; i < sparks.Length; i++)
                {
                    float st = (u - 0.74f - i * 0.03f) / 0.5f;
                    sparks[i].Modulate = Fade(col, 0f);
                    if (st < 0f || st > 1f) { continue; }
                    float x = (i - 3f) * 11f;
                    sparks[i].GlobalPosition = to + new Vector2(x, 67.5f - st * 130f - Mathf.Abs(x) * 0.5f) * k;
                    sparks[i].Scale = Vector2.One * 0.18f * k; sparks[i].Modulate = Fade(col, Mathf.Sin(st * Mathf.Pi));
                }
            }), 0f, Length, Length);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.QueueFree(); } })));
        }

        private static Vector2 Flight(Vector2 a, Vector2 b, float e, float k)
        {
            return a.Lerp(b, e) + new Vector2(0f, -60f * k * Mathf.Sin(e * Mathf.Pi));
        }

        private static Color Fade(Color c, float a) { return new Color(c.R, c.G, c.B, a); }

        private static Sprite2D Glow(Node parent, Color col)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = s_glow; s.Material = s_add; s.Modulate = Fade(col, 0f);
            parent.AddChild(s);
            return s;
        }
    }
}
