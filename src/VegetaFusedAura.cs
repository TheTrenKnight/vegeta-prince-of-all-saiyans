using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace VegetaMod.VegetaCode.Powers
{
    // Gogeta's and Vegito's form aura.
    // - Super (gold), SSJ4 and Blue (cyan) keep it lit at Vegeta's lasting level (1.25, flames at 0.65 speed) while he holds the
    //   form
    // - a Charge Ki burst (1.16 s) or a transformation (1.48 s) rises in 0.14 s to Peak (2.0, brighter than the rest), holds and
    //   falls in 0.30 s back to the rest, flames at full speed; a transformation blends into the new colour over 0.46 s (from white in
    //   base)
    // - base form: no lasting aura; a burst from nothing, white, then gone. Gone at once when the fusion breaks (Stop) Called
    //   through VegetaGogetaCard.FusedAura (Gogeta Charge Ki, the form powers' AfterApplied, VegetaGogetaPower.Break / CombatOver).
    public static class VegetaFusedAura
    {
        private const string NodeName = "VegetaFusedAuraVfx";
        private const string ShaderFile = "res://Vegeta/Shaders/vegeta_charge_aura.gdshader";
        private const string MaskFile = "res://Vegeta/Images/Vfx/vegeta_aura_neutral_mask.png";
        private const float SpriteBaseScale = 0.176f;
        private const float Rest = 1.25f;
        private const float Peak = 2.0f;
        private const float Rise = 0.14f;
        private const float Fall = 0.30f;
        private const float BlendTime = 0.46f;
        private const float FadeTime = 0.30f;
        private const float SlowFlow = 0.65f;
        private const float VegitoBurst = 1.7f;
        public const string KeepMeta = "vegeta_fused_aura_keep";   // set on his sprite while a pose copy plays over it (VegetaVegitoChargePose)
        private const float BaseGrace = 0.6f;   // a form change removes the old form power before the new one is on: no fade in that gap
        private static readonly Vector2 Nudge = new Vector2(6f, 4f);
        private static readonly Vector2 MaskScale = new Vector2(1.0946746f, 0.85910654f);

        private sealed class Aura
        {
            public Node2D Node;
            public Sprite2D Model;
            public Creature Who;
            public ShaderMaterial Back, Front;
            public Color FromMain, FromEdge, ToMain, ToEdge;
            public float BlendClock;
            public int Form;           // the colour it is heading to: 0 base (white), 1 Super, 2 SSJ4, 3 Blue
            public bool Bursting;
            public float Clock, Length, BurstFrom;
            public bool Fading;
            public float FadeClock, FadeFrom;
            public float Level;
            public float BaseClock;
            public float FlowTime;
            public float Last;
        }

        private static readonly Dictionary<Creature, Aura> s_live = new Dictionary<Creature, Aura>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_live.Clear(); }

        // his form while fused: -1 not fused, 0 base, 1 Super, 2 SSJ4, 3 Blue (Vegito's form powers extend Gogeta's)
        private static int FormOf(Creature c)
        {
            if (c == null || c.IsDead || !VegetaGogetaPower.IsFused(c)) { return -1; }
            if (c.HasPower<VegetaSuperSaiyan4GogetaPower>()) { return 2; }
            if (c.HasPower<VegetaGogetaBluePower>()) { return 3; }
            if (c.HasPower<VegetaSuperSaiyanGogetaPower>()) { return 1; }
            return 0;
        }

        private static Color Main(int form)
        {
            switch (form)
            {
                case 1: return new Color("ffd700");
                case 2: return new Color("fff200");
                case 3: return new Color("40f2ff");
                default: return new Color("ffffff");
            }
        }

        private static Color Edge(int form)
        {
            switch (form)
            {
                case 1: return new Color("ff9500");
                case 2: return new Color("ffc400");
                case 3: return new Color("00a6ff");
                default: return new Color("c7d1dc");
            }
        }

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
                a.BurstFrom = a.Level;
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

        private static ShaderMaterial Layer(Shader shader, bool front, float opacity, float phase)
        {
            ShaderMaterial m = new ShaderMaterial();
            m.Shader = shader;
            m.SetShaderParameter("opacity", opacity);
            m.SetShaderParameter("flow_speed", 1f);
            m.SetShaderParameter("front_layer", front ? 1f : 0f);
            m.SetShaderParameter("phase_offset", phase);
            m.SetShaderParameter("intensity", 0f);
            m.SetShaderParameter("flow_time", 0f);
            return m;
        }

        private static Sprite2D MaskSprite(string name, int z, Texture2D mask, ShaderMaterial material)
        {
            Sprite2D s = new Sprite2D();
            s.Name = name;
            s.ZIndex = z;
            s.Texture = mask;
            s.Scale = MaskScale;
            s.Material = material;
            return s;
        }

        private static Aura Create(Creature me)
        {
            Sprite2D model = Model(me);
            Node holder = model == null ? null : model.GetParent();
            if (holder == null || !ResourceLoader.Exists(ShaderFile, "") || !ResourceLoader.Exists(MaskFile, "")) { return null; }
            Shader shader = ResourceLoader.Load<Shader>(ShaderFile, null, ResourceLoader.CacheMode.Reuse);
            Texture2D mask = ResourceLoader.Load<Texture2D>(MaskFile, null, ResourceLoader.CacheMode.Reuse);
            if (shader == null || mask == null) { return null; }
            Node2D old = holder.GetNodeOrNull<Node2D>(NodeName);
            if (old != null) { old.Name = NodeName + "Old"; old.QueueFree(); }
            Aura a = new Aura();
            a.Node = new Node2D();
            a.Node.Name = NodeName;
            a.Model = model;
            a.Who = me;
            a.Back = Layer(shader, false, 0.58f, 0f);
            a.Front = Layer(shader, true, 0.38f, 5.37f);
            a.FromMain = Main(0); a.FromEdge = Edge(0); a.ToMain = a.FromMain; a.ToEdge = a.FromEdge;
            a.BlendClock = BlendTime;
            a.Form = 0;
            holder.AddChild(a.Node);
            a.Node.AddChild(MaskSprite("BackAura", 0, mask, a.Back));
            a.Node.AddChild(MaskSprite("FrontAura", 1, mask, a.Front));
            holder.MoveChild(a.Node, model.GetIndex());   // just before his sprite: the back layer behind him, the front one (z +1) over him
            s_live[me] = a;
            Tween t = a.Node.CreateTween();
            t.SetLoops(0);
            t.TweenMethod(Callable.From<float>(x => Drive(a, x)), 0f, 3600f, 3600.0);
            Follow(a);
            return a;
        }

        private static void Remove(Aura a)
        {
            if (a.Who != null && s_live.ContainsKey(a.Who) && s_live[a.Who] == a) { s_live.Remove(a.Who); }
            if (GodotObject.IsInstanceValid(a.Node)) { a.Node.QueueFree(); }
        }

        private static Color Blended(Color from, Color to, Aura a) { return from.Lerp(to, Smooth(a.BlendClock / BlendTime)); }

        private static void BlendTo(Aura a, int form)
        {
            if (form == a.Form) { return; }
            a.FromMain = Blended(a.FromMain, a.ToMain, a);
            a.FromEdge = Blended(a.FromEdge, a.ToEdge, a);
            a.ToMain = Main(form);
            a.ToEdge = Edge(form);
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
            if (form < 0 && !a.Fading) { a.Fading = true; a.FadeClock = 0f; a.FadeFrom = a.Level; }
            if (form > 0) { BlendTo(a, form); }   // a form change (Super -> SSJ4 / Blue) blends into the new colour
            float rest = form > 0 ? Rest : 0f;
            a.BaseClock = form == 0 && !a.Bursting ? a.BaseClock + step : 0f;
            float activity = 0f;
            a.BlendClock += step;
            if (a.Fading)
            {
                a.FadeClock += step;
                a.Level = Mathf.Lerp(a.FadeFrom, 0f, Smooth(a.FadeClock / FadeTime));
                if (a.FadeClock >= FadeTime) { Remove(a); return; }
            }
            else if (a.Bursting)
            {
                a.Clock += step;
                float rise = Smooth(a.Clock / Rise);
                float left = a.Length - a.Clock;
                float fall = Smooth(left / Fall);
                activity = Mathf.Min(rise, fall);
                a.Level = a.Clock < Rise ? Mathf.Lerp(a.BurstFrom, Peak, rise) : (left >= Fall ? Peak : Mathf.Lerp(rest, Peak, fall));
                if (a.Clock >= a.Length)
                {
                    a.Bursting = false;
                    if (rest > 0f) { a.Level = rest; }
                    else if (a.Level <= 0.01f || FormOf(a.Who) < 0) { Remove(a); return; }
                }
            }
            else if (rest <= 0f)
            {
                if (a.Level <= 0f || a.BaseClock >= BaseGrace) { a.Fading = true; a.FadeClock = 0f; a.FadeFrom = a.Level; }
            }
            else { a.Level = rest; }
            a.FlowTime += step * Mathf.Lerp(SlowFlow, 1f, activity);
            if (a.FlowTime >= 3600f) { a.FlowTime -= 3600f; }
            Color main = Blended(a.FromMain, a.ToMain, a), edge = Blended(a.FromEdge, a.ToEdge, a);
            Apply(a.Back, main, edge, a);
            Apply(a.Front, main, edge, a);
            Follow(a);
        }

        private static void Apply(ShaderMaterial m, Color main, Color edge, Aura a)
        {
            m.SetShaderParameter("primary_color", main);
            m.SetShaderParameter("secondary_color", edge);
            m.SetShaderParameter("intensity", a.Level);
            m.SetShaderParameter("flow_time", a.FlowTime);
        }

        // on his sprite: its position + the nudge, its scale, rotation and layer; hidden and faded with it
        private static void Follow(Aura a)
        {
            float num = Mathf.Abs(a.Model.Scale.X) / SpriteBaseScale;
            if (float.IsNaN(num) || float.IsInfinity(num) || num <= 0.01f) { num = 1f; }
            a.Node.Position = a.Model.Position + Nudge * num;
            a.Node.Scale = Vector2.One * num;
            a.Node.Rotation = a.Model.Rotation;
            a.Node.ZIndex = a.Model.ZIndex;
            a.Node.Visible = a.Model.Visible && !a.Who.IsDead;
            // with his sprite: held invisible while a move, hurt or pose plays on a copy of it, the aura goes too
            a.Node.Modulate = new Color(1f, 1f, 1f, a.Model.HasMeta(KeepMeta) ? 1f : Mathf.Clamp(a.Model.Modulate.A * a.Model.SelfModulate.A, 0f, 1f));
        }
    }
}
