using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's four no-art attacks.
    // - Shine Shot: Power Ball pose; a pale-gold shot with a trail to the target, a small burst.
    // - Ego Blast: Power Ball pose; the orb swells magenta, a bigger shot, a bigger burst and a small shake.
    // - High-Speed Impact: attack pose; see-through afterimages (his own pose) streak to every enemy, an impact star on each.
    // - Great Ape's Destruction: attack pose; five ground shockwaves roll out under all enemies, a flash and a small shake each.
    // The Great Ape (no Power Ball pose) fires the shots from his chest in his attack pose. The mod's generic punch is skipped for
    // these cards (VegetaGogetaPunisherDrive.SkipDirector). Their damage keeps the game's own hit timing, so everything lands by
    // ~0.3 s.
    // Run from VegetaCardPoses, right after VegetaFxDirector.CardPlayed; not on fused Gogeta.
    public static class VegetaNoArtAttacks
    {
        public const string Shine = "VEGETAMOD-VEGETA_SHINE_SHOT";
        public const string Ego = "VEGETAMOD-VEGETA_EGO_BLAST";
        public const string Speed = "VEGETAMOD-VEGETA_HIGH_SPEED_IMPACT";
        public const string Ape = "VEGETAMOD-VEGETA_GREAT_APE_DESTRUCTION";
        private const float Hold = 0.66f;
        private static GradientTexture2D s_glow, s_ring;
        private static CanvasItemMaterial s_add;

        public static bool Handles(string id)
        {
            return id == Shine || id == Ego || id == Speed || id == Ape;
        }

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || id == null || card.Owner != player || !Handles(id)) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me) || me.IsDead) { return; }
                List<Creature> foes = new List<Creature>();
                if (id == Speed || id == Ape)
                {
                    if (card.CombatState != null) { foreach (Creature e in card.CombatState.HittableEnemies) { if (e != null && e.IsAlive) { foes.Add(e); } } }
                }
                else if (cardPlay.Target != null) { foes.Add(cardPlay.Target); }
                Play(me, id, foes);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] no-art attack skipped: " + ex.Message);
            }
        }

        private static void Play(Creature me, string id, List<Creature> foes)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (model == null || !GodotObject.IsInstanceValid(model) || layer == null) { return; }
            string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
            if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
            string stem = attack.Substring(0, attack.Length - "_attack_pose.png".Length);
            string name = stem.Substring(stem.LastIndexOf('/') + 1);
            bool shot = id == Shine || id == Ego;
            string ball = stem + "_power_ball_pose.png";
            bool hasBall = shot && ResourceLoader.Exists(ball, "");
            string pose = hasBall ? ball : attack;
            if (!ResourceLoader.Exists(pose, "")) { return; }
            VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
            Make();
            float k = Mathf.Abs(model.GlobalScale.Y) / 0.085f;
            Rect2 rect = model.GetRect();
            Vector2 feet = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * 0.5f, rect.Size.Y));
            List<Vector2> at = new List<Vector2>();
            foreach (Creature f in foes) { NCreature fn = room.GetCreatureNode(f); if (fn != null) { at.Add(fn.VfxSpawnPosition); } }
            if (at.Count == 0) { at.Add(node.VfxSpawnPosition + new Vector2(model.FlipH ? -400f : 400f, 0f)); }
            Node2D root = new Node2D(); root.ZIndex = 30; layer.AddChild(root);
            Tween tw = root.CreateTween();
            if (shot)
            {
                Vector2 frac;
                if (!hasBall || !VegetaSupportPose.Ball.TryGetValue(name, out frac)) { frac = new Vector2(0.55f, 0.4f); }
                if (model.FlipH) { frac.X = 1f - frac.X; }
                Vector2 hand = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * frac.X, rect.Size.Y * frac.Y));
                Shot(root, tw, hand, at[0], id == Ego, k);
            }
            else if (id == Speed) { Afterimages(root, tw, model, pose, at, k); }
            else { Shockwaves(root, tw, feet, at, k); }
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.QueueFree(); } })));
        }

        private static void Shot(Node2D root, Tween tw, Vector2 hand, Vector2 tgt, bool ego, float k)
        {
            Color col = ego ? new Color(1f, 0.35f, 0.85f) : new Color(1f, 0.9f, 0.55f);
            float big = ego ? 1.6f : 1f, fire = ego ? 0.20f : 0.08f, land = fire + (ego ? 0.18f : 0.22f);
            Sprite2D orb = Glow(root, s_glow), core = Glow(root, s_glow), burst = Glow(root, s_glow);
            Sprite2D[] trail = new Sprite2D[5]; for (int i = 0; i < trail.Length; i++) { trail[i] = Glow(root, s_glow); }
            bool shook = false;
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                orb.Modulate = Fade(col, 0f); core.Modulate = Fade(Colors.White, 0f); burst.Modulate = Fade(col, 0f);
                foreach (Sprite2D t in trail) { t.Modulate = Fade(col, 0f); }
                if (ego && u >= 0.05f && u < fire)
                {
                    float s = (u - 0.05f) / (fire - 0.05f);
                    orb.GlobalPosition = hand; orb.Scale = Vector2.One * (0.2f + 0.5f * s) * k; orb.Modulate = Fade(col, 1f);
                    core.GlobalPosition = hand; core.Scale = orb.Scale * 0.4f; core.Modulate = Fade(Colors.White, 1f);
                }
                if (u >= fire && u < land)
                {
                    float e = (u - fire) / (land - fire);
                    Vector2 p = hand.Lerp(tgt, e);
                    orb.GlobalPosition = p; orb.Scale = new Vector2(0.55f, 0.4f) * big * k; orb.Modulate = Fade(col, 1f);
                    core.GlobalPosition = p; core.Scale = new Vector2(0.22f, 0.16f) * big * k; core.Modulate = Fade(Colors.White, 1f);
                    for (int i = 0; i < trail.Length; i++)
                    {
                        trail[i].GlobalPosition = hand.Lerp(tgt, Mathf.Max(0f, e - 0.07f * (i + 1)));
                        trail[i].Scale = Vector2.One * 0.4f * big * (0.85f - 0.13f * i) * k; trail[i].Modulate = Fade(col, 0.6f - 0.1f * i);
                    }
                }
                float bt = (u - land) / 0.35f;
                if (bt >= 0f && bt <= 1f)
                {
                    burst.GlobalPosition = tgt; burst.Scale = Vector2.One * (0.5f + 1.3f * bt) * big * k; burst.Modulate = Fade(col, 1f - bt);
                    if (ego && !shook) { shook = true; Shake(false); }
                }
            }), 0f, land + 0.36f, land + 0.36f);
        }

        private static void Afterimages(Node2D root, Tween tw, Sprite2D model, string pose, List<Vector2> at, float k)
        {
            Texture2D tex = ResourceLoader.Load<Texture2D>(pose, null, ResourceLoader.CacheMode.Reuse);
            Color col = new Color(1f, 0.9f, 0.45f);
            int n = Math.Min(at.Count, 6);
            Vector2 from = model.GlobalPosition;
            float side = model.FlipH ? 1f : -1f;   // he faces the enemies: the afterimage stops just short of each
            Sprite2D[] ghosts = new Sprite2D[n]; Sprite2D[] stars = new Sprite2D[n];
            for (int i = 0; i < n; i++)
            {
                Sprite2D g = new Sprite2D();
                g.Texture = tex; g.Centered = model.Centered; g.Offset = model.Offset; g.FlipH = model.FlipH; g.Modulate = Fade(col, 0f);
                root.AddChild(g); ghosts[i] = g;
                stars[i] = Glow(root, s_glow);
            }
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                for (int i = 0; i < n; i++)
                {
                    ghosts[i].Modulate = Fade(col, 0f); stars[i].Modulate = Fade(Colors.White, 0f);
                    float st = (u - 0.06f - i * 0.04f) / 0.18f;
                    if (st >= 0f && st <= 1f)
                    {
                        ghosts[i].GlobalScale = model.GlobalScale;
                        ghosts[i].GlobalPosition = from.Lerp(at[i] + new Vector2(60f * k * side, 0f), st);
                        ghosts[i].Modulate = Fade(col, 0.55f * (1f - st * 0.5f));
                    }
                    float it = (u - 0.24f - i * 0.04f) / 0.3f;
                    if (it >= 0f && it <= 1f)
                    {
                        stars[i].GlobalPosition = at[i]; stars[i].Rotation = 0.6f * i;
                        stars[i].Scale = new Vector2(1.1f, 0.5f) * (0.5f + 0.8f * it) * k; stars[i].Modulate = new Color(1f, 0.95f, 0.7f, 1f - it);
                    }
                }
            }), 0f, 0.8f, 0.8f);
        }

        private static void Shockwaves(Node2D root, Tween tw, Vector2 feet, List<Vector2> at, float k)
        {
            float far = feet.X;
            foreach (Vector2 p in at) { if (Mathf.Abs(p.X - feet.X) > Mathf.Abs(far - feet.X)) { far = p.X; } }
            float dir = far >= feet.X ? 1f : -1f;
            float reach = Mathf.Abs(far - feet.X) + 120f * k;
            Sprite2D[] waves = new Sprite2D[5]; for (int i = 0; i < waves.Length; i++) { waves[i] = Glow(root, s_ring); }
            bool[] shook = new bool[5];
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                for (int i = 0; i < waves.Length; i++)
                {
                    waves[i].Modulate = new Color(1f, 0.75f, 0.4f, 0f);
                    float wt = (u - 0.10f - i * 0.12f) / 0.45f;
                    if (wt < 0f || wt > 1f) { continue; }
                    waves[i].GlobalPosition = new Vector2(feet.X + dir * (60f * k + reach * wt), feet.Y - 4f * k);
                    waves[i].Scale = new Vector2(1.4f, 0.32f) * (0.5f + 0.6f * wt) * k;
                    waves[i].Modulate = new Color(1f, 0.75f, 0.4f, 0.9f * (1f - wt * 0.6f));
                    if (!shook[i] && wt > 0.3f) { shook[i] = true; Shake(i == waves.Length - 1); }
                }
            }), 0f, 1.2f, 1.2f);
        }

        private static void Shake(bool strong)
        {
            NGame game = NGame.Instance;
            if (game != null) { game.ScreenShake(strong ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short, 180f); }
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
            rg.SetColor(0, new Color(1f, 1f, 1f, 0f)); rg.SetOffset(0, 0f);
            rg.SetColor(1, new Color(1f, 1f, 1f, 0f)); rg.SetOffset(1, 1f);
            rg.AddPoint(0.7f, new Color(1f, 1f, 1f, 0.15f));
            rg.AddPoint(0.85f, new Color(1f, 1f, 1f, 0.95f));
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
