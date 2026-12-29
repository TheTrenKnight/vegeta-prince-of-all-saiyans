using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Powers
{
    // Vegito's Strike punch.
    // Frames: res://Vegeta/Images/Charui/vegeta_combat_model_frame_<vegito|vegito_ssj|vegito_ssj4|vegito_blue>_punch_<1..5>.png on
    // his sprite's canvas.
    public static class VegetaVegitoPunch
    {
        public const float HitAt = 0.11f;     // the lunge's forward peak
        public const float Length = 0.54f;
        private const string Frames = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_";
        private const float SafetyNet = 2.5f;
        private const string HiddenMeta = "vegeta_vegito_punch_hidden";
        private const string KeepMeta = "vegeta_fused_aura_keep";   // VegetaFusedAura.KeepMeta
        private static long s_token;

        private sealed class Run
        {
            public Sprite2D Real, Copy;
            public Texture2D[] Pics;
            public Vector2 Rest, RestScale;
            public float Facing, K;
            public bool Done;
            public long Token;
        }

        private static readonly Dictionary<Creature, Run> s_runs = new Dictionary<Creature, Run>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_runs.Clear(); }

        private static string Form(Creature c)
        {
            if (c.HasPower<VegetaSuperSaiyan4GogetaPower>()) { return "vegito_ssj4"; }
            if (c.HasPower<VegetaGogetaBluePower>()) { return "vegito_blue"; }
            if (c.HasPower<VegetaSuperSaiyanGogetaPower>()) { return "vegito_ssj"; }
            return "vegito";
        }

        // false: nothing played (missing pictures, sprite busy), the card then lunges as before
        public static bool Play(Creature me)
        {
            try
            {
                if (me == null || me.IsDead) { return false; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D real = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                Node parent = real == null ? null : real.GetParent();
                if (real == null || parent == null || !real.IsInsideTree()) { return false; }
                Run old;
                if (s_runs.TryGetValue(me, out old)) { Stop(me, old); }
                else if (real.Modulate.A < 0.5f) { return false; }   // something else (a hurt, the defusion) holds his sprite
                string form = Form(me);
                Texture2D[] pics = new Texture2D[5];
                for (int i = 0; i < 5; i++)
                {
                    string path = Frames + form + "_punch_" + (i + 1) + ".png";
                    if (!ResourceLoader.Exists(path, "")) { return false; }
                    pics[i] = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                }
                Run r = new Run();
                r.Real = real;
                r.Pics = pics;
                r.Rest = real.Position;
                r.RestScale = real.Scale;
                r.Facing = real.FlipH ? -1f : 1f;
                r.K = Mathf.Abs(real.Scale.X) / 0.176f;
                r.Copy = new Sprite2D();
                r.Copy.Name = "VegetaVegitoPunch";
                r.Copy.Visible = false;
                parent.AddChild(r.Copy);
                parent.MoveChild(r.Copy, real.GetIndex() + 1);
                r.Token = ++s_token;
                long token = r.Token;
                real.SetMeta(HiddenMeta, token);
                real.SetMeta(KeepMeta, true);
                real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 0f);
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null)
                {
                    tree.CreateTimer(SafetyNet, true, false, false).Timeout += delegate
                    {
                        if (!GodotObject.IsInstanceValid(real) || !real.HasMeta(HiddenMeta) || (long)real.GetMeta(HiddenMeta) != token) { return; }
                        real.RemoveMeta(HiddenMeta);
                        if (real.HasMeta(KeepMeta)) { real.RemoveMeta(KeepMeta); }
                        real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 1f);
                        GD.PrintErr("[Vegeta] Vegito punch never showed his sprite again; shown by the safety net");
                    };
                }
                s_runs[me] = r;
                Draw(r, 0f);
                Tween tw = r.Copy.CreateTween();
                tw.TweenMethod(Callable.From<float>(t => Draw(r, t)), 0f, Length, Length);
                tw.Finished += delegate { if (s_runs.ContainsKey(me) && s_runs[me] == r) { Stop(me, r); } };
                return true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito punch skipped: " + ex.Message);
                return false;
            }
        }

        // the fusion is breaking: the defusion takes his sprite over
        public static void Cancel(Creature me)
        {
            Run r;
            if (me != null && s_runs.TryGetValue(me, out r)) { Stop(me, r); }
        }

        // his punch is still playing (VegetaGogetaPower.CombatOver waits for it before he turns back into Vegeta)
        public static bool Running(Creature me) { return me != null && s_runs.ContainsKey(me); }

        private static float Ease(Tween.TransitionType trans, Tween.EaseType ease, float x)
        {
            return (float)Tween.InterpolateValue(0f, 1f, Mathf.Clamp(x, 0f, 1f), 1f, trans, ease).AsSingle();
        }

        private static void Draw(Run r, float t)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Real) || !GodotObject.IsInstanceValid(r.Copy)) { return; }
            try
            {
                int n = t < 0.03f ? 0 : (t < 0.06f ? 1 : (t < 0.08f ? 2 : (t < 0.50f ? 3 : 4)));
                // the lunge (game px toward the enemy) and its squash
                float dx = 0f; Vector2 sq = Vector2.One;
                Vector2 s1 = new Vector2(1.04f, 0.95f), s2 = new Vector2(1.06f, 0.97f);
                if (t < 0.06f) { float u = Ease(Tween.TransitionType.Quad, Tween.EaseType.Out, t / 0.06f); dx = -12f * u; sq = Vector2.One.Lerp(s1, u); }
                else if (t < 0.11f) { float u = Ease(Tween.TransitionType.Cubic, Tween.EaseType.Out, (t - 0.06f) / 0.05f); dx = Mathf.Lerp(-12f, 46f, u); sq = s1.Lerp(s2, u); }
                else if (t < 0.21f)
                {
                    float x = (t - 0.11f) / 0.10f;
                    dx = Mathf.Lerp(46f, 0f, Ease(Tween.TransitionType.Back, Tween.EaseType.Out, x));
                    sq = s2.Lerp(Vector2.One, Ease(Tween.TransitionType.Quad, Tween.EaseType.InOut, x));
                }
                Sprite2D real = r.Real, s = r.Copy;
                Texture2D tex = r.Pics[n];
                s.Texture = tex;
                s.Centered = real.Centered;
                // a frame canvas wider than his 2048 sprite is centred on the same middle (as VegetaVegitoHurt)
                s.Offset = real.Offset + (real.Centered || tex == null ? Vector2.Zero : new Vector2(-(tex.GetWidth() - 2048f) / 2f, 0f));
                s.FlipH = real.FlipH;
                s.Position = r.Rest + new Vector2(dx * r.Facing * r.K, 0f);
                s.Scale = new Vector2(r.RestScale.X * sq.X, r.RestScale.Y * sq.Y);
                s.Rotation = real.Rotation;
                s.ZIndex = real.ZIndex;
                s.Visible = real.Visible;
                VegetaMod.VegetaCode.Presentation.VegetaKiAura.Worn(real, s);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito punch frame failed: " + ex.Message);
            }
        }

        private static void Stop(Creature me, Run r)
        {
            if (r.Done) { return; }
            r.Done = true;
            if (s_runs.ContainsKey(me) && s_runs[me] == r) { s_runs.Remove(me); }
            Sprite2D real = r.Real;
            if (GodotObject.IsInstanceValid(real) && real.HasMeta(HiddenMeta) && (long)real.GetMeta(HiddenMeta) == r.Token)
            {
                real.RemoveMeta(HiddenMeta);
                if (real.HasMeta(KeepMeta)) { real.RemoveMeta(KeepMeta); }
                real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 1f);
            }
            if (GodotObject.IsInstanceValid(r.Copy)) { r.Copy.QueueFree(); }
        }
    }
}
