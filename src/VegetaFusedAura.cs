using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Powers
{
    // Gogeta's and Vegito's form aura.
    // Called through VegetaGogetaCard.FusedAura (Gogeta Charge Ki, the form powers' AfterApplied, VegetaGogetaPower.Break /
    // CombatOver).
    public static class VegetaFusedAura
    {
        private const string NodeName = "VegetaFusedAuraVfx";
        private const float Rise = 0.14f;
        private const float Fall = 0.30f;
        private const float BlendTime = 0.46f;
        private const float FadeTime = 0.30f;
        private const float VegitoBurst = 1.7f;
        public const string KeepMeta = "vegeta_fused_aura_keep";   // set on his sprite while a pose copy plays over it (VegetaVegitoChargePose)

        private sealed class Aura
        {
            public Node2D Node;
            public Sprite2D Model;
            public Creature Who;
            public VegetaKiAura.Figure Ki;
            internal readonly VegetaAuraOver Over = new VegetaAuraOver();
            public Vector3[] From, To;
            public float[] FromGod, ToGod;   // VegetaGodKiAura; null: the regular aura
            public float BlendClock;
            public int Form;           // the colour it is heading to: 0 base (white), 1 Super, 2 SSJ4, 3 Blue
            public bool Bursting;
            public float Clock, Length;
            public bool Fading;
            public float FadeClock;
            public float Last;
        }

        private static readonly Dictionary<Creature, Aura> s_live = new Dictionary<Creature, Aura>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_live.Clear(); VegetaKiAura.Forget(); VegetaAuraOver.ForgetFights(); }

        // his form while fused: -1 not fused, 0 base, 1 Super, 2 SSJ4, 3 Blue (Vegito's form powers extend Gogeta's)
        private static int FormOf(Creature c)
        {
            if (c == null || c.IsDead || !VegetaGogetaPower.IsFused(c)) { return -1; }
            if (c.HasPower<VegetaSuperSaiyan4GogetaPower>()) { return 2; }
            if (c.HasPower<VegetaGogetaBluePower>()) { return 3; }
            if (c.HasPower<VegetaSuperSaiyanGogetaPower>()) { return 1; }
            return 0;
        }

        private static Vector3[] Colours(int form)
        {
            switch (form)
            {
                case 1: return VegetaKiAura.Gold;
                case 2: return VegetaKiAura.Fourth;
                case 3: return VegetaKiAura.Blue;
                default: return VegetaKiAura.White;
            }
        }

        private static float[] God(int form) { return form == 3 ? VegetaGodKiAura.Only(1) : null; }

        private static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        // a Charge Ki burst (transform false) or a transformation (true) on his aura, which is made if he has none yet
        public static void Flare(Creature me, bool transform)
        {
            try
            {
                int form = FormOf(me);
                if (form < 0) { return; }
                Aura a = Get(me) ?? Create(me);
                if (a == null) { return; }
                a.Bursting = true;
                a.Clock = 0f;
                // Vegito: his charge pose (VegetaVegitoChargePose) lasts 1.7 s, so his burst does too
                a.Length = VegetaGogetaPower.IsVegito(me) ? VegitoBurst : (transform ? 1.48f : 1.16f);
                a.Fading = false;
                a.FadeClock = 0f;
                BlendTo(a, form);
                a.Node.Visible = true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] fused aura flare skipped: " + ex.Message);
            }
        }

        public static void Wear(Creature me)
        {
            try
            {
                if (FormOf(me) >= 0 && Get(me) == null) { Create(me); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] fused aura skipped: " + ex.Message);
            }
        }

        // the fusion broke (or the fight ended): gone at once
        public static void Stop(Creature me, bool unused)
        {
            Aura a;
            if (me != null && s_live.TryGetValue(me, out a)) { Remove(a); }
        }

        private static Aura Get(Creature me)
        {
            Aura a;
            if (me == null || !s_live.TryGetValue(me, out a)) { return null; }
            if (!GodotObject.IsInstanceValid(a.Node) || !GodotObject.IsInstanceValid(a.Model)) { Remove(a); return null; }
            return a;
        }

        private static Sprite2D Model(Creature me)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null || me == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            return model != null && GodotObject.IsInstanceValid(model) ? model : null;
        }

        private static Aura Create(Creature me)
        {
            Sprite2D model = Model(me);
            Node holder = model == null ? null : model.GetParent();
            if (holder == null) { return null; }
            Node2D old = holder.GetNodeOrNull<Node2D>(NodeName);
            if (old != null) { old.Name = NodeName + "Old"; old.QueueFree(); }
            Aura a = new Aura();
            a.Node = new Node2D();
            a.Node.Name = NodeName;
            a.Model = model;
            a.Who = me;
            a.From = a.To = VegetaKiAura.White;
            a.BlendClock = BlendTime;
            a.Form = 0;
            holder.AddChild(a.Node);
            a.Ki = new VegetaKiAura.Figure(a.Node) { Who = me };
            holder.MoveChild(a.Node, model.GetIndex());   // just before his sprite: the back layer behind him, the front one (z +1) over him
            s_live[me] = a;
            Tween t = a.Node.CreateTween();
            t.SetLoops(0);
            t.TweenMethod(Callable.From<float>(x => Drive(a, x)), 0f, 3600f, 3600.0);
            Frame(a, 0f);
            return a;
        }

        private static void Remove(Aura a)
        {
            if (a.Who != null && s_live.ContainsKey(a.Who) && s_live[a.Who] == a) { s_live.Remove(a.Who); }
            if (GodotObject.IsInstanceValid(a.Node)) { a.Node.QueueFree(); }
        }

        private static Vector3[] Blended(Aura a) { return VegetaKiAura.Mixed(a.From, a.To, Smooth(a.BlendClock / BlendTime)); }

        private static float[] BlendedGod(Aura a) { return VegetaGodKiAura.Mixed(a.FromGod, a.ToGod, Smooth(a.BlendClock / BlendTime)); }

        private static void BlendTo(Aura a, int form)
        {
            if (form == a.Form) { return; }
            a.From = Blended(a);
            a.FromGod = BlendedGod(a);
            a.To = Colours(form);
            a.ToGod = God(form);
            a.Form = form;
            a.BlendClock = 0f;
        }

        private static void Drive(Aura a, float t)
        {
            float step = t >= a.Last ? t - a.Last : t;
            a.Last = t;
            try
            {
                Frame(a, Mathf.Clamp(step, 0f, 0.25f));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] fused aura frame failed: " + ex.Message);
                Remove(a);
            }
        }

        private static void Frame(Aura a, float step)
        {
            if (!GodotObject.IsInstanceValid(a.Model) || a.Who == null || a.Who.IsDead) { Remove(a); return; }
            int form = FormOf(a.Who);
            if (form < 0 && !a.Fading) { a.Fading = true; a.FadeClock = 0f; }
            if (form >= 0) { BlendTo(a, form); }   // a form change (Super -> SSJ4 / Blue) blends into the new colour
            float activity = 0f, there = 1f;
            a.BlendClock += step;
            if (a.Fading)
            {
                a.FadeClock += step;
                there = 1f - Smooth(a.FadeClock / FadeTime);
                if (a.FadeClock >= FadeTime) { Remove(a); return; }
            }
            else if (a.Bursting)
            {
                a.Clock += step;
                activity = Mathf.Min(Smooth(a.Clock / Rise), Smooth((a.Length - a.Clock) / Fall));
                if (a.Clock >= a.Length) { a.Bursting = false; }
            }
            Follow(a);
            a.Over.Frame(a.Node, a.Model, a.Who);
            float seen = a.Model.HasMeta(KeepMeta) ? 1f : Mathf.Clamp(a.Model.Modulate.A * a.Model.SelfModulate.A, 0f, 1f);
            a.Ki.Mine = MegaCrit.Sts2.Core.Context.LocalContext.IsMe(a.Who.Player);
            a.Ki.Frame(a.Model, step, VegetaKiAura.KiOf(a.Who), activity, seen * there, Blended(a), BlendedGod(a));
            a.Over.Sweep(a.Node, a.Model);
        }

        // in his sprite's layer and hidden with it; VegetaKiAura puts it round the picture he shows
        private static void Follow(Aura a)
        {
            a.Node.ZIndex = a.Model.ZIndex;
            a.Node.Visible = a.Model.Visible && !a.Who.IsDead;
        }
    }
}
