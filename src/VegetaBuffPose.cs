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
    // Vegeta's five no-art Skills.
    // - Ignorance: charge flex; a gold barrier bubble swells around him and pulses twice.
    // - Spiritual Body: charge flex; he turns see-through and flickers in a pale blue glow, two afterimages drift out to his sides.
    // - Beerus's Wisdom: charge flex; a violet glow over him (additive, in front, so a form's drawn aura does not hide it), violet
    //   sparkles rise.
    // - Senzu Bean: charge flex; a green glow over him, green sparkles rise, his sprite tinted green and back.
    // - Wounded Pride: his hurt pose; a red flash on him, a small shake, a dark red pulse at his feet.
    // His sprite's SelfModulate (used by nothing else on him) carries the tint / see-through and is set back to white; the shake
    // moves his Offset by a delta and takes it back.
    public static class VegetaBuffPose
    {
        private const float Hold = 0.7f;
        private static readonly Dictionary<string, string> Cards = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "VEGETAMOD-VEGETA_IGNORANCE", "ignorance" }, { "VEGETAMOD-VEGETA_SPIRITUAL_BODY", "spirit" }, { "VEGETAMOD-VEGETA_BEERUS_WISDOM", "beerus" },
            { "VEGETAMOD-VEGETA_SENZU_BEAN", "senzu" }, { "VEGETAMOD-VEGETA_WOUNDED_PRIDE", "pride" }
        };
        private static GradientTexture2D s_glow, s_ring;
        private static CanvasItemMaterial s_add;

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                string kind;
                if (player == null || player.Creature == null || id == null || !Cards.TryGetValue(id, out kind) || card.Owner != player) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                Buff(me, kind);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] buff pose skipped: " + ex.Message);
            }
        }

        private static void Buff(Creature me, string kind)
        {
            if (me == null || me.IsDead) { return; }
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
            string pose;
            if (kind == "pride") { pose = VegetaFormVisuals.ResolveHurtPosePath(me); }
            else
            {
                string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
                pose = string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal) ? null
                    : attack.Substring(0, attack.Length - "_attack_pose.png".Length) + "_charge_pose.png";
            }
            if (!string.IsNullOrEmpty(pose) && ResourceLoader.Exists(pose, "")) { VegetaHakaiVfx.SwapPose(me, model, pose, Hold); }
            Effect(room, model, kind);
        }

        private static void Effect(NCombatRoom room, Sprite2D model, string kind)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            Make();
            float k = Mathf.Abs(model.GlobalScale.Y) / 0.085f;
            Rect2 rect = model.GetRect();
            Vector2 feet = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * 0.5f, rect.Size.Y));
            Vector2 body = feet + new Vector2(0f, -90f * k);
            Node2D root = new Node2D(); root.ZIndex = 30; layer.AddChild(root);
            Sprite2D glow = Glow(root, s_glow), ring = Glow(root, s_ring);
            Sprite2D[] sparks = new Sprite2D[8]; for (int i = 0; i < sparks.Length; i++) { sparks[i] = Glow(root, s_glow); }
            // the afterimages sit just behind his sprite, in its parent
            Sprite2D[] ghosts = new Sprite2D[kind == "spirit" ? 2 : 0];
            Node parent = model.GetParent();
            for (int i = 0; i < ghosts.Length && parent != null; i++)
            {
                Sprite2D gs = new Sprite2D(); gs.Centered = model.Centered; gs.Modulate = new Color(0.7f, 0.9f, 1f, 0f);
                parent.AddChild(gs); parent.MoveChild(gs, model.GetIndex());
                ghosts[i] = gs;
            }
            Vector2 shaken = Vector2.Zero;
            Tween tw = root.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                if (!GodotObject.IsInstanceValid(root)) { return; }
                bool live = GodotObject.IsInstanceValid(model);
                glow.Modulate = Fade(Colors.White, 0f); ring.Modulate = Fade(Colors.White, 0f);
                for (int i = 0; i < sparks.Length; i++) { sparks[i].Modulate = Fade(Colors.White, 0f); }
                Color self = Colors.White;
                Vector2 shake = Vector2.Zero;
                switch (kind)
                {
                    case "ignorance":
                        {
                            Color col = new Color(1f, 0.85f, 0.35f);
                            float e = Env(u, 0.10f, 0.85f, 0.2f);
                            float grow = Mathf.Clamp((u - 0.10f) / 0.35f, 0f, 1f);
                            float pulse = 1f + 0.06f * Mathf.Sin(Mathf.Clamp(u - 0.45f, 0f, 1f) * Mathf.Tau * 2f);
                            ring.GlobalPosition = body; ring.Scale = new Vector2(0.62f, 0.78f) * (0.5f + 0.5f * grow) * pulse * k;
                            ring.Modulate = Fade(col, 0.9f * e);
                            break;
                        }
                    case "spirit":
                        {
                            Color col = new Color(0.7f, 0.9f, 1f);
                            float e = Env(u, 0.10f, 0.70f, 0.15f);
                            self = new Color(1f, 1f, 1f, 1f - 0.55f * e + 0.08f * e * Mathf.Sin(u * 60f));
                            glow.GlobalPosition = body; glow.Scale = new Vector2(1.3f, 1.7f) * k; glow.Modulate = Fade(col, 0.35f * e);
                            for (int i = 0; i < ghosts.Length; i++)
                            {
                                if (ghosts[i] == null || !GodotObject.IsInstanceValid(ghosts[i]) || !live) { continue; }
                                float d = (i == 0 ? -1f : 1f) * 24f * k * Mathf.Clamp((u - 0.15f) / 0.5f, 0f, 1f);
                                ghosts[i].Texture = model.Texture; ghosts[i].Offset = model.Offset; ghosts[i].FlipH = model.FlipH;
                                ghosts[i].GlobalScale = model.GlobalScale; ghosts[i].GlobalPosition = model.GlobalPosition + new Vector2(d, 0f);
                                ghosts[i].Modulate = Fade(col, 0.35f * e);
                            }
                            break;
                        }
                    case "beerus":
                    case "senzu":
                        {
                            Color col = kind == "beerus" ? new Color(0.72f, 0.4f, 1f) : new Color(0.45f, 1f, 0.5f);
                            float e = Env(u, 0.08f, 0.80f, 0.2f);
                            glow.GlobalPosition = body; glow.Scale = new Vector2(1.3f, 1.7f) * k; glow.Modulate = Fade(col, 0.42f * e);
                            if (kind == "senzu") { self = Colors.White.Lerp(new Color(0.75f, 1.25f, 0.8f), 0.6f * e); }
                            for (int i = 0; i < sparks.Length; i++)
                            {
                                float st = (u - 0.12f - i * 0.06f) / 0.55f;
                                if (st < 0f || st > 1f) { continue; }
                                sparks[i].GlobalPosition = feet + new Vector2(Mathf.Sin(i * 2.4f) * 34f, -10f - st * 150f) * k;
                                sparks[i].Scale = Vector2.One * 0.22f * k; sparks[i].Modulate = Fade(col, Mathf.Sin(st * Mathf.Pi));
                            }
                            break;
                        }
                    case "pride":
                        {
                            float fl = Env(u, 0.05f, 0.12f, 0.12f);
                            self = Colors.White.Lerp(new Color(1.6f, 0.35f, 0.35f), fl);
                            if (u >= 0.05f && u < 0.35f) { shake = new Vector2(Mathf.Sin(u * 90f) * 2.5f, 0f); }
                            float pt = (u - 0.08f) / 0.5f;
                            if (pt >= 0f && pt <= 1f)
                            {
                                ring.GlobalPosition = feet + new Vector2(0f, -4f * k); ring.Scale = new Vector2(0.9f, 0.25f) * (0.3f + 0.9f * pt) * k;
                                ring.Modulate = new Color(0.85f, 0.1f, 0.1f, 0.9f * (1f - pt));
                            }
                            break;
                        }
                }
                if (live)
                {
                    model.SelfModulate = self;
                    // the shake: his offset moved by a delta and taken back (in his sprite's own pixels)
                    Vector2 want = shake / Mathf.Max(0.0001f, Mathf.Abs(model.GlobalScale.Y));
                    model.Offset += want - shaken; shaken = want;
                }
            }), 0.05f, 1.4f, 1.35f);
            tw.TweenCallback(Callable.From(new Action(delegate
            {
                if (GodotObject.IsInstanceValid(model)) { model.SelfModulate = Colors.White; model.Offset -= shaken; }
                foreach (Sprite2D gs in ghosts) { if (gs != null && GodotObject.IsInstanceValid(gs)) { gs.QueueFree(); } }
                if (GodotObject.IsInstanceValid(root)) { root.QueueFree(); }
            })));
        }

        private static float Env(float u, float a, float b, float fade)
        {
            if (u < a || u > b + fade) { return 0f; }
            if (u < a + fade) { return (u - a) / fade; }
            if (u > b) { return 1f - (u - b) / fade; }
            return 1f;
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
            Gradient rg = new Gradient();
            rg.SetColor(0, new Color(1f, 1f, 1f, 0.08f)); rg.SetOffset(0, 0f);
            rg.SetColor(1, new Color(1f, 1f, 1f, 0f)); rg.SetOffset(1, 1f);
            rg.AddPoint(0.72f, new Color(1f, 1f, 1f, 0.18f));
            rg.AddPoint(0.86f, new Color(1f, 1f, 1f, 0.9f));
            s_ring = new GradientTexture2D();
            s_ring.Gradient = rg; s_ring.Fill = GradientTexture2D.FillEnum.Radial;
            s_ring.FillFrom = new Vector2(0.5f, 0.5f); s_ring.FillTo = new Vector2(1f, 0.5f); s_ring.Width = 256; s_ring.Height = 256;
            s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
        }

        private static Color Fade(Color c, float a) { return new Color(c.R, c.G, c.B, a); }

        private static Sprite2D Glow(Node parent, Texture2D tex)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = tex; s.Material = s_add; s.Modulate = new Color(1f, 1f, 1f, 0f);
            parent.AddChild(s);
            return s;
        }
    }
}
