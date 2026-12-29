using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's crash landing at the start of a fight.
    public static class VegetaCrashLanding
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_combat_model";
        private const string Fx = "res://Vegeta/Images/Vfx/crash_";
        private const string Sfx = "res://Vegeta/Audio/sfx/ui/crash_landing.wav";
        private const float DiveAt = 0.28f, Hit = 0.72f, Stand = Hit + 0.84f, End = Hit + 1.95f, MaxWait = 12f;
        private const float Canvas = 300f;

        private sealed class Rock { public Sprite2D S; public float Vx, Vy, Spin, X0, Deep, R, Land; public bool Back; }
        private sealed class Puff { public Sprite2D S; public float Side, R, V, Up, Delay, B, Turn; public bool Back; }

        private sealed class Landing
        {
            public Creature Who;
            public Sprite2D Model, Body, Trail, GroundBack, GroundFront, Shadow, Glow, Flash;
            public Node2D Back, Front;
            public Sprite2D[] Ghosts;
            public Texture2D Fly, Kick, Crouch, Coil, Ready, Seen;
            public Vector2 Feet;
            public float U, Tall, Delay, Loud, Start = -1f;
            public bool Struck, Shown, Over, Scanned;
            public int Order;
            public VegetaLandingScan.Group Group;
            public List<Rock> Rocks = new List<Rock>();
            public List<Puff> Puffs = new List<Puff>();
        }

        // from VegetaCoreHooks.RoomEntered: the room is set up, the screen still black
        public static void Begin(IRunState run, CombatRoom room)
        {
            if (!VegetaMod.VegetaCode.Config.VegetaModConfig.VegetaFlyIn) { return; }
            if (room.IsPreFinished || NGame.Instance == null || NGame.Instance.Transition == null || !NGame.Instance.Transition.InTransition) { return; }
            int n = 0;
            VegetaLandingScan.Group group = new VegetaLandingScan.Group();
            foreach (Player p in ((IPlayerCollection)run).Players)
            {
                Creature c = p == null ? null : p.Creature;
                if (c == null || !VegetaFxKit.IsVegeta(c) || !InBase(c)) { continue; }
                group.Count++;
                Try(c, n++, 0, group);
            }
        }

        private static bool InBase(Creature c) { return !c.IsDead && VegetaSpriteChooser.IdleSprite(c) == Dir + ".png"; }

        private static void Try(Creature c, int order, int tries, VegetaLandingScan.Group group)
        {
            try
            {
                NCreature node = VegetaFxKit.NodeOf(c);
                Sprite2D model = node == null ? null : VegetaFxKit.ModelOf(node);
                if (model != null && model.IsInsideTree()) { Make(c, model, order, group); return; }
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null && tries < 5) { VegetaFrames.AfterTwoFrames(tree, () => Try(c, order, tries + 1, group)); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] crash landing skipped: " + ex.Message); }
        }

        private static void Make(Creature c, Sprite2D model, int order, VegetaLandingScan.Group group)
        {
            Node holder = model.GetParent();
            if (holder == null || model.Texture == null || holder.HasNode("VegetaCrashBack")) { return; }
            Landing a = new Landing { Who = c, Model = model, Order = order, Group = group, Delay = order * 0.16f, Loud = order == 0 ? -3f : -9f };
            a.Fly = Load(Dir + "_frame_dragonthrow_1_reach.png"); a.Kick = Load(Dir + "_frame_divekick_2_leap.png"); a.Crouch = Load(Dir + "_frame_uppercut_1_crouch.png");
            a.Coil = Load(Dir + "_frame_uppercut_2_coil.png"); a.Ready = Load(Dir + "_frame_block_3_recover.png");
            Texture2D trail = Load(Fx + "trail.png"), gb = Load(Fx + "ground_back.png"), gf = Load(Fx + "ground_front.png"), rocks = Load(Fx + "rocks.png"), dust = Load(Fx + "dust.png"), glow = Load(Fx + "glow.png");
            if (a.Fly == null || a.Kick == null || a.Crouch == null || a.Coil == null || a.Ready == null || trail == null || gb == null || gf == null || rocks == null || dust == null || glow == null) { return; }
            Vector2 size = model.Texture.GetSize();
            a.Tall = size.Y * Mathf.Abs(model.Scale.Y); a.U = a.Tall / Canvas;
            Vector2 middle = model.Position + (model.Offset + (model.Centered ? Vector2.Zero : size / 2f)) * model.Scale;
            a.Feet = middle + new Vector2(0f, a.Tall * 0.5f);
            // two layers, one behind and one before his own picture, both at the spot he hits
            Vector2 spot = a.Feet - new Vector2(0f, 9f * a.U);
            a.Back = new Node2D { Name = "VegetaCrashBack", Position = spot, Scale = new Vector2(a.U, a.U), ZIndex = model.ZIndex, ZAsRelative = model.ZAsRelative };
            a.Front = new Node2D { Name = "VegetaCrashFront", Position = spot, Scale = new Vector2(a.U, a.U), ZIndex = model.ZIndex, ZAsRelative = model.ZAsRelative };
            holder.AddChild(a.Back); holder.MoveChild(a.Back, model.GetIndex());
            holder.AddChild(a.Front); holder.MoveChild(a.Front, model.GetIndex() + 1);
            CanvasItemMaterial add = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
            a.Shadow = Piece(a.Back, glow, null); a.Glow = Piece(a.Back, glow, add); a.GroundBack = Piece(a.Back, gb, null);
            System.Random dice = new System.Random(4 + order);   // its own dice: the game's (shared in co-op) are never touched
            for (int i = 0; i < 40; i++)
            {
                Puff p = new Puff { Back = i % 3 == 0, Side = (i % 2 == 0 ? 1f : -1f) * Roll(dice, 0.35f, 1f), R = Roll(dice, 24f, 66f), V = Roll(dice, 170f, 480f), Up = Roll(dice, 4f, 52f), Delay = Roll(dice, 0f, 0.10f), B = Roll(dice, 0.8f, 1.25f), Turn = Roll(dice, -0.5f, 0.5f) };
                p.S = Piece(p.Back ? a.Back : a.Front, dust, null); p.S.Hframes = 2; p.S.Vframes = 2; p.S.Frame = i % 4;
                a.Puffs.Add(p);
            }
            for (int i = 0; i < 46; i++)
            {
                bool back = i % 2 == 0; float side = (i / 2) % 2 == 0 ? 1f : -1f, r = Roll(dice, 5f, 20f);   // those in front fly out to the sides, away from his face
                Rock k = new Rock { Back = back, R = r, Vx = side * (back ? Roll(dice, 40f, 470f) : Roll(dice, 210f, 620f)), Vy = -(back ? Roll(dice, 520f, 1230f) : Roll(dice, 330f, 880f)) * (1.12f - r / 36f), Spin = Roll(dice, -9f, 9f), X0 = side * Roll(dice, 8f, 70f), Deep = back ? Roll(dice, -26f, -6f) : Roll(dice, 2f, 34f) };
                k.Land = -2f * k.Vy / 2100f;
                k.S = Piece(back ? a.Back : a.Front, rocks, null); k.S.Hframes = 4; k.S.Vframes = 2; k.S.Frame = i % 8;
                a.Rocks.Add(k);
            }
            a.Trail = Piece(a.Back, trail, add); a.Trail.Hframes = 2; a.Trail.Vframes = 2;
            a.Ghosts = new Sprite2D[4];
            for (int i = 0; i < 4; i++) { a.Ghosts[i] = Piece(a.Back, a.Fly, add); }
            a.Body = Piece(a.Back, a.Fly, null);
            a.GroundFront = Piece(a.Front, gf, null); a.Front.MoveChild(a.GroundFront, 0);
            a.Flash = Piece(a.Front, glow, add);
            model.Visible = false;
            Tween tw = a.Back.CreateTween();   // goes with his node if the room closes
            tw.TweenMethod(Callable.From<float>(t => Drive(a, t)), 0f, 60f, 60.0);
        }

        private static float Roll(System.Random d, float lo, float hi) { return lo + (hi - lo) * (float)d.NextDouble(); }
        private static Sprite2D Piece(Node2D parent, Texture2D tex, Material mat)
        {
            Sprite2D s = new Sprite2D { Texture = tex, Material = mat, Visible = false, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps };
            parent.AddChild(s);
            return s;
        }

        private static void Drive(Landing a, float now)
        {
            if (a.Over) { return; }
            try
            {
                if (!GodotObject.IsInstanceValid(a.Model) || !GodotObject.IsInstanceValid(a.Front)) { a.Over = true; return; }
                if (a.Start < 0f)
                {
                    NGame game = NGame.Instance;
                    if (now > MaxWait) { Close(a); return; }
                    if (game != null && game.Transition != null && game.Transition.InTransition) { return; }
                    a.Start = now + a.Delay;
                    Sound(a);
                }
                float t = now - a.Start;
                if (t < Hit) { Dive(a, t); return; }
                float s = t - Hit;
                if (!a.Struck) { Strike(a); }
                if (t >= End) { Close(a); return; }
                Landed(a, s);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] crash landing stopped: " + ex.Message); Close(a); }
        }

        private static void Sound(Landing a)
        {
            AudioStream snd = ResourceLoader.Exists(Sfx, "") ? ResourceLoader.Load<AudioStream>(Sfx, null, ResourceLoader.CacheMode.Reuse) : null;
            if (snd == null) { return; }
            AudioStreamPlayer p = new AudioStreamPlayer { Bus = VegetaMod.VegetaCode.Helpers.VegetaSoundVolume.BusFor(snd), Stream = snd, VolumeDb = 0f };
            Node home = a.Model.GetParent(); home.AddChild(p);
            p.Finished += delegate { if (GodotObject.IsInstanceValid(p)) { p.QueueFree(); } };
            Tween tw = p.CreateTween(); tw.TweenInterval(Mathf.Max(0.001f, a.Delay)); tw.TweenCallback(Callable.From(() => p.Play(0f)));
        }

        private static float Smooth(float lo, float hi, float x) { float t = Mathf.Clamp((x - lo) / (hi - lo), 0f, 1f); return t * t * (3f - 2f * t); }

        // his middle on the way in, faster all the way down
        private static readonly Vector2 From = new Vector2(-540f, -800f), To = new Vector2(-46f, -92f);
        private static Vector2 Where(float t) { float k = Mathf.Clamp((t - 0.30f) / (Hit - 0.30f), 0f, 1f); return From + (To - From) * Mathf.Pow(k, 1.35f); }

        // a flying picture: `off` = the middle of his body from the middle of the picture, in picture heights
        private static void Fly(Sprite2D s, Texture2D tex, Vector2 at, float degrees, Vector2 off)
        {
            float k = Canvas / tex.GetSize().Y, turn = Mathf.DegToRad(degrees);
            s.Texture = tex; s.Scale = new Vector2(k, k); s.Rotation = turn; s.Position = at - (off * Canvas).Rotated(turn); s.Visible = true;
        }

        private static void Dive(Landing a, float t)
        {
            float near = Smooth(0.25f, Hit, t);
            a.Shadow.Visible = t > 0.25f; a.Shadow.Modulate = new Color(0f, 0f, 0f, 0.55f * near); a.Shadow.Scale = new Vector2(1.9f + 2.2f * near, 0.38f + 0.44f * near);
            a.Glow.Visible = t > 0.25f; a.Glow.Modulate = new Color(0.35f, 0.6f, 1f, 0.45f * Mathf.Pow(near, 4f)); a.Glow.Scale = new Vector2(4.8f, 1f);
            if (t <= DiveAt) { return; }
            Vector2 way = (To - From).Normalized(), at = Where(t), reach = new Vector2(-0.025f, 0.199f);
            a.Trail.Visible = true; a.Trail.Frame = (int)(t * 26f) % 4; a.Trail.Scale = new Vector2(1f / 1.5f, 1f / 1.5f); a.Trail.Rotation = way.Angle();
            a.Trail.Position = at + way * 78f - (new Vector2(230f, 0f)).Rotated(way.Angle());   // the flame's head sits 230 right of its frame's middle
            for (int i = 0; i < a.Ghosts.Length; i++)
            {
                Fly(a.Ghosts[i], a.Fly, Where(t - (i + 1) * 0.02f), 50f, reach);
                a.Ghosts[i].Modulate = new Color(0.45f, 0.7f, 1f, 0.30f / (i + 1));
            }
            if (t > Hit - 0.115f) { Fly(a.Body, a.Kick, at, 38f, new Vector2(0f, 0.152f)); } else { Fly(a.Body, a.Fly, at, 50f, reach); }
        }

        private static void Strike(Landing a)
        {
            a.Struck = true; a.Seen = a.Model.Texture;
            a.Trail.Visible = false; a.Shadow.Visible = false; a.Glow.Visible = false;
            foreach (Sprite2D g in a.Ghosts) { g.Visible = false; }
            a.GroundBack.Visible = true; a.GroundFront.Visible = true;
            VegetaFxCraft.Feedback(ShakeStrength.Strong, ShakeDuration.Short, false);   // the game's own shake, so its shake setting counts
        }

        private static void Landed(Landing a, float s)
        {
            float fade = 1f - Smooth(1.35f, 1.85f, s), open = Mathf.Min(1f, s / 0.09f); open = 1f - Mathf.Pow(1f - open, 3f);
            float heave = 1f + 0.22f * Mathf.Sin(Mathf.Min(1f, s / 0.2f) * Mathf.Pi);
            a.GroundBack.Scale = new Vector2(0.5f * open, 0.5f * open); a.GroundFront.Scale = new Vector2(0.5f * open, 0.5f * open * heave);
            a.GroundBack.Modulate = new Color(1f, 1f, 1f, fade); a.GroundFront.Modulate = new Color(1f, 1f, 1f, fade);
            Body(a, s);
            Scan(a, s);
            // the flash along the ground
            float f = 1f - s / 0.16f;
            a.Flash.Visible = f > 0f; a.Flash.Modulate = new Color(0.86f, 0.95f, 1f, Mathf.Clamp(f, 0f, 1f)); a.Flash.Scale = new Vector2((120f + 900f * s) / 27f, (46f + 110f * s) / 27f);
            foreach (Puff p in a.Puffs)
            {
                float t = s - p.Delay, life = t <= 0f ? 0f : Smooth(0f, 0.04f, t) * (1f - Smooth(0.18f + 0.25f * p.B, 0.55f + 0.45f * p.B, t));
                p.S.Visible = life > 0.01f; if (!p.S.Visible) { continue; }
                float e = 1f - Mathf.Exp(-t * 3.4f), r = p.R * (0.42f + 0.75f * e) / 88f;
                p.S.Position = new Vector2(p.Side * (34f + p.V * e * 0.95f), -6f - p.Up * e * (1.25f - 0.55f * Mathf.Abs(p.Side)) - 14f * t);
                p.S.Scale = new Vector2(r * 1.1f, r); p.S.Rotation = p.Turn * (1f + t) * p.Side;
                p.S.Modulate = new Color(0.60f * p.B, 0.57f * p.B, 0.48f * p.B, life * (p.Back ? 0.72f : 0.58f));
            }
            foreach (Rock k in a.Rocks)
            {
                float t = Mathf.Min(s, k.Land), x = k.X0 + k.Vx * t, y = k.Vy * t + 1050f * t * t + k.Deep * Mathf.Min(1f, t / k.Land);
                if (s > k.Land) { float b = Mathf.Min(s - k.Land, 0.16f); x += k.Vx * 0.35f * b; y += -70f * b + 440f * b * b; }   // one small hop
                float seen = 1f - Smooth(k.Land + 0.35f, k.Land + 0.75f, s), g = k.Back ? 0.8f : 1f;
                k.S.Visible = seen > 0.01f; k.S.Position = new Vector2(x, y); k.S.Rotation = k.Spin * Mathf.Min(s, k.Land + 0.1f); k.S.Scale = new Vector2(k.R / 38f, k.R / 38f);
                k.S.Modulate = new Color(g, g, g, seen);
            }
        }

        private static float ScanAt(Landing a) { return Mathf.Min(Stand - Hit + 0.06f + 0.16f * (a.Group.Count - 1 - a.Order), 1.85f); }

        private static void Body(Landing a, float s)
        {
            if (a.Shown) { return; }
            if (s >= ScanAt(a) || a.Who.IsDead || a.Model.Texture != a.Seen || VegetaPoseHold.PoseRunning(a.Model) || !InBase(a.Who)) { Show(a); return; }
            Texture2D tex = s < 0.62f ? a.Crouch : (s < 0.72f ? a.Coil : a.Ready);
            float sy = 1f, sx = 1f;
            if (s < 0.30f) { sy = 1f - 0.30f * Mathf.Exp(-s * 13f) * Mathf.Cos(s * 24f); sx = 1f + 0.14f * Mathf.Exp(-s * 13f); }   // the squash of the hit
            else if (s < 0.62f) { sy = 1f + 0.012f * Mathf.Sin(s * 9f); }
            float k = Canvas / tex.GetSize().Y;
            a.Body.Texture = tex; a.Body.Rotation = 0f; a.Body.Scale = new Vector2(k * sx, k * sy); a.Body.Position = new Vector2(0f, 9f - Canvas * 0.5f * sy); a.Body.Visible = true;
        }

        private static void Scan(Landing a, float s)
        {
            if (a.Scanned || s < ScanAt(a)) { return; }
            a.Scanned = true;
            if (!a.Shown || a.Who.IsDead || a.Model.Texture != a.Seen || VegetaPoseHold.PoseRunning(a.Model) || !InBase(a.Who)) { return; }
            VegetaLandingScan.Start(a.Group, a.Who, a.Model);
        }

        private static void Show(Landing a)
        {
            if (a.Shown) { return; }
            a.Shown = true;
            if (GodotObject.IsInstanceValid(a.Model)) { a.Model.Visible = true; }
            if (GodotObject.IsInstanceValid(a.Body)) { a.Body.Visible = false; }
        }

        private static void Close(Landing a)
        {
            a.Over = true;
            Show(a);
            if (GodotObject.IsInstanceValid(a.Front)) { a.Front.QueueFree(); }
            if (GodotObject.IsInstanceValid(a.Back)) { a.Back.QueueFree(); }
        }

        private static Texture2D Load(string path)
        {
            return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
        }
    }
}
