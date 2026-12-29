using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace VegetaMod.VegetaCode.Powers
{
    public static class VegetaVegitoHurt
    {
        private const string Frames = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_";
        private const float PreviewScale = 0.088f;
        private const float HeavyShare = 0.15f;
        private const float SafetyNet = 4f;
        private const string HiddenMeta = "vegeta_vegito_hurt_hidden";
        private static long s_token;

        private sealed class Run
        {
            public Sprite2D Real;
            public Node2D Root;
            public Sprite2D Actor;
            public Sprite2D Fade;
            public Texture2D[] Pics;
            public Texture2D Stand;
            public Transform2D Base;
            public float F;
            public float Side;
            public bool Heavy;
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

        public static void Play(Creature me, int damage)
        {
            try
            {
                if (me == null || me.IsDead || damage <= 0) { return; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D real = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (real == null || layer == null || !real.IsInsideTree() || real.Texture == null) { return; }
                Run old;
                bool running = s_runs.TryGetValue(me, out old);
                if (running) { Stop(me, old, false); }
                else if (real.Modulate.A < 0.5f) { return; }   // something else (the defusion, a move) holds his sprite
                string form = Form(me);
                Texture2D[] pics = new Texture2D[3];
                for (int i = 0; i < 3; i++)
                {
                    string path = Frames + form + "_hurt_" + (i + 1) + ".png";
                    if (!ResourceLoader.Exists(path, "")) { return; }
                    pics[i] = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                }
                Run r = new Run();
                r.Real = real;
                r.Pics = pics;
                r.Stand = running && old.Stand != null ? old.Stand : real.Texture;
                r.Heavy = damage >= Math.Max(1, (int)Math.Ceiling(me.MaxHp * HeavyShare));
                r.Base = real.GlobalTransform;
                r.F = Mathf.Abs(real.GlobalScale.Y) / PreviewScale;
                r.Side = real.FlipH ? 1f : -1f;   // knocked away from the enemies (he faces right unless flipped)
                r.Root = new Node2D();
                r.Root.Name = "VegetaVegitoHurt";
                r.Root.ZIndex = 30;
                layer.AddChild(r.Root);
                r.Fade = Copy(real, r.Root);
                r.Actor = Copy(real, r.Root);
                r.Token = ++s_token;
                real.SetMeta(HiddenMeta, r.Token);
                real.SetMeta(VegetaMod.VegetaCode.Powers.VegetaFusedAura.KeepMeta, true);
                real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 0f);
                long token = r.Token;
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null)
                {
                    tree.CreateTimer(SafetyNet, true, false, false).Timeout += delegate
                    {
                        if (!GodotObject.IsInstanceValid(real) || !real.HasMeta(HiddenMeta) || (long)real.GetMeta(HiddenMeta) != token) { return; }
                        real.RemoveMeta(HiddenMeta);
                        if (real.HasMeta(VegetaMod.VegetaCode.Powers.VegetaFusedAura.KeepMeta)) { real.RemoveMeta(VegetaMod.VegetaCode.Powers.VegetaFusedAura.KeepMeta); }
                        real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 1f);
                        GD.PrintErr("[Vegeta] Vegito hurt never showed his sprite again; shown by the safety net");
                    };
                }
                s_runs[me] = r;
                float length = r.Heavy ? 1.20f : 0.35f;
                Draw(r, 0f);
                Tween tw = r.Root.CreateTween();
                tw.TweenMethod(Callable.From<float>(t => Draw(r, t)), 0f, length, length);
                tw.Finished += delegate { if (s_runs.ContainsKey(me) && s_runs[me] == r) { Stop(me, r, true); } };
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito hurt skipped: " + ex.Message);
            }
        }

        // the fusion is breaking (VegetaGogetaPower.Break): the defusion takes his sprite over, so a hurt still playing just goes
        public static void Cancel(Creature me)
        {
            Run r;
            if (me != null && s_runs.TryGetValue(me, out r)) { Stop(me, r, false); }
        }

        // his hurt is still playing (VegetaGogetaPower.CombatOver waits for it before he turns back into Vegeta)
        public static bool Running(Creature me) { return me != null && s_runs.ContainsKey(me); }

        private static Sprite2D Copy(Sprite2D real, Node parent)
        {
            Sprite2D s = new Sprite2D();
            s.Centered = real.Centered;
            s.FlipH = real.FlipH;
            s.Visible = false;
            parent.AddChild(s);
            return s;
        }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }

        private static void Place(Run r, Sprite2D s, Texture2D tex, float dx, float lift, float white, float alpha)
        {
            s.Texture = tex;
            s.GlobalTransform = r.Base;
            s.Offset = r.Real.Offset + (r.Real.Centered || tex == null ? Vector2.Zero : new Vector2(-(tex.GetWidth() - 2048f) / 2f, 0f));
            s.GlobalPosition = r.Base.Origin + new Vector2(r.Side * dx * r.F, -lift * r.F);
            float l = 1f + 2.2f * Mathf.Clamp(white, 0f, 1f);
            s.Modulate = new Color(l, l, l, alpha);
            s.Visible = tex != null;
        }

        private static void Draw(Run r, float t)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Root) || !GodotObject.IsInstanceValid(r.Real)) { return; }
            try
            {
                MegaCrit.Sts2.Core.Nodes.Screens.Overlays.NOverlayStack over = MegaCrit.Sts2.Core.Nodes.Screens.Overlays.NOverlayStack.Instance;
                r.Root.ZIndex = over != null && over.ScreenCount > 0 ? 0 : 30;
                r.Fade.Visible = false;
                if (!r.Heavy)
                {
                    Place(r, r.Actor, r.Pics[0], 8f * (1f - Win(t, 0f, 0.35f)), 0f, 1f - Win(t, 0f, 0.12f), 1f);
                    return;
                }
                if (t < 0.06f) { Place(r, r.Actor, r.Pics[0], 6f, 0f, 1f, 1f); }
                else if (t < 0.34f)
                {
                    float p = Win(t, 0.06f, 0.34f);
                    Place(r, r.Actor, r.Pics[1], 34f * Mathf.Sin(p * Mathf.Pi * 0.5f), 22f * Mathf.Sin(p * Mathf.Pi), 1f - Win(t, 0.06f, 0.18f), 1f);
                }
                else if (t < 0.94f) { Place(r, r.Actor, r.Pics[2], 34f, 0f, 0f, 1f); }
                else
                {
                    float c = Win(t, 0.94f, 1.09f);
                    Place(r, r.Actor, r.Stand, 34f * (1f - Win(t, 0.94f, 1.20f)), 0f, 0f, c);
                    if (c < 1f) { Place(r, r.Fade, r.Pics[2], 34f, 0f, 0f, 1f - c); }
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito hurt frame failed: " + ex.Message);
            }
        }

        private static void Stop(Creature me, Run r, bool show)
        {
            if (r.Done) { return; }
            r.Done = true;
            if (s_runs.ContainsKey(me) && s_runs[me] == r) { s_runs.Remove(me); }
            if (GodotObject.IsInstanceValid(r.Real) && r.Real.HasMeta(HiddenMeta) && (long)r.Real.GetMeta(HiddenMeta) == r.Token)
            {
                r.Real.RemoveMeta(HiddenMeta);
                if (r.Real.HasMeta(VegetaMod.VegetaCode.Powers.VegetaFusedAura.KeepMeta)) { r.Real.RemoveMeta(VegetaMod.VegetaCode.Powers.VegetaFusedAura.KeepMeta); }
                if (show) { r.Real.Modulate = new Color(r.Real.Modulate.R, r.Real.Modulate.G, r.Real.Modulate.B, 1f); }
            }
            if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
        }
    }
}
