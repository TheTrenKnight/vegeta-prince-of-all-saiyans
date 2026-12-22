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
        private const float Length = 1.3f;
        private static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
        private static readonly HashSet<string> Cards = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VEGETAMOD-VEGETA_ALIEN_WORLD", "VEGETAMOD-VEGETA_PRINCE_STEP", "VEGETAMOD-VEGETA_SPIRIT_TRAINING", "VEGETAMOD-VEGETA_SLEEP"
        };
        private static GradientTexture2D s_glow;
        private static ImageTexture s_card;
        private static CanvasItemMaterial s_add;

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
            Vector2 f;
            if (!VegetaSupportPose.Ball.TryGetValue(name, out f)) { f = new Vector2(0.5f, 0.42f); }
            Rect2 rect = model.GetRect();
            Vector2 hand = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * f.X, rect.Size.Y * f.Y));
            Cardfan(room, model, hand);
        }

        // the flash, the five cards and their streaks: one tween
        private static void Cardfan(NCombatRoom room, Sprite2D model, Vector2 hand)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            Make();
            float k = Mathf.Abs(model.GlobalScale.Y) / 0.085f;
            Node2D root = new Node2D();
            root.ZIndex = 30;
            layer.AddChild(root);
            // the card hand: the bottom left of the screen, in this layer's space
            Rect2 vis = root.GetViewportRect();
            Vector2 sink = root.ToGlobal(root.GetGlobalTransformWithCanvas().AffineInverse() * new Vector2(40f, vis.Size.Y + 40f));
            Sprite2D flash = Glow(root, Gold);
            Sprite2D[] cards = new Sprite2D[5]; Sprite2D[] trails = new Sprite2D[5];
            Vector2[] spots = new Vector2[5]; float[] tilts = new float[5];
            for (int c = 0; c < 5; c++)
            {
                trails[c] = Glow(root, Gold);
                Sprite2D cs = new Sprite2D(); cs.Texture = s_card; cs.Modulate = new Color(1f, 1f, 1f, 0f); root.AddChild(cs); cards[c] = cs;
                float ang = Mathf.DegToRad(-60f + 30f * c);
                spots[c] = hand + (new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang)) * 62f + new Vector2(0f, -14f)) * k;
                tilts[c] = ang * 0.6f;
            }
            Tween tw = root.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                if (!GodotObject.IsInstanceValid(root)) { return; }
                float ft = (u - 0.05f) / 0.3f;
                flash.Modulate = Fade(Gold, 0f);
                if (ft >= 0f && ft <= 1f) { flash.GlobalPosition = hand; flash.Scale = Vector2.One * (0.3f + 0.5f * ft) * k; flash.Modulate = Fade(Gold, 1f - ft); }
                for (int c = 0; c < 5; c++)
                {
                    Sprite2D cs = cards[c]; Sprite2D tr = trails[c];
                    cs.Modulate = new Color(1f, 1f, 1f, 0f); tr.Modulate = Fade(Gold, 0f);
                    if (u >= 0.10f && u < 0.40f)
                    {
                        float s = (u - 0.10f) / 0.30f; float e = 1f - Mathf.Pow(1f - s, 3f);
                        cs.GlobalPosition = hand.Lerp(spots[c], e); cs.Rotation = Mathf.Lerp(Mathf.Pi * 0.8f * (c % 2 == 0 ? 1f : -1f), tilts[c], e);
                        cs.Scale = Vector2.One * (0.25f + 0.4f * e) * k; cs.Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, s * 3f));
                    }
                    else if (u >= 0.40f && u < 0.70f + c * 0.05f)
                    {
                        cs.GlobalPosition = spots[c] + new Vector2(0f, 2.5f * k * Mathf.Sin(u * 14f + c)); cs.Rotation = tilts[c];
                        cs.Scale = Vector2.One * 0.65f * k; cs.Modulate = new Color(1f, 1f, 1f, 0.85f + 0.15f * Mathf.Sin(u * 20f + c * 1.3f));
                    }
                    else
                    {
                        float s = (u - 0.70f - c * 0.05f) / 0.32f;
                        if (s < 0f || s > 1f) { continue; }
                        float e = s * s;
                        cs.GlobalPosition = spots[c].Lerp(sink, e); cs.Rotation = Mathf.Lerp(tilts[c], -0.6f, e);
                        cs.Scale = Vector2.One * 0.65f * (1f - 0.6f * e) * k; cs.Modulate = new Color(1f, 1f, 1f, 1f - e * 0.7f);
                        tr.GlobalPosition = spots[c].Lerp(sink, Mathf.Max(0f, e - 0.06f)); tr.Scale = Vector2.One * 0.35f * k; tr.Modulate = Fade(Gold, 0.6f * (1f - e));
                    }
                }
            }), 0f, Length, Length);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.QueueFree(); } })));
        }

        private static void Make()
        {
            if (s_glow != null) { return; }
            Gradient g = new Gradient();
            g.SetColor(0, new Color(1f, 1f, 1f, 1f)); g.SetOffset(0, 0f);
            g.SetColor(1, new Color(1f, 1f, 1f, 0f)); g.SetOffset(1, 1f);
            g.AddPoint(0.35f, new Color(1f, 1f, 1f, 0.6f));
            s_glow = new GradientTexture2D();
            s_glow.Gradient = g; s_glow.Fill = GradientTexture2D.FillEnum.Radial;
            s_glow.FillFrom = new Vector2(0.5f, 0.5f); s_glow.FillTo = new Vector2(1f, 0.5f); s_glow.Width = 128; s_glow.Height = 128;
            s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
            // a glowing ki card: pale gold, rounded, a bright edge and a white star in the middle
            const int w = 44, h = 62;
            Image im = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
            im.Fill(new Color(0f, 0f, 0f, 0f));
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Min(x, w - 1 - x), dy = Mathf.Min(y, h - 1 - y), corner = 5f;
                    if (dx < corner && dy < corner && new Vector2(corner - dx, corner - dy).Length() > corner) { continue; }
                    float edge = Mathf.Min(dx, dy);
                    Color c = new Color(1f, 0.93f, 0.62f, 0.92f);
                    if (edge < 3f) { c = new Color(1f, 0.8f, 0.25f, 1f); }
                    else if (edge < 5f) { c = new Color(1f, 0.98f, 0.85f, 1f); }
                    float cx = Mathf.Abs(x - w / 2f), cy = Mathf.Abs(y - h / 2f);
                    if (cx + cy < 9f || (cx < 1.5f && cy < 14f) || (cy < 1.5f && cx < 11f)) { c = new Color(1f, 1f, 1f, 1f); }
                    im.SetPixel(x, y, c);
                }
            }
            s_card = ImageTexture.CreateFromImage(im);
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
