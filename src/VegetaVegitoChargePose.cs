using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Powers
{
    // Vegito's Charge Ki / transformation pose.
    public static class VegetaVegitoChargePose
    {
        private const string Frames = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_";
        private const float Xf = 0.12f;
        private const float LastXf = 0.15f;
        private const float Length = 1.70f;
        private const float SafetyNet = 3.5f;
        private const string HiddenMeta = "vegeta_vegito_charge_hidden";
        private const string KeepMeta = "vegeta_fused_aura_keep";   // VegetaFusedAura.KeepMeta
        private static long s_token;

        private sealed class Run
        {
            public Sprite2D Real;
            public Sprite2D Under, Over;
            public Texture2D[] Pics;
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

        // the 4 key times: hands open, fists up, fists down, standing again
        private static float Key(int i)
        {
            switch (i)
            {
                case 0: return 0f;
                case 1: return 0.30f;
                case 2: return 1.20f;
                default: return 1.55f;
            }
        }

        public static void Play(Creature me)
        {
            try
            {
                if (me == null || me.IsDead) { return; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D real = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                Node parent = real == null ? null : real.GetParent();
                if (real == null || parent == null || !real.IsInsideTree()) { return; }
                Run old;
                if (s_runs.TryGetValue(me, out old)) { Stop(me, old, false); }
                else if (real.Modulate.A < 0.5f) { return; }   // something else (the defusion, a hurt) holds his sprite
                string form = Form(me);
                Texture2D[] pics = new Texture2D[3];
                for (int i = 0; i < 3; i++)
                {
                    string path = Frames + form + "_charge_" + (i + 1) + ".png";
                    if (!ResourceLoader.Exists(path, "")) { return; }
                    pics[i] = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                }
                Run r = new Run();
                r.Real = real;
                r.Pics = pics;
                r.Under = Copy(parent, real);
                r.Over = Copy(parent, real);
                r.Token = ++s_token;
                real.SetMeta(HiddenMeta, r.Token);
                real.SetMeta(KeepMeta, true);
                long token = r.Token;
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null)
                {
                    tree.CreateTimer(SafetyNet, true, false, false).Timeout += delegate
                    {
                        if (!GodotObject.IsInstanceValid(real) || !real.HasMeta(HiddenMeta) || (long)real.GetMeta(HiddenMeta) != token) { return; }
                        real.RemoveMeta(HiddenMeta);
                        if (real.HasMeta(KeepMeta)) { real.RemoveMeta(KeepMeta); }
                        real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 1f);
                        GD.PrintErr("[Vegeta] Vegito charge pose never showed his sprite again; shown by the safety net");
                    };
                }
                s_runs[me] = r;
                Draw(r, 0f);
                Tween tw = r.Under.CreateTween();
                tw.TweenMethod(Callable.From<float>(t => Draw(r, t)), 0f, Length, Length);
                tw.Finished += delegate { if (s_runs.ContainsKey(me) && s_runs[me] == r) { Stop(me, r, true); } };
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito charge pose skipped: " + ex.Message);
            }
        }

        // the fusion is breaking (VegetaGogetaPower.Break): the defusion takes his sprite over
        public static void Cancel(Creature me)
        {
            Run r;
            if (me != null && s_runs.TryGetValue(me, out r)) { Stop(me, r, false); }
        }

        // his charge pose is still playing (VegetaGogetaPower.CombatOver waits for it before he turns back into Vegeta)
        public static bool Running(Creature me) { return me != null && s_runs.ContainsKey(me); }

        private static Sprite2D Copy(Node parent, Sprite2D real)
        {
            Sprite2D s = new Sprite2D();
            s.Name = "VegetaVegitoChargePose";
            s.Visible = false;
            parent.AddChild(s);
            parent.MoveChild(s, real.GetIndex() + 1);
            return s;
        }

        private static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        // a copy showing <tex> exactly where his sprite is (same canvas convention: centred, 2048 high)
        private static void Show(Run r, Sprite2D s, Texture2D tex, float alpha)
        {
            Sprite2D real = r.Real;
            s.Texture = tex;
            s.Centered = real.Centered;
            // a frame canvas wider than his 2048 sprite is centred on the same middle (as VegetaVegitoHurt)
            s.Offset = real.Offset + (real.Centered || tex == null ? Vector2.Zero : new Vector2(-(tex.GetWidth() - 2048f) / 2f, 0f));
            s.FlipH = real.FlipH;
            s.Position = real.Position;
            s.Scale = real.Scale;
            s.Rotation = real.Rotation;
            s.ZIndex = real.ZIndex;
            s.Modulate = new Color(1f, 1f, 1f, alpha);
            s.Visible = tex != null && alpha > 0f && real.Visible;
            if (s.Visible && alpha >= 0.5f) { VegetaMod.VegetaCode.Presentation.VegetaKiAura.Worn(real, s); }
        }

        private static void Real(Run r, float alpha)
        {
            Sprite2D real = r.Real;
            real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, alpha);
        }

        // item: 0 = his sprite (standing), 1-3 = the frames, 4 = his sprite again (his new form after a transformation)
        private static void Draw(Run r, float t)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Real) || !GodotObject.IsInstanceValid(r.Under) || !GodotObject.IsInstanceValid(r.Over)) { return; }
            try
            {
                int item = 0;
                for (int i = 0; i < 4; i++) { if (t >= Key(i)) { item = i + 1; } }
                float u = Smooth((t - Key(item - 1)) / (item == 4 ? LastXf : Xf));
                if (item == 1)
                {
                    Real(r, 1f - u);
                    r.Under.Visible = false;
                    Show(r, r.Over, r.Pics[0], u);
                }
                else if (item == 4)
                {
                    Show(r, r.Under, r.Pics[2], 1f - u);
                    r.Over.Visible = false;
                    Real(r, u);
                }
                else
                {
                    Real(r, 0f);
                    Show(r, r.Under, r.Pics[item - 2], 1f - u);
                    Show(r, r.Over, r.Pics[item - 1], u);
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito charge pose frame failed: " + ex.Message);
            }
        }

        private static void Stop(Creature me, Run r, bool show)
        {
            if (r.Done) { return; }
            r.Done = true;
            if (s_runs.ContainsKey(me) && s_runs[me] == r) { s_runs.Remove(me); }
            Sprite2D real = r.Real;
            if (GodotObject.IsInstanceValid(real) && real.HasMeta(HiddenMeta) && (long)real.GetMeta(HiddenMeta) == r.Token)
            {
                real.RemoveMeta(HiddenMeta);
                if (real.HasMeta(KeepMeta)) { real.RemoveMeta(KeepMeta); }
                if (show) { Real(r, 1f); }
            }
            if (GodotObject.IsInstanceValid(r.Under)) { r.Under.QueueFree(); }
            if (GodotObject.IsInstanceValid(r.Over)) { r.Over.QueueFree(); }
        }
    }
}
