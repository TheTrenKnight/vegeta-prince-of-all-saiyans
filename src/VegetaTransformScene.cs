using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Presentation
{
    // One scene = two layers drawn over his hidden sprite, his ki aura between them.
    // On the player's own screen it fills the picture; on a teammate's it stays in a soft circle round him.
    internal static class VegetaTransformScene
    {
        private const string Pictures = "res://Vegeta/Images/Charui/vegeta_combat_model";
        private const string Sheet = "res://Vegeta/Images/Vfx/trans_maps.webp";
        internal const string Ape = "great_ape";
        internal const float FromApe = 2.40f;   // Super Saiyan 4 for someone who is the ape already: from the ape on
        private const float MaxWait = 3f, OutEnd = 0.36f, OutCut = 0.12f, OutAura = 0.2f;

        private sealed class Plan
        {
            internal string Name;    // the scene, and the new form's picture
            internal string From;    // the picture its hair drawing was made for
            internal float Swap;     // the aura goes round the new picture from here on
            internal float Hold;     // from here on it looks whether the form is there
            internal float End;      // the lights are out
            internal float Rate;
        }

        private sealed class Run
        {
            internal Plan P;
            internal string Card;
            internal Creature Me;
            internal Sprite2D Real, Him, Back, Front;
            internal ShaderMaterial Bm, Fm;
            internal Node2D Root;
            internal CanvasItem Layer;
            internal VegetaKiAura.Figure Ki;
            internal Texture2D A, B;
            internal string PathB;
            internal string[] RoomB, RoomF;
            internal Vector2 Feet;
            internal float G, Side, T, Held, Clock, Out, OutLength;
            internal ulong Began;
            internal bool Own, Stood, Shook, Leaving, Done, Sounds;
            internal float Seconds;   // the Great Ape's scene: see ApeClock
            internal ImageTexture Warp;
            internal Node2D Howl;     // the Great Ape's sound waves at his roar
        }

        private static readonly Dictionary<Creature, Run> s_runs = new Dictionary<Creature, Run>();
        private static readonly Dictionary<string, Shader> s_code = new Dictionary<string, Shader>();
        private static Texture2D s_maps;
        private static bool s_noMaps;

        // is a scene of <me> (null: of anybody) still on the screen
        internal static bool Runs(Creature me)
        {
            foreach (Run r in s_runs.Values) { if (!r.Done && (me == null || r.Me == me) && r.Root != null && GodotObject.IsInstanceValid(r.Root)) { return true; } }
            return false;
        }

        internal static void ForgetFights() { foreach (Run r in new List<Run>(s_runs.Values)) { Finish(r); } s_runs.Clear(); }

        // ------------------------------------------------------------ which scene
        private static Plan Of(string name)
        {
            switch (name)
            {
                case "super_saiyan_1": return New(name, "", 1.58f, 1.20f, 3.3f, 1.10f);
                case "super_saiyan_2": return New(name, "_super_saiyan_1", 1.45f, 1.30f, 3.8f, 1.20f);
                case "super_saiyan_3": return New(name, "_super_saiyan_2", 2.95f, 1.45f, 4.5f, 1.30f);
                case "super_vegeta": return New(name, "_super_saiyan_1", 1.46f, 1.32f, 4.6f, 1.35f);
                case "super_saiyan_4": return New(name, "", 0f, 2.70f, 5.4f, 1.40f);
                case "majin": return New(name, "", 1.45f, 1.30f, 4.9f, 1.40f);
                case "super_saiyan_god": return New(name, "", 2.02f, 1.60f, 4.1f, 1.25f);
                case "super_saiyan_blue": return New(name, "_super_saiyan_god", 1.95f, 1.50f, 4.3f, 1.25f);
                case "super_saiyan_blue_evolved": return New(name, "_super_saiyan_blue", 1.65f, 1.45f, 4.3f, 1.30f);
                case "ultra_ego": return New(name, "", 1.95f, 1.85f, 4.3f, 1.30f);
                case "ultra_ego_destroyer": return New(name, "_ultra_ego", 2.12f, 1.95f, 4.7f, 1.35f);
                case "gogeta_super_saiyan": return New(name, "_gogeta", 4.10f, 2.85f, 6.9f, 1.75f);
                case "gogeta_blue": return New(name, "_gogeta_super_saiyan", 2.75f, 2.60f, 5.5f, 1.50f);
                case "gogeta_super_saiyan_4": return New(name, "_gogeta", 0f, 1.05f, 4.5f, 1.30f);
                case "vegito_super_saiyan": return New(name, "_vegito", 3.10f, 2.95f, 5.6f, 1.50f);
                case "vegito_blue": return New(name, "_vegito_super_saiyan", 2.80f, 2.70f, 4.9f, 1.40f);
                case "vegito_super_saiyan_4": return New(name, "_vegito", 0f, 1.20f, 4.9f, 1.35f);
                case Ape: return New(name, "", 0f, 4.60f, 7.9f, ApeRate);
                default: return null;
            }
        }

        private const float Roars = 4.67f;      // the ape is there and roars, on the scene's clock
        internal const float ApeRate = 1.40f;   // vegeta_great_ape_moon.wav is cut to it

        private const float OrbThere = 1.00f, IsMoon = 1.28f, Pulses = 1.43f, OrbHangs = 0.60f, Turns = 0.30f, MoonSits = 0.45f;
        private const float ApeLater = OrbHangs + Turns + MoonSits - (Pulses - OrbThere) / ApeRate;

        private static float ApeClock(float s)
        {
            if (s < OrbThere / ApeRate) { return s * ApeRate; }
            s -= OrbThere / ApeRate;
            if (s < OrbHangs) { return OrbThere; }
            s -= OrbHangs;
            if (s < Turns) { return OrbThere + (IsMoon - OrbThere) * s / Turns; }
            s -= Turns;
            if (s < MoonSits) { return IsMoon + (Pulses - IsMoon) * s / MoonSits; }
            return Pulses + (s - MoonSits) * ApeRate;
        }

        private static Plan New(string name, string from, float swap, float hold, float end, float rate)
        {
            Plan p = new Plan();
            p.Name = name; p.From = Pictures + from + ".png"; p.Swap = swap; p.Hold = hold; p.End = end; p.Rate = rate;
            return p;
        }

        // the scene this card leads to for him, as he is now; null: none
        internal static string NameFor(Creature me, string id)
        {
            switch (id == null ? "" : id.ToUpperInvariant())
            {
                case "VEGETAMOD-VEGETA_MAJIN": return "majin";
                case "VEGETAMOD-VEGETA_SUPER_VEGETA": return "super_vegeta";
                case "VEGETAMOD-VEGETA_ARTIFICIAL_MUTATION": return "super_saiyan_4";
                case "VEGETAMOD-VEGETA_ULTRA_EGO": return "ultra_ego";
                case "VEGETAMOD-VEGETA_ULTRA_EGO_DESTROYER": return "ultra_ego_destroyer";
                case "VEGETAMOD-VEGETA_THE_LEGENDARY_SUPER_SAIYAN":
                    VegetaSuperSaiyanPower stage = me.GetPower<VegetaSuperSaiyanPower>();
                    int next = (stage == null ? 0 : ((PowerModel)stage).Amount) + 1;
                    return next > 3 ? null : "super_saiyan_" + next;
                case "VEGETAMOD-VEGETA_SUPER_SAIYAN_GOD_TRANSFORM":
                    int step = VegetaGodPride.Stage(me);
                    return step <= 0 ? "super_saiyan_god" : step == 1 ? "super_saiyan_blue" : step == 2 ? "super_saiyan_blue_evolved" : null;
                case "VEGETAMOD-VEGETA_SUPER_SAIYAN_GOGETA": return "gogeta_super_saiyan";
                case "VEGETAMOD-VEGETA_GOGETA_BLUE": return "gogeta_blue";
                case "VEGETAMOD-VEGETA_SUPER_SAIYAN4_GOGETA": return "gogeta_super_saiyan_4";
                case "VEGETAMOD-VEGETA_SUPER_SAIYAN_VEGITO": return "vegito_super_saiyan";
                case "VEGETAMOD-VEGETA_VEGITO_BLUE": return "vegito_blue";
                case "VEGETAMOD-VEGETA_SUPER_SAIYAN4_VEGITO": return "vegito_super_saiyan_4";
                case Card: return Ape;
                default: return null;
            }
        }

        internal const string Card = "VEGETAMOD-VEGETA_GREAT_APE_FORM";

        internal static float RateOf(string name) { Plan p = name == null ? null : Of(name); return p == null ? 1f : p.Rate; }

        // this card's scene has been running since an earlier frame and goes on when the card is played again (Begin)
        internal static bool GoesOn(Creature me, string id)
        {
            Run r;
            return me != null && s_runs.TryGetValue(me, out r) && !r.Done && !r.Leaving && !r.Stood && r.Card == id && r.Began < Engine.GetProcessFrames();
        }

        internal static bool Begin(Creature me, string id)
        {
            Run r = null;
            try
            {
                if (me == null || me.IsDead || !VegetaFxKit.IsVegeta(me)) { return false; }
                Run old;
                if (s_runs.TryGetValue(me, out old) && !old.Done)
                {
                    if (!old.Leaving && !old.Stood && old.Card == id) { return true; }   // played twice in a row: the one that runs goes on
                    Finish(old);
                }
                string name = NameFor(me, id);
                Plan p = name == null ? null : Of(name);
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D real = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node2D holder = real == null ? null : real.GetParent() as Node2D;
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (p == null || holder == null || !real.IsInsideTree() || !real.Visible || real.Modulate.A < 0.5f || !(layer is CanvasItem) || Maps() == null) { return false; }
                string pathA = VegetaSpriteChooser.IdleSprite(me), pathB = Pictures + "_" + name + ".png";
                if (string.IsNullOrEmpty(pathA) || pathA == pathB || !ResourceLoader.Exists(pathA, "") || !ResourceLoader.Exists(pathB, "")) { return false; }
                bool wasApe = me.HasPower<VegetaGreatApePower>();
                if (wasApe && name != "super_saiyan_4") { return false; }

                r = new Run();
                r.P = p; r.Began = Engine.GetProcessFrames(); r.Card = id; r.Me = me; r.Real = real; r.PathB = pathB; r.Layer = (CanvasItem)layer;
                r.Own = me.Player != null && LocalContext.IsMe(me.Player);
                r.A = ResourceLoader.Load<Texture2D>(pathA, null, ResourceLoader.CacheMode.Reuse);
                r.B = ResourceLoader.Load<Texture2D>(pathB, null, ResourceLoader.CacheMode.Reuse);
                if (r.A == null || r.B == null) { return false; }
                if (wasApe) { r.T = FromApe; }
                (Vector2 spot, Vector2 size) = VegetaFormVisuals.GetRestTransform(me);
                float high = r.A.GetHeight(), grown = Mathf.Abs(holder.GlobalScale.Y) / (wasApe ? VegetaGreatApeVisuals.GiantScale : 1f);
                r.G = high / 1024f / 0.57f * Mathf.Abs(size.Y) * grown;   // one of the scene's units on the screen
                r.Side = holder.GlobalScale.X < 0f != real.FlipH ? -1f : 1f;
                r.Feet = holder.ToGlobal(spot + new Vector2(0f, high * (508f / 1024f) * Mathf.Abs(size.Y)));
                r.RoomB = VegetaTransformScenes.Room(name + "_back", r.Own).Split(';'); r.RoomF = VegetaTransformScenes.Room(name + "_front", r.Own).Split(';');

                r.Root = new Node2D(); r.Root.ZIndex = 30; r.Root.Name = "VegetaTransformScene"; layer.AddChildSafely(r.Root);
                r.Back = Quad(r, "_back", 0, out r.Bm);
                if (name == Ape && r.Bm != null) { r.Bm.SetShaderParameter("moon", MoonSpot(r)); }
                Node2D aura = new Node2D(); r.Root.AddChild(aura, false, Node.InternalMode.Disabled);
                r.Ki = new VegetaKiAura.Figure(aura, false) { Dark = me };
                r.Him = new Sprite2D(); r.Him.Visible = false; r.Him.Texture = r.A; r.Him.FlipH = r.Side < 0f; r.Root.AddChild(r.Him, false, Node.InternalMode.Disabled);
                r.Him.GlobalTransform = new Transform2D(0f, Vector2.One * Mathf.Abs(size.Y) * grown, 0f, holder.ToGlobal(spot));
                if (name == Ape) { r.Howl = VegetaApeHowl.Make(r.Root, 0); }   // over the night and his aura, behind his body
                r.Front = Quad(r, "_front", 1, out r.Fm);   // after the aura: his body and the flashes lie over it
                if (r.Front == null) { r.Root.QueueFreeSafely(); return false; }
                s_runs[me] = r;
                Step(r, 0f);
                if (r.Done) { return false; }
                Hide(real, 0f);
                Tween tw = r.Root.CreateTween();
                Run mine = r;
                tw.TweenMethod(Callable.From<float>(delegate (float x) { float d = Mathf.Clamp(x - mine.Clock, 0f, 0.1f); mine.Clock = x; Step(mine, d); }), 0f, 30f, 30f);
                tw.TweenCallback(Callable.From(new Action(delegate { Finish(mine); })));
                SceneTree tree = Engine.GetMainLoop() as SceneTree;   // his sprite comes back whatever happens
                if (tree != null) { tree.CreateTimer(p.End / p.Rate + MaxWait + 4f, true, false, false).Timeout += delegate { Finish(mine); }; }
                return true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] transformation scene skipped: " + ex.Message);
                if (r != null) { Finish(r); }
                return false;
            }
        }

        // a card of his: whatever runs makes room for it, except the scene that this very card has started
        internal static void CardPlayed(Player player, CardPlay play)
        {
            Run r;
            Creature me = player == null ? null : player.Creature;
            if (me == null || !s_runs.TryGetValue(me, out r)) { return; }
            CardModel card = play == null ? null : play.Card;
            string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
            if (!r.Stood && id != null && id == r.Card) { return; }
            Cut(me);
        }

        internal static void Cut(Creature me)
        {
            Run r;
            if (me == null || !s_runs.TryGetValue(me, out r) || r.Done || r.Leaving) { return; }
            if (me.IsDead) { Finish(r); return; }
            Leave(r, OutCut);
        }

        private static Vector2 MoonSpot(Run r)
        {
            Transform2D view = r.Layer.GetCanvasTransform();
            Vector2 all = r.Layer.GetViewportRect().Size;
            float hand = VegetaFrames.BallPointOf(Pictures + "_power_ball_pose.png").X * 1024f * 0.57f * r.G;
            float x = (view * (r.Feet + new Vector2(hand * r.Side, 0f))).X + 160f * r.Side;
            Vector2 at = view.AffineInverse() * new Vector2(Mathf.Clamp(x, all.X * 0.12f, all.X * 0.88f), all.Y * 0.14f);
            return new Vector2(380f + (at.X - r.Feet.X) / r.G * r.Side * 0.526316f, 738f + (at.Y - r.Feet.Y) / r.G * 0.526316f);
        }

        private static void Hide(Sprite2D s, float a) { s.Modulate = new Color(s.Modulate.R, s.Modulate.G, s.Modulate.B, a); }

        // his own sprite is back at once, under the last picture of the scene, which fades
        private static void Leave(Run r, float seconds)
        {
            r.Leaving = true; r.Out = 0f; r.OutLength = seconds;
            if (GodotObject.IsInstanceValid(r.Real) && r.Real.Modulate.A < 0.01f) { Hide(r.Real, 1f); }
        }

        private static void Finish(Run r)
        {
            if (r == null || r.Done) { return; }
            if (!r.Leaving) { Leave(r, 0f); }
            r.Done = true;
            Run now;
            if (r.Me != null && s_runs.TryGetValue(r.Me, out now) && now == r) { s_runs.Remove(r.Me); }
            if (r.Root != null && GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFreeSafely(); }
        }

        // ------------------------------------------------------------ a frame
        private static void Step(Run r, float dt)
        {
            if (r.Done) { return; }
            try
            {
                if (!GodotObject.IsInstanceValid(r.Root) || !GodotObject.IsInstanceValid(r.Real) || r.Me.IsDead) { Finish(r); return; }
                float fade = 1f, aura = 1f, body = 1f;
                if (r.Leaving)
                {
                    r.Out += dt;
                    if (r.Out >= r.OutLength) { Finish(r); return; }
                    if (r.OutLength > OutAura) { fade = aura = Mathf.Max(0f, 1f - r.Out / OutAura); body = Mathf.Min(1f, (r.OutLength - r.Out) / (r.OutLength - OutAura)); }
                    else { fade = body = 1f - r.Out / r.OutLength; aura = 0f; }
                }
                else
                {
                    float next = r.T + dt * r.P.Rate;
                    if (r.P.Name == Ape)
                    {
                        r.Seconds += dt; next = ApeClock(r.Seconds);
                        if (r.Seconds >= ApeLater && !r.Sounds) { r.Sounds = true; VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(r.Me, "vegeta_great_ape_moon"); }
                    }
                    string shown = r.Real.Texture == null ? null : r.Real.Texture.ResourcePath;
                    if (!r.Stood && next >= r.P.Hold && shown == r.PathB) { r.Stood = true; }
                    else if (!r.Stood && next >= r.P.End) { next = Mathf.Max(r.T, r.P.End - 0.001f); r.Held += dt; if (r.Held > MaxWait) { Leave(r, OutEnd); } }
                    else if (r.Stood && shown != r.PathB) { Leave(r, OutCut); }   // a pose took over
                    if (dt > 0f && !r.Leaving && r.Real.Modulate.A > 0.01f) { Leave(r, OutCut); }   // so did something that shows his sprite itself
                    r.T = next;
                    if (!r.Leaving && r.T >= r.P.End) { Leave(r, OutEnd); }
                }
                if (r.P.Name == Ape && r.T >= Roars && !r.Shook)
                {
                    r.Shook = true;
                    NGame game = NGame.Instance;
                    if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short, 180f); }
                }
                if (r.P.Name == Ape && r.T < 4.80f) { Grow(r, r.T - 0.75f); }
                else if (r.P.Name == "super_saiyan_4" && r.T >= 0.60f && r.T < 2.45f) { Grow(r, 1.12f + (r.T - 0.70f) / 1.64f * 2.8f); }
                if (r.Howl != null)
                {
                    // his lips in his standing picture as the scene draws the ape (1.5 x 0.57 of a 1024 picture, its middle at 512 / 1020 over his feet)
                    Vector2 lips = (VegetaApeHowl.Standing * 0.5f - new Vector2(512f, 1020f)) * 0.57f * VegetaGreatApeVisuals.GiantScale;
                    float unit = r.G * 0.57f * VegetaGreatApeVisuals.GiantScale / (2f * 0.176f);
                    VegetaApeHowl.Show(r.Howl, (r.T - Roars) / ApeRate, 1.5f, new Transform2D(new Vector2(unit * r.Side, 0f), new Vector2(0f, unit), r.Feet + new Vector2(lips.X * r.Side, lips.Y) * r.G), fade);
                }
                Rect2 screen = Screen(r);
                Draw(r, r.Back, r.Bm, r.RoomB, screen, fade);
                Draw(r, r.Front, r.Fm, r.RoomF, screen, body);
                float ki, alpha; Vector3[] colours; float[] god;
                Aura(r, out ki, out alpha, out colours, out god);
                r.Him.Texture = r.T >= r.P.Swap ? r.B : r.A;
                r.Ki.Frame(r.Him, dt, ki, 0f, alpha * aura, colours, god);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] transformation scene frame failed: " + ex.Message);
                Finish(r);
            }
        }

        // what the player sees, in the scene's own units, with a little more for the screen's shaking
        private static Rect2 Screen(Run r)
        {
            Rect2 v = r.Layer.GetCanvasTransform().AffineInverse() * r.Layer.GetViewportRect();
            v = v.Grow(60f);
            float x0 = (v.Position.X - r.Feet.X) / r.G * r.Side, x1 = (v.End.X - r.Feet.X) / r.G * r.Side;
            return new Rect2(320f + Mathf.Min(x0, x1), 618f + (v.Position.Y - r.Feet.Y) / r.G, Mathf.Abs(x1 - x0), v.Size.Y / r.G);
        }

        private static void Draw(Run r, Sprite2D quad, ShaderMaterial m, string[] room, Rect2 screen, float fade)
        {
            if (quad == null) { return; }
            int i = (int)(r.T * 5f);
            string at = i < 0 || i >= room.Length ? "" : room[i];
            Rect2 q = screen;
            if (at != "" && at != "F")
            {
                string[] n = at.Split(' ');
                float x = N(n[0]), y = N(n[1]);
                q = screen.Intersection(new Rect2(x, y, N(n[2]) - x, N(n[3]) - y));
            }
            quad.Visible = at != "" && q.Size.X > 1f && q.Size.Y > 1f;
            if (!quad.Visible) { return; }
            m.SetShaderParameter("t", r.T); m.SetShaderParameter("fade", fade);
            m.SetShaderParameter("view", new Vector4(q.Position.X, q.Position.Y, q.Size.X, q.Size.Y));
            Vector2 mid = q.GetCenter() - new Vector2(320f, 618f);
            quad.GlobalTransform = new Transform2D(new Vector2(q.Size.X * r.G / 4f * r.Side, 0f), new Vector2(0f, q.Size.Y * r.G / 4f), r.Feet + new Vector2(mid.X * r.Side, mid.Y) * r.G);
        }

        private static float N(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        private static Sprite2D Quad(Run r, string layer, int z, out ShaderMaterial m)
        {
            m = null;
            Shader code = Code(r.P.Name + layer);
            if (code == null) { return null; }
            m = new ShaderMaterial(); m.Shader = code;
            m.SetShaderParameter("A", r.A); m.SetShaderParameter("B", r.B); m.SetShaderParameter("maps", Maps());
            m.SetShaderParameter("own", r.Own ? 1f : 0f); m.SetShaderParameter("fits", r.A.ResourcePath == r.P.From ? 1f : 0f);
            if (r.P.Name == Ape || r.P.Name == "super_saiyan_4")
            {
                if (r.Warp == null) { r.Warp = ImageTexture.CreateFromImage(Image.CreateEmpty(Side, 2 * Side, false, Image.Format.Rgbaf)); }
                m.SetShaderParameter("C", ResourceLoader.Load<Texture2D>(Pictures + "_great_ape_taunt_pose.png", null, ResourceLoader.CacheMode.Reuse));
                m.SetShaderParameter("D", ResourceLoader.Load<Texture2D>(Pictures + "_great_ape.png", null, ResourceLoader.CacheMode.Reuse));
                m.SetShaderParameter("warp", r.Warp);
                m.SetShaderParameter("bb", new Vector4(BodyBox.Position.X, BodyBox.Position.Y, BodyBox.Size.X, BodyBox.Size.Y));
                m.SetShaderParameter("hb", new Vector4(HeadBox.Position.X, HeadBox.Position.Y, HeadBox.Size.X, HeadBox.Size.Y));
            }
            Sprite2D s = VegetaChargeOrb.Make("Scene" + layer, m); s.ZIndex = z;
            r.Root.AddChild(s, false, Node.InternalMode.Disabled);
            return s;
        }

        internal static Shader Code(string layer)
        {
            Shader made;
            if (s_code.TryGetValue(layer, out made) && GodotObject.IsInstanceValid(made)) { return made; }
            string text = VegetaTransformScenes.Code(layer);
            if (text == null) { return null; }
            made = new Shader(); made.Code = text;
            return s_code[layer] = made;
        }

        // the hair and growth masks, all in one gray picture
        private static Texture2D Maps()
        {
            if (s_maps != null && GodotObject.IsInstanceValid(s_maps)) { return s_maps; }
            if (s_noMaps) { return null; }
            Image img = new Image();
            byte[] raw = FileAccess.GetFileAsBytes(Sheet);
            if (raw == null || raw.Length == 0 || img.LoadWebpFromBuffer(raw) != Error.Ok) { s_noMaps = true; GD.PrintErr("[Vegeta] transformation scenes: no masks"); return null; }
            img.Convert(Image.Format.L8);
            return s_maps = ImageTexture.CreateFromImage(img);
        }

        private static float S(float a, float b, float x) { float v = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return v * v * (3f - 2f * v); }

        private static void Aura(Run r, out float ki, out float al, out Vector3[] colours, out float[] god)
        {
            float t = r.T, end = r.P.End;
            ki = 0f; al = 0f; colours = VegetaKiAura.Gold; god = null;
            switch (r.P.Name)
            {
                case "super_saiyan_1":
                    float f = 0.9f * Mathf.Exp(-Mathf.Pow((t - 0.5f) / 0.08f, 2f)) + 0.95f * Mathf.Exp(-Mathf.Pow((t - 0.92f) / 0.09f, 2f));
                    ki = 2f + 2.2f * f + 6f * S(1.26f, 1.6f, t) - 3f * S(1.9f, 2.6f, t); al = Mathf.Min(1f, 0.85f * f + S(1.26f, 1.42f, t));
                    break;
                case "super_saiyan_2":
                    if (t >= 1.45f) { ki = 10f - 4f * S(2.4f, 3.4f, t); al = 1f; }
                    break;
                case "super_saiyan_3":
                    ki = 2f + 6f * S(0.4f, 1.7f, t) - 3f * S(3.6f, 4.3f, t); al = S(0.3f, 0.8f, t);
                    break;
                case "super_vegeta":
                    float push = 0.6f * S(0.45f, 0.55f, t) * Mathf.Exp(-Mathf.Max(0f, t - 0.55f) * 4.6f) + 0.8f * S(0.90f, 1.00f, t) * Mathf.Exp(-Mathf.Max(0f, t - 1.00f) * 4.2f);
                    al = Mathf.Min(1f, Mathf.Max(push * 1.25f, S(1.34f, 1.48f, t)));
                    ki = t < 1.36f ? 1.5f + 5f * push : 10f - 5f * S(1.9f, 3.2f, t) + 1.2f * Mathf.Sin(t * 9f) * (1f - S(2.4f, 3.2f, t));
                    break;
                case "majin":
                    if (t < 1.45f) { ki = 2f + 7f * S(0.5f, 1.3f, t); al = S(0.4f, 0.8f, t); }
                    else { ki = 9f - 3f * S(3.8f, 4.6f, t); al = 1f; }
                    break;
                case "super_saiyan_god":
                    colours = VegetaKiAura.God; god = VegetaGodKiAura.Only(0);
                    ki = t < 2.02f ? 1.5f + 4f * S(1.05f, 1.75f, t) : 5.5f - 1.5f * S(2.9f, 3.8f, t); al = S(1.0f, 1.15f, t);
                    break;
                case "super_saiyan_blue":
                    colours = VegetaKiAura.Blue; god = VegetaGodKiAura.Only(1);
                    ki = 7f - 3f * S(3.5f, 4.6f, t); al = S(2.1f, 2.6f, t);
                    break;
                case "super_saiyan_blue_evolved":
                    if (t < 1.65f) { float k = S(0.35f, 0.9f, t); colours = VegetaKiAura.Blue; god = VegetaGodKiAura.Only(1); ki = 4f + 4f * k; al = k * (1f - S(0.9f, 1.2f, t)); }
                    else { colours = VegetaKiAura.Evolved; god = VegetaGodKiAura.Only(2); ki = 9f - 4f * S(3.5f, 4.4f, t); al = t >= 2.55f ? 1f : 0f; }
                    break;
                case "ultra_ego":
                    colours = VegetaKiAura.Ego; god = VegetaGodKiAura.Only(3);
                    ki = 9f - 2f * S(3.6f, 4.4f, t); al = S(2.95f, 3.3f, t);
                    break;
                case "ultra_ego_destroyer":
                    colours = VegetaKiAura.Destroyer; god = VegetaGodKiAura.Only(4);
                    ki = 9f - 4f * S(3.82f, 4.62f, t); al = S(2.62f, 3.12f, t);
                    break;
                case "gogeta_super_saiyan":
                    Flicker(t, 0.34f, 1.25f, 0.5f, out ki, out al);
                    if (t >= 4.10f) { ki = 9f - 4f * S(1.6f, 2.5f, t - 4.10f); al = 1f; }
                    break;
                case "gogeta_blue":
                    colours = VegetaKiAura.Blue; god = VegetaGodKiAura.Only(1);
                    Flicker(t, 0.30f, 1.0f, 0.85f, out ki, out al);
                    if (t >= 2.75f) { ki = 10f - 1.5f * S(1.3f, 1.8f, t - 1.75f) - 2.5f * S(2.4f, 3.3f, t - 1.75f); al = 1f; }
                    break;
                case "vegito_super_saiyan":
                    Flicker(t, 0.55f, 1.35f, 0.85f, out ki, out al);
                    if (t >= 2.30f)
                    {
                        float s = t - 1.75f, up = S(1.1f, 1.35f, s);
                        ki = Mathf.Lerp(ki, 3f + 6.5f * S(1.1f, 1.5f, s) - 3f * S(2.4f, 3.3f, s), up); al = Mathf.Max(al, up);
                    }
                    break;
                case "vegito_blue":
                    colours = VegetaKiAura.Blue; god = VegetaGodKiAura.Only(1);
                    Flicker(t, 0.33f, 1.05f, 0.85f, out ki, out al);
                    if (t >= 2.72f) { ki = 1.5f + 8.5f * Mathf.Pow(Mathf.Clamp((t - 2.72f) / 0.16f, 0f, 1f), 0.6f) - 3.5f * S(1.5f, 2.6f, t - 1.75f); al = 1f; }
                    break;
            }
            float over = S(end - 0.7f, end, t);
            if (al > 0f && over > 0f)
            {
                float has = Mathf.Min(VegetaKiAura.KiOf(r.Me), VegetaKiAura.Most);
                if (has > 0f) { ki = Mathf.Lerp(ki, has, over); } else { al *= 1f - over; }
            }
        }

        // the fusions' hair flickers faster and faster before the change; so does the aura. <wait>: where the scene stands meanwhile, 1.75 s long; <change>: the scene's own time of the change
        private static void Flicker(float t, float wait, float change, float hold, out float ki, out float al)
        {
            ki = 0f; al = 0f;
            float till = wait + 1.75f, s = t < till ? Mathf.Min(t, wait) : t - 1.75f;
            if (s >= change) { return; }
            float k = 0f;
            for (int i = 0; i < 9; i++)
            {
                float b, much, slow;
                switch (i)
                {
                    case 0: b = 0.42f; much = 0.55f; slow = 0.10f; break;
                    case 1: b = 0.70f; much = 0.75f; slow = 0.09f; break;
                    case 2: b = 0.94f; much = 0.90f; slow = 0.09f; break;
                    case 3: b = 1.14f; much = 1f; slow = 0.08f; break;
                    case 4: b = 1.31f; much = 1f; slow = 0.07f; break;
                    case 5: b = 1.46f; much = 1f; slow = 0.07f; break;
                    case 6: b = 1.59f; much = 1f; slow = 0.06f; break;
                    case 7: b = 1.71f; much = 1f; slow = 0.06f; break;
                    default: b = 1.82f; much = 1f; slow = 0.06f; break;
                }
                k = Mathf.Max(k, t >= b ? much * Mathf.Exp(-(t - b) / slow) : much * Mathf.Max(0f, 1f - (b - t) / 0.035f));
            }
            k = Mathf.Min(1f, Mathf.Max(k, S(1.86f, 1.94f, t) * (0.90f + 0.10f * Mathf.Sin(t * 55f))));
            float stays = S(till - 0.1f, till + 0.2f, t) * (1f - S(change - 0.12f, change - 0.02f, s));
            ki = 1.2f + 3.4f * k; al = Mathf.Max(t < till + 0.1f ? 0.85f * k : 0f, hold * stays);
        }

        // ------------------------------------------------------------ the growth into the Great Ape: every marked point of his picture goes to the ape's place, the rest follows
        private const int Side = 33;
        private const float Floor = 618f, Small = 0.57f, Large = 0.855f;
        private static readonly Rect2 BodyBox = new Rect2(-180f, -370f, 1000f, 1020f), HeadBox = new Rect2(60f, -360f, 520f, 640f);

        private sealed class Spot { internal bool Head, Belly, Collar; internal double[] V; internal double[] A, B; }

        private static List<Spot> s_spots;
        private static int s_waist, s_neck;
        private static readonly float[] s_grid = new float[Side * Side * 2 * 4];
        private static readonly byte[] s_bytes = new byte[Side * Side * 2 * 16];

        private static List<Spot> Spots()
        {
            if (s_spots != null) { return s_spots; }
            List<Spot> all = new List<Spot>();
            foreach (string row in VegetaTransformScenes.Points.Split(';'))
            {
                string[] n = row.Split(' ');
                Spot p = new Spot();
                p.Head = "fmhe".Contains(n[0]); p.Belly = n[0] == "b";
                p.V = new double[] { N(n[1]), N(n[2]), N(n[3]), N(n[4]) };
                p.A = new double[] { 320 + (p.V[0] - 512) * Small, Floor + (p.V[1] - 1020) * Small }; p.B = new double[] { 320 + (p.V[2] - 512) * Large, Floor + (p.V[3] - 1020) * Large };
                bool neck = p.V[0] == 526.5 && p.V[1] == 332;
                p.Collar = neck || (p.V[0] == 462.5 && p.V[1] == 290) || (p.V[0] == 592.5 && p.V[1] == 295);
                if (neck) { s_neck = all.Count; }
                if (p.V[0] == 526.5 && p.V[1] == 504) { s_waist = all.Count; }
                all.Add(p);
            }
            return s_spots = all;
        }

        private static double Ss(double a, double b, double x) { double v = Math.Min(1, Math.Max(0, (x - a) / (b - a))); return v * v * (3 - 2 * v); }

        // a push of <k> from <a> on, <l> long, a little too far and back
        private static double Push(double t, double a, double l, double k)
        {
            double u = Math.Min(1, Math.Max(0, (t - a) / l));
            return k * (Ss(0, 1, u) + 0.16 * Math.Sin(Math.PI * u) * (1 - u) * 2 * u);
        }

        private static double Thump(double t, double a) { return t >= a ? Math.Exp(-(t - a) * 7) * Math.Sin(Math.Min((t - a) * 14, Math.PI)) : 0; }

        private static double Pulse(double t, double a, double k) { return t > a - 0.03 ? k * Math.Exp(-(t - a) * 8.5) * Ss(a - 0.03, a + 0.03, t) : 0; }

        private static void Grow(Run r, double t)
        {
            t = Math.Min(Math.Max(t, 0), 3.92);
            List<Spot> all = Spots();
            double th = 0;
            foreach (double b in new double[] { 0.7, 1.35, 2.05, 2.75, 3.25, 3.6 }) { th += Pulse(t, b, 1) + Pulse(t, b + 0.17, 0.7); }
            double g = Push(t, 1.33, 0.3, 0.34) + Push(t, 2.03, 0.3, 0.33) + Push(t, 2.73, 0.3, 0.33), kh = 0.2 * Ss(1.34, 1.6, t) + 0.8 * Push(t, 2.02, 0.25, 1);
            double sw = 0.05 * (Thump(t, 1.35) + Thump(t, 2.05) + Thump(t, 2.75)) + 0.018 * Math.Min(th, 1), low = 1 - 0.085 * Ss(3.68, 3.90, t);
            Spot waist = all[s_waist], neck = all[s_neck];
            double[] w = { waist.A[0] + (waist.B[0] - waist.A[0]) * g, waist.A[1] + (waist.B[1] - waist.A[1]) * g };
            double[][] at = new double[all.Count][];
            for (int i = 0; i < all.Count; i++)
            {
                Spot p = all[i]; at[i] = new double[2];
                for (int k = 0; k < 2; k++)
                {
                    at[i][k] = p.A[k] + (p.B[k] - p.A[k]) * g;
                    if (p.Belly) { double a = p.A[k] - waist.A[k], b = p.B[k] - waist.B[k]; at[i][k] = w[k] + (a + (b - a) * g) * (1 + (k == 1 ? 0.35 : 1) * sw); }
                }
            }
            double[] n = { at[s_neck][0], at[s_neck][1] };
            double q = Large / Small, up = 1 + (q - 1) * g;
            for (int i = 0; i < all.Count; i++)
            {
                Spot p = all[i];
                if (p.Head) { for (int k = 0; k < 2; k++) { double a = p.A[k] - neck.A[k], b = (p.B[k] - neck.B[k]) / q; at[i][k] = n[k] + (a + (b - a) * kh) * up; } }
                at[i][1] = Floor + (at[i][1] - Floor) * low;
            }
            List<double[]> x = new List<double[]>(), v = new List<double[]>(), xh = new List<double[]>(), vh = new List<double[]>();
            for (int i = 0; i < all.Count; i++)
            {
                if (!all[i].Head) { x.Add(at[i]); v.Add(all[i].V); }
                if (all[i].Head || all[i].Collar) { xh.Add(at[i]); vh.Add(all[i].V); }
            }
            for (int i = 0; i < 4; i++)   // far outside nothing moves
            {
                double fx = i % 2 == 0 ? -900 : 1540, fy = i < 2 ? -1100 : 1400;
                x.Add(new double[] { fx, fy });
                v.Add(new double[] { (fx - 320) / Small + 512, (fy - Floor) / Small + 1020, (fx - 320) / Large + 512, (fy - Floor) / Large + 1020 });
            }
            Fill(x, Plate(x, v), BodyBox, 0); Fill(xh, Plate(xh, vh), HeadBox, Side * Side);
            Buffer.BlockCopy(s_grid, 0, s_bytes, 0, s_bytes.Length);
            r.Warp.Update(Image.CreateFromData(Side, 2 * Side, false, Image.Format.Rgbaf, s_bytes));
        }

        // thin plate: weights that take every x to its v
        private static double[][] Plate(List<double[]> x, List<double[]> v)
        {
            int n = x.Count, m = n + 3;
            double[][] a = new double[m][];
            for (int i = 0; i < m; i++)
            {
                a[i] = new double[m + 4];
                for (int j = 0; j < m; j++)
                {
                    if (i < n && j < n)
                    {
                        double dx = x[i][0] - x[j][0], dy = x[i][1] - x[j][1], d = dx * dx + dy * dy;
                        a[i][j] = i == j ? 0.4 : 0.5 * d * Math.Log(d + 1e-9);
                    }
                    else if (i < n) { a[i][j] = j == n ? 1 : x[i][j - n - 1]; }
                    else if (j < n) { a[i][j] = i == n ? 1 : x[j][i - n - 1]; }
                }
                if (i < n) { for (int k = 0; k < 4; k++) { a[i][m + k] = v[i][k]; } }
            }
            for (int i = 0; i < m; i++)
            {
                int p = i;
                for (int j = i + 1; j < m; j++) { if (Math.Abs(a[j][i]) > Math.Abs(a[p][i])) { p = j; } }
                double[] keep = a[i]; a[i] = a[p]; a[p] = keep;
                for (int j = i + 1; j < m; j++)
                {
                    double f = a[j][i] / a[i][i];
                    if (f != 0) { for (int k = i; k < m + 4; k++) { a[j][k] -= f * a[i][k]; } }
                }
            }
            double[][] w = new double[m][];
            for (int i = m - 1; i >= 0; i--)
            {
                w[i] = new double[4];
                for (int k = 0; k < 4; k++)
                {
                    double s = a[i][m + k];
                    for (int j = i + 1; j < m; j++) { s -= a[i][j] * w[j][k]; }
                    w[i][k] = s / a[i][i];
                }
            }
            return w;
        }

        private static void Fill(List<double[]> x, double[][] w, Rect2 box, int from)
        {
            int n = x.Count;
            for (int row = 0; row < Side; row++)
            {
                for (int col = 0; col < Side; col++)
                {
                    double px = box.Position.X + box.Size.X * col / (Side - 1), py = box.Position.Y + box.Size.Y * row / (Side - 1);
                    double a = w[n][0] + w[n + 1][0] * px + w[n + 2][0] * py, b = w[n][1] + w[n + 1][1] * px + w[n + 2][1] * py;
                    double c = w[n][2] + w[n + 1][2] * px + w[n + 2][2] * py, d = w[n][3] + w[n + 1][3] * px + w[n + 2][3] * py;
                    for (int i = 0; i < n; i++)
                    {
                        double dx = px - x[i][0], dy = py - x[i][1], e = dx * dx + dy * dy, f = 0.5 * e * Math.Log(e + 1e-9);
                        a += f * w[i][0]; b += f * w[i][1]; c += f * w[i][2]; d += f * w[i][3];
                    }
                    int at = (from + row * Side + col) * 4;
                    s_grid[at] = (float)a; s_grid[at + 1] = (float)b; s_grid[at + 2] = (float)c; s_grid[at + 3] = (float)d;
                }
            }
        }
    }
}
