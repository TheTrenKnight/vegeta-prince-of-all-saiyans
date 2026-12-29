using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace VegetaMod.VegetaCode.Presentation
{
    internal sealed class VegetaAuraMates
    {
        private const int Most = 3;          // four players: at most three behind one
        private const float Thin = 0.7f;     // how much of the aura goes there
        private const float Clear = 0.96f;   // the same for the evil fire

        // added to every aura shader: how much of the aura stays at p
        internal const string Code = "uniform vec4 mr0; uniform vec4 mr1; uniform vec4 mr2; uniform vec3 mk = vec3(0.0); uniform vec3 mp = vec3(0.0);\n"
            + "uniform sampler2D mt0 : filter_linear, repeat_disable; uniform sampler2D mt1 : filter_linear, repeat_disable; uniform sampler2D mt2 : filter_linear, repeat_disable;\n"
            + "float mate_at(sampler2D pic_, vec2 q, vec4 r) { vec2 u = (q - r.xy) / r.zw + 0.5; return texture(pic_, clamp(u, vec2(0.0), vec2(1.0))).a * step(abs(u.x - 0.5), 0.5) * step(abs(u.y - 0.5), 0.5); }\n"
            + "float mate(sampler2D pic_, vec2 q, vec4 r, float has) {\n"
            + " vec2 u = abs((q - r.xy) / r.zw) * 2.0; if (max(u.x - 40.0 / abs(r.z), u.y - 40.0 / abs(r.w)) > 1.0) { return 0.0; }\n"
            + " if (has < 0.5) { return 1.0 - smoothstep(0.72, 1.12, length(u)); }\n"
            + " float v = mate_at(pic_, q, r) * 2.0;\n"
            + " for (int i = 0; i < 8; i++) { float f = float(i) * 0.7854; v += mate_at(pic_, q + vec2(cos(f), sin(f)) * 5.0, r) + mate_at(pic_, q + vec2(cos(f + 0.39), sin(f + 0.39)) * 11.0, r) * 0.8; }\n"
            + " return smoothstep(0.0, 0.62, v / 16.4);\n"
            + "}\n"
            + "float beside(vec2 q) {\n"
            + " float v = 0.0; if (mk.x > 0.004) { v = mate(mt0, q, mr0, mp.x) * mk.x; } if (mk.y > 0.004) { v = max(v, mate(mt1, q, mr1, mp.y) * mk.y); } if (mk.z > 0.004) { v = max(v, mate(mt2, q, mr2, mp.z) * mk.z); }\n"
            + " return 1.0 - v;\n"
            + "}\n";

        private static readonly string[] Spots = { "mr0", "mr1", "mr2" }, Pictures = { "mt0", "mt1", "mt2" };

        private readonly Creature[] _who = new Creature[Most];
        private readonly Vector4[] _at = new Vector4[Most];
        private readonly Texture2D[] _pic = new Texture2D[Most];
        private readonly float[] _k = new float[Most];
        private bool _any;

        // who stands behind <me> right now and where, in the lengths of his own aura; <fit>, <unit>: as VegetaKiAura has them
        internal void Look(Creature me, Sprite2D him, VegetaKiAura.Fit fit, float unit, float step)
        {
            _any = false;
            NCombatRoom room = NCombatRoom.Instance;
            if (me == null || me.Player == null || room == null || !GodotObject.IsInstanceValid(room)) { return; }
            NCreature mine = room.GetCreatureNode(me);
            if (mine == null || !GodotObject.IsInstanceValid(mine)) { return; }
            Transform2D to = him.GlobalTransform.AffineInverse();
            Node row = mine.GetParent();
            int place = mine.GetIndex(), n = 0;
            float ease = 1f - Mathf.Exp(-12f * step);
            foreach (NCreature node in room.CreatureNodes)
            {
                if (n == Most) { break; }
                Creature c = node == null || node == mine || !GodotObject.IsInstanceValid(node) ? null : node.Entity;
                // drawn before him = behind him
                if (c == null || c.Player == null || node.GetParent() != row || node.GetIndex() > place) { continue; }
                if (_who[n] != c) { _who[n] = c; _k[n] = 0f; }
                float goal = !c.IsDead && node.IsVisibleInTree() && Find(node, n, to, fit, unit) ? Thin : 0f;
                _k[n] = Mathf.Abs(goal - _k[n]) < 0.004f ? goal : Mathf.Lerp(_k[n], goal, ease);
                n++;
            }
            for (int i = n; i < Most; i++) { _who[i] = null; _k[i] = 0f; }
            _any = n > 0;
        }

        // his outline: the picture he shows (Vegeta and the fusions), or the box round him (every other character)
        private bool Find(NCreature node, int n, Transform2D to, VegetaKiAura.Fit fit, float unit)
        {
            Sprite2D model = node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            Vector2 mid, wide, high;
            if (model != null)
            {
                Sprite2D s = VegetaKiAura.Shown(model);
                if (s == null || !GodotObject.IsInstanceValid(s) || s.Texture == null || !s.IsVisibleInTree() || s.Modulate.A * s.SelfModulate.A < 0.3f) { return false; }
                Transform2D his = to * s.GlobalTransform;
                Rect2 q = s.GetRect();
                mid = his * q.GetCenter(); wide = his.BasisXform(new Vector2(s.FlipH ? -q.Size.X : q.Size.X, 0f)); high = his.BasisXform(new Vector2(0f, q.Size.Y));
                _pic[n] = s.Texture;
            }
            else
            {
                if (node.Hitbox == null) { return false; }
                Rect2 q = node.Hitbox.GetGlobalRect();
                mid = to * q.GetCenter(); wide = to.BasisXform(new Vector2(q.Size.X, 0f)); high = to.BasisXform(new Vector2(0f, q.Size.Y));
                _pic[n] = null;
            }
            if (Mathf.Abs(wide.X) < 1f || Mathf.Abs(high.Y) < 1f) { return false; }
            _at[n] = new Vector4(mid.X * unit - fit.X, mid.Y * unit - fit.Foot, wide.X * unit, high.Y * unit);
            return true;
        }

        // <evil>: 0 .. 1, the Black Star Dragon Balls' fire: it is nearly black, and what two of them left over a teammate put him
        // in the dark.
        internal void Send(ShaderMaterial m, float evil = 0f)
        {
            if (!_any) { m.SetShaderParameter("mk", Vector3.Zero); return; }
            m.SetShaderParameter("mk", new Vector3(_k[0], _k[1], _k[2]) * Mathf.Lerp(1f, Clear / Thin, Mathf.Clamp(evil * 1.75f, 0f, 1f)));
            m.SetShaderParameter("mp", new Vector3(_pic[0] == null ? 0f : 1f, _pic[1] == null ? 0f : 1f, _pic[2] == null ? 0f : 1f));
            for (int i = 0; i < Most; i++)
            {
                if (_k[i] <= 0.004f) { continue; }
                m.SetShaderParameter(Spots[i], _at[i]);
                if (_pic[i] != null) { m.SetShaderParameter(Pictures[i], _pic[i]); }
            }
        }
    }
}
