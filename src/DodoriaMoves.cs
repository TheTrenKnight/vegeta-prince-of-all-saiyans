using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Encounters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.FriezaForce
{
    public static class DodoriaMoves
    {
        private static readonly Vector3[] Pink = { new Vector3(1f, 0.14f, 0.56f), new Vector3(1f, 0.78f, 0.90f) };
        private static readonly Vector3[] AuraPink = { new Vector3(1f, 0.10f, 0.50f), new Vector3(1f, 0.42f, 0.74f), new Vector3(1f, 0.90f, 0.96f) };
        private static readonly Vector3[] Throw = { new Vector3(1f, 0.40f, 0.02f), new Vector3(1f, 0.92f, 0.52f) };
        private static readonly Vector3[] Beam = { new Vector3(1f, 0.52f, 0.03f), new Vector3(1f, 0.93f, 0.52f) };
        private static readonly Vector3[] Hot = { new Vector3(1f, 0.42f, 0.03f), new Vector3(1f, 0.90f, 0.45f) };
        private static readonly Vector3[] Red = { new Vector3(1f, 0.30f, 0.25f), new Vector3(1f, 0.90f, 0.84f) };
        private static readonly Vector3[] Rage = { new Vector3(1f, 0.16f, 0.12f), new Vector3(1f, 0.16f, 0.12f) };
        private const float C = DodoriaStage.Unit;

        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }
        private static float Out(float x) { return VegetaKiPen.Out(x); }
        private static float Sm(float x) { return VegetaKiPen.Soft(x); }
        private static float R(float a, float b) { return VegetaKiPen.Rnd(a, b); }
        private static float Sin(float x) { return Mathf.Sin(x); }

        // ------------------------------------------------------------ shared pieces

        private static AttackCommand Blow(Dodoria self, int damage)
        {
            return DamageCmd.Attack((decimal)damage).FromMonster(self).WithNoAttackerAnim().WithHitFx(null, null, null);
        }

        private static void Quake(DodoriaAct a, int once, bool now, ShakeStrength how, ShakeDuration length = ShakeDuration.Short)
        {
            if (now && a.Once(once)) { VegetaKiScene.Shake(how, length); }
        }

        // a body blow, <u> seconds after it, going his way: to the left
        private static void Hit(DodoriaAct a, Vector2 at, float u, float r, int seed, bool big)
        {
            if (u < 0f) { return; }
            float way = Mathf.Pi + (seed % 3 == 0 ? -0.15f : seed % 3 == 1 ? 0.12f : -0.08f);
            Vector2 p = a.P(at);
            if (big) { a.F.Air(a.P(at.X - 20f, at.Y), u - 0.02f, 0.20f, 150f, way, 210f); }
            a.F.Lines(p, u, big ? 0.24f : 0.17f, r * 0.95f, way, big ? 20 : 12, 20 + seed, big ? 7f : 5f);
            a.F.Slam(p, r, u, big ? 0.20f : 0.13f, way, 30 + seed * 5, big ? 1.9f : 1.5f);
            a.F.Chips(a.P(at.X, a.Foot.Y), u, big ? 14 : 5, 220f, big ? 700f : 480f, 40 + seed, 9f);
        }

        // dust under his feet
        private static void Puff(DodoriaAct a, float x, float u, float wide, float high, int seed)
        {
            a.F.Smoke(a.P(x, 0f), u, 0.8f, wide, high, seed);
            a.F.Smoke(a.P(x - 8f, 4f), u - 0.03f, 0.7f, wide * 0.8f, high * 0.8f, seed + 20);
        }

        private static void Glow(DodoriaAct a, float t, float lv, float flare)
        {
            a.B.Worn(a.St.S, t, lv, flare, false, AuraPink);
            a.F.Worn(a.St.S, t, lv, flare, true, AuraPink);
        }

        private static Vector2 At(float x, float y) { return new Vector2((x - 1100f) * C, (y - 1640f) * C); }   // a canvas spot, in units from his feet

        // ------------------------------------------------------------ Gatling Head Breaker: a hop, then head first into the player,
        // and back
        private const float RushHit = 0.98f;

        internal static async Task HeadBreaker(Dodoria self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            DodoriaStage st = DodoriaStage.Of(self);
            Vector2 brow = new Vector2(620f, 1500f), rest = At(620f, 1500f);
            DodoriaAct act = st == null ? null : st.Begin(targets, 2.2f, 1.62f, delegate (DodoriaAct a, float t)
            {
                float u = t - RushHit;
                Vector2 goal = a.Body + new Vector2(34f, -6f);                    // where his forehead lands
                if (t < 0.62f) { a.Put(t < 0.32f ? "base" : "dip", 10f * Sm(Win(t, 0.40f, 0.60f))); }
                else if (u < 0f)                                                   // off the ground, level, then nose down into the dive
                {
                    float p = Win(t, 0.62f, 0.78f), q = Mathf.Pow(Win(t, 0.76f, RushHit), 1.7f);
                    Vector2 from = rest + new Vector2(30f + 16f * p, -(34f + 112f * Out(p)));
                    a.PutAt("rush", from.Lerp(goal, q), 16f - 6f * p - 10f * Sm(q * 1.1f), brow);
                }
                else if (u < 0.09f) { float e = Sm(u / 0.09f); a.PutAt("rush", goal - new Vector2(10f * e, 0f), -5f * e, brow); }
                else if (u < 0.42f)                                                // thrown back by the blow, he comes down on his feet
                {
                    float p = Win(u, 0.09f, 0.42f);
                    if (p < 0.40f) { a.PutAt("rush", new Vector2(goal.X - 10f + (rest.X - goal.X) * p, goal.Y + (rest.Y - 60f - goal.Y) * p - 80f * Sin(Mathf.Pi * p)), -5f + 22f * Sm(p * 2f), brow); }
                    else { a.PutAt("dip", new Vector2(14f + (goal.X - rest.X) * (1f - p), (1100f - 1640f) * C - 150f * Sin(Mathf.Pi * Win(p, -0.25f, 1f))), 10f * (1f - p), new Vector2(1100f, 1100f)); }
                }
                else { a.Put(u < 0.52f ? "dip" : u < 0.62f ? "settle" : "base", 14f * (1f - Sm(Win(u, 0.42f, 0.60f)))); }
                a.B.Smoke(a.P(a.Foot), u, 0.65f, 250f, 140f, 8);
                Puff(a, 0f, t - 0.62f, 230f, 130f, 7); a.F.Chips(a.P(0f, 0f), t - 0.62f, 8, 160f, 420f, 33, 6f); Puff(a, 0f, u - 0.42f, 200f, 90f, 11);
                if (u >= 0f) { a.Push(58f * Out(u / 0.10f) * (1f - Sm(Win(u, 0.55f, 0.85f)))); if (a.Once(1)) { a.Wince(0.58f, Dodoria.HeadBreakerDamage); } }
                Hit(a, goal - new Vector2(14f, 0f), u, 104f, 2, true);
                Quake(a, 0, u >= 0f, ShakeStrength.Strong);
            });
            VegetaKiSfx.Play(me, "dodoria_rush");
            DodoriaVoice.SayAfter(me, "rush_shout", 0.45f);
            await Blow(self, Dodoria.HeadBreakerDamage).BeforeDamage(delegate { return DodoriaAct.Until(act, RushHit); }).Execute(null);
            await DodoriaAct.Until(act, 1.60f);
        }

        // ------------------------------------------------------------ Spike Barrage: elbow, shoulder, elbow
        private static readonly (string, float)[] BarrageShow = { ("base", 0.30f), ("dip", 0.08f), ("spike_1_coil", 0.20f), ("spike_swing", 0.13f), ("spike_3_back", 0.12f), ("spike_4_hit", 0.13f), ("spike_3_back", 0.10f), ("spike_1_coil", 0.10f), ("spike_5_hit", 0.30f), ("spike_3_back", 0.16f), ("dip", 0.08f), ("settle", 0.08f) };
        private static readonly float[] BarrageHits = { 0.58f, 0.83f, 1.16f };

        internal static async Task SpikeBarrage(Dodoria self, IReadOnlyList<Creature> targets)
        {
            DodoriaStage st = DodoriaStage.Of(self);
            float[] h = BarrageHits;
            DodoriaAct act = st == null ? null : st.Begin(targets, 1.95f, 1.78f, delegate (DodoriaAct a, float t)
            {
                a.Put(DodoriaAct.At(BarrageShow, t), (a.Foot.X + 122f) * (Out(Win(t, 0.44f, 0.58f)) * (1f - Sm(Win(t, 1.46f, 1.70f)))));
                a.B.Smoke(a.P(a.Foot), t - h[2], 0.6f, 220f, 130f, 4);
                a.Push(12f * VegetaKiScene.Knock(t - h[0], 1f) + 14f * VegetaKiScene.Knock(t - h[1], 1f) + 44f * VegetaKiScene.Knock(t - h[2], 1f));
                if (t >= h[2] && a.Once(4)) { a.Wince(0.42f, Dodoria.SpikeDamage); }
                Hit(a, a.Body + new Vector2(16f, -6f), t - h[0], 56f, 0, false);
                Hit(a, a.Body + new Vector2(4f, 14f), t - h[1], 60f, 1, false);
                Hit(a, a.Body + new Vector2(10f, 0f), t - h[2], 92f, 2, true);
                Quake(a, 0, t >= h[0], ShakeStrength.VeryWeak); Quake(a, 1, t >= h[1], ShakeStrength.Weak); Quake(a, 2, t >= h[2], ShakeStrength.Medium);
            });
            VegetaKiSfx.Play(self.Creature, "dodoria_spikes");
            int hit = 0;
            await Blow(self, Dodoria.SpikeDamage).WithHitCount(Dodoria.SpikeHits).BeforeDamage(delegate { return DodoriaAct.Until(act, h[Math.Min(hit++, h.Length - 1)]); }).Execute(null);
            await DodoriaAct.Until(act, 1.78f);
        }

        // ------------------------------------------------------------ Mouth Energy Wave: he puffs himself up, then fires from his
        // mouth
        private static readonly (string, float)[] WaveShow = { ("base", 0.30f), ("dip", 0.08f), ("breath_1_in", 0.12f), ("breath_3_puff", 0.42f), ("breath_4_back", 0.22f), ("wave_1_lunge", 0.05f), ("mouth_wave", 0.09f), ("wave_3_push", 0.22f), ("mouth_wave", 0.10f), ("wave_3_push", 0.22f), ("mouth_wave", 0.14f), ("wave_4_ease", 0.16f), ("dip", 0.08f), ("settle", 0.08f) };
        private const float WaveFire = 1.19f, WaveLand = WaveFire + 0.17f;

        // his mouth in each of those drawings
        private static Vector2 Mouth(string pose)
        {
            switch (pose)
            {
                case "breath_1_in": return At(1107.1f, 573.6f);
                case "breath_3_puff": return At(1141.9f, 523.1f);
                case "breath_4_back": return At(1231.5f, 561.4f);
                case "wave_1_lunge": return At(676.6f, 686.3f);
                case "wave_3_push": return At(492.7f, 769.3f);
                case "wave_4_ease": return At(649.6f, 686.3f);
                default: return At(528f, 735f);
            }
        }

        // ki streaming in to <at> from all round
        private static void Stream(VegetaKiPen pen, Vector2 at, float g, float t, float first, float spread, float fly, int n, float near, float far, float thin, float thick, Vector3[] c)
        {
            pen.Streaks(c);
            for (int i = 0; i < n; i++)
            {
                float v = (t - first - spread * R(i, 3)) / fly;
                if (v <= 0f || v >= 1f) { continue; }
                float long0 = (near + far * R(i, 5)) * g, p0 = Mathf.Max(0f, v - 0.3f);
                Vector2 d = VegetaKiPen.Dir(6.283f * R(i, 4));
                pen.Streak(at + d * (long0 * (1f - Mathf.Pow(p0, 1.5f))), at + d * (long0 * (1f - Mathf.Pow(v, 1.5f))), thin + thick * R(i, 6), Mathf.Pow(Sin(v * Mathf.Pi), 0.6f));
            }
            pen.Done();
        }

        internal static async Task MouthWave(Dodoria self, IReadOnlyList<Creature> targets)
        {
            Node2D line = null;
            DodoriaStage st = DodoriaStage.Of(self);
            DodoriaAct act = st == null ? null : st.Begin(targets, 2.4f, 2.28f, delegate (DodoriaAct a, float t)
            {
                string pose = DodoriaAct.At(WaveShow, t);
                float u = t - WaveFire, land = t - WaveLand, g = a.St.G;
                a.Put(pose);
                Vector2 m = a.P(Mouth(pose));
                if (land >= 0f) { a.Push(34f * Out(land / 0.08f) * (1f - Sm(Win(u, 0.80f, 1.15f))) + (land < 0.62f ? 3f * Sin(t * 90f) : 0f)); if (a.Once(0)) { a.Wince(0.92f, Dodoria.WaveDamage); } }
                if (t >= 0.50f && u < 0f)
                {
                    Stream(a.F, m, g, t, 0.50f, 0.50f, 0.24f, 26, 70f, 90f, 2.6f, 2.4f, Pink);
                    a.F.Ball(m, 36f * (0.12f + 0.36f * Sm(Win(t, 0.50f, 1.06f)) + 0.52f * Sm(Win(t, 1.13f, WaveFire))) * (1f + 0.03f * Sin(t * 45f)), t, Pink);
                }
                float fade = 1f - Win(u, 0.70f, 0.95f);
                bool on = u >= 0f && fade > 0f;
                if (line == null) { line = new Node2D(); a.F.Root.AddChild(line); }
                line.Visible = on;
                if (on)
                {
                    float total = Mathf.Max(m.X - a.Edge, 300f * g) + 300f * g, w = Win(u, 0f, 0.30f);
                    VegetaStripBeams.Smooth(line, VegetaStripBeams.DodoriaPink, t, m, Vector2.Left, Mathf.Max(total * w * w, 1f), total, 330f * g, fade, 36f * g, VegetaStripBeams.Hands);
                }
                Quake(a, 1, land >= 0f, ShakeStrength.Weak); Quake(a, 2, land >= 0.18f, ShakeStrength.VeryWeak); Quake(a, 3, land >= 0.36f, ShakeStrength.VeryWeak);
            });
            VegetaKiSfx.PlayOn(self.Creature, "dodoria_breath", 0);
            VegetaKiSfx.PlayOn(self.Creature, "dodoria_wave", 1);
            await Blow(self, Dodoria.WaveDamage).BeforeDamage(delegate { return DodoriaAct.Until(act, WaveLand); }).Execute(null);
            await DodoriaAct.Until(act, 2.28f);
        }

        // ------------------------------------------------------------ Scouter Hunt: the reading climbs to 24000, his scouter blows
        // up, he punches
        private const float HuntClock = 0.38f, HuntBang = HuntClock + VegetaScouterScan.HuntEnd, HuntHit = HuntBang + 0.47f;
        private static readonly (string, float)[] HuntRead = { ("base", 0.30f), ("dip", 0.06f), ("read_1_raise", 0.08f), ("read", 9f) };
        private static readonly (string, float)[] HuntPunch = { ("hurt_1_impact", 0.06f), ("hurt", 0.20f), ("strike_1_windup", 0.16f), ("strike_2_lunge", 0.05f), ("strike", 0.36f), ("strike_4_pull", 0.12f), ("dip", 0.08f), ("settle", 0.08f) };

        internal static async Task ScouterHunt(Dodoria self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            DodoriaStage st = DodoriaStage.Of(self);
            self.ScouterGone = true;                                               // for the rest of the fight; the picture loses it when it blows up
            Reading reading = null;
            DodoriaAct act = st == null ? null : st.Begin(targets, 2.6f, 2.44f, delegate (DodoriaAct a, float t)
            {
                float q = t - HuntClock, b = t - HuntBang, u = t - HuntHit;
                Vector2 lens;
                if (b < 0f)
                {
                    string pose = DodoriaAct.At(HuntRead, t);
                    a.Put(pose);
                    lens = a.P(pose == "read_1_raise" ? At(1214.3f, 466.7f) : At(1195f, 430f));
                }
                else
                {
                    a.St.Scouter = false;
                    float back = 16f * Out(b / 0.07f) * (1f - Sm(Win(b, 0.12f, 0.28f)));
                    a.Put(DodoriaAct.At(HuntPunch, b), back + (a.Foot.X + 150f) * (Out(Win(u, -0.19f, 0f)) * (1f - Sm(Win(u, 0.36f, 0.56f)))));
                    lens = a.P(At(1195f, 430f));
                    if (b < 0.7f) { Bang(a, b, back); }
                }
                if (reading == null && q >= 0.05f) { reading = new Reading(a, a.P(At(1195f, 430f)), targets); }
                if (reading != null) { reading.Show(q, lens); }
                a.B.Smoke(a.P(a.Foot), u, 0.55f, 190f, 110f, 6);
                a.Push(40f * VegetaKiScene.Knock(u, 1f));
                if (u >= 0f && a.Once(2)) { a.Wince(0.42f, Dodoria.HuntDamage); }
                Hit(a, a.Body + new Vector2(12f, -10f), u, 84f, 2, true);
                Quake(a, 0, b >= 0f, ShakeStrength.Weak); Quake(a, 1, u >= 0f, ShakeStrength.Medium);
            });
            if (act != null) { act.After = delegate { if (reading != null) { reading.Free(); } st.Scouter = false; }; }
            VegetaKiSfx.PlayOn(me, "dodoria_scan", 0);
            VegetaKiSfx.PlayOn(me, "dodoria_scouter_boom", 1);
            VegetaKiSfx.PlayAfter(me, "dodoria_punch", 1.55f, 2);
            DodoriaVoice.SayAfter(me, "scouter", 1.55f);
            await Blow(self, Dodoria.HuntDamage).BeforeDamage(delegate { return DodoriaAct.Until(act, HuntHit); }).Execute(null);
            if (me.IsAlive)
            {
                foreach (Creature c in targets)
                {
                    if (c != null && c.IsPlayer && c.IsAlive) { await VegetaPowerCmd.Apply<VulnerablePower>(c, (decimal)Dodoria.HuntVulnerable, me, null, false); }
                }
            }
            await DodoriaAct.Until(act, 2.44f);
        }

        // the scouter goes: a burst at his eye, sparks, glass and casing flying off
        private static void Bang(DodoriaAct a, float b, float back)
        {
            const float vk = Reading.K;
            float ek = Out(b / 0.09f);
            Vector2 from = At(1195f, 430f), eye = new Vector2(from.X + 8f + ((1575f - 1195f) * C + back - 8f) * ek, from.Y + (372f - 430f) * C * ek), p = a.P(eye);
            Vector2 box = a.P(Reading.Box + new Vector2(32f, 11f) * vk);
            float g = a.St.G;
            a.F.Cut();
            for (int i = 0; i < 8 && b < 0.4f; i++)                                // the readout breaks up
            {
                float ct = b / 0.4f, an = Mathf.Tau * i / 8f + 0.3f;
                Vector2 s = box + (VegetaKiPen.Dir(an) * (8f + 70f * ct) + new Vector2(0f, 40f * ct * ct)) * (vk * g), w = new Vector2(5f, 0f) * (vk * g), h = new Vector2(0f, 4f) * (vk * g);
                a.F.Piece(new Vector2[] { s, s + w, s + w + h, s + h }, Red[0], 1f - ct);
            }
            a.F.CutDone();
            a.F.Star(p, 64f, b, 0.26f, Red, 0.4f);
            float o = b / 0.26f;
            if (o < 1f) { a.F.Dot(p, 64f * vk * (0.5f + 0.9f * o), 1f - o, new Vector3(1f, 0.93f, 0.86f)); }
            a.F.Streaks(Red);
            for (int n = 0; n < 24; n++)
            {
                float z = 6.283f * R(n, 41), v = b / (0.20f + 0.22f * R(n, 42));
                if (v >= 1f) { continue; }
                float far = 45f + 125f * R(n, 43), b0 = Mathf.Max(0f, v - 0.25f);
                Vector2 d = VegetaKiPen.Dir(z);
                a.F.Streak(p + (d * (far * Out(b0)) + new Vector2(0f, 60f * b0 * b0)) * g, p + (d * (far * Out(v)) + new Vector2(0f, 60f * v * v)) * g, 3.6f + 2.6f * R(n, 44), 1f - v * 0.6f);
            }
            a.F.Done();
            Vector3[] kinds = { new Vector3(0.92f, 0.92f, 0.95f), new Vector3(0.45f, 0.92f, 1f), new Vector3(0.85f, 0.08f, 0.06f) };   // casing, sparks of glass, the red lens
            float[] turn = { 0f, 1.5f, 3.2f, 4.6f }, size = { 1f, 0.7f, 1f, 0.6f };
            a.F.Cut();
            for (int k = 0; k < 3; k++)
            {
                for (int n = 0; n < (k < 2 ? 9 : 3); n++)
                {
                    float an = -2.9f + 2.7f * R(n, 61 + k), sp = 130f + 230f * R(n, 64 + k), sz = 5f + 6f * R(n, 67 + k), t0 = 6.3f * R(n, 70 + k) + b * (R(n, 73 + k) - 0.5f) * 40f;
                    Vector2 at = p + (VegetaKiPen.Dir(an) * (sp * b) + new Vector2(0f, 620f * b * b)) * g;
                    Vector2[] q = new Vector2[4];
                    for (int i = 0; i < 4; i++) { q[i] = at + VegetaKiPen.Dir(t0 + turn[i]) * (sz * size[i] * g); }
                    a.F.Piece(q, kinds[k], 1f - Win(b, 0.45f, 0.7f));
                }
            }
            a.F.CutDone();
        }

        // the red scan on the players and the number beside his head
        private sealed class Reading
        {
            internal const float K = 0.176f / 0.085f;                             // the readout's scale beside a Vegeta, like Vegeta's own scouter cards
            internal static readonly Vector2 Box = At(945f, 430f) - new Vector2(64f, 34f) * K;
            private readonly DodoriaAct _a;
            private readonly Node2D _root = new Node2D();
            private readonly VegetaScouterScan _scan;
            private readonly ColorRect _box = new ColorRect();
            private readonly Label _label = new Label();

            internal Reading(DodoriaAct a, Vector2 lens, IEnumerable<Creature> players)
            {
                _a = a;
                _root.Name = "DodoriaReading"; _root.ZIndex = 30;
                a.St.Room.CombatVfxContainer.AddChild(_root);
                float g = a.St.G, sky = (_root.GetGlobalTransformWithCanvas().AffineInverse() * Vector2.Zero).Y;   // the top of the screen
                _scan = new VegetaScouterScan(_root, _root.ToLocal(lens), sky, 1.4362f * g, false, players) { Hunt = true };
                _box.Size = new Vector2(64f, 22f) * (K * g); _box.MouseFilter = Control.MouseFilterEnum.Ignore; _box.Color = new Color(0.20f, 0.03f, 0.02f, 0.75f); _box.Visible = false; _root.AddChild(_box);
                _label.AddThemeFontSizeOverride("font_size", Mathf.Max(8, (int)(15f * K * g))); _label.AddThemeColorOverride("font_color", new Color(1f, 0.30f, 0.25f));
                _label.Size = _box.Size; _label.VerticalAlignment = VerticalAlignment.Center; _label.MouseFilter = Control.MouseFilterEnum.Ignore; _label.Visible = false; _root.AddChild(_label);
            }

            internal void Show(float q, Vector2 lens)
            {
                if (!GodotObject.IsInstanceValid(_root)) { return; }
                float g = _a.St.G, o = (q - 0.06f) / 0.16f;
                if (o >= 0f && o <= 1f) { _a.F.Dot(lens, 64f * (0.15f + 0.2f * o) * K, 1f - o, new Vector3(1f, 0.6f, 0.6f)); }
                bool on = q >= 0.12f && q < VegetaScouterScan.HuntEnd;
                _box.Visible = _label.Visible = on;
                if (on)
                {
                    int j = (int)(q * 60f);
                    Vector2 at = Box;
                    if (q >= 0.50f) { at += new Vector2(R(j, 51) * 4f - 2f, R(j, 52) * 4f - 2f) * K; }
                    Vector2 p = _root.ToLocal(_a.P(at));
                    _box.Position = p; _label.Position = p + new Vector2(5f, 0f) * (K * g);
                    _label.Text = q >= 0.50f ? "24000" : (5 + (int)(23995f * R(j, 7))).ToString();
                }
                _scan.Show(q);
            }

            internal void Free() { if (GodotObject.IsInstanceValid(_root)) { _root.QueueFree(); } }
        }

        // ------------------------------------------------------------ Tantrum: boils over red, stomps twice, punches; stronger for
        // the rest of the fight
        private const float Boil = 0.30f, Stomp1 = 1.02f, Stomp2 = 1.36f, TantrumHit = Stomp2 + 0.47f;
        private static readonly (string, float)[] TantrumShow = { ("base", Boil), ("dip", 0.08f), ("breath_1_in", 0.10f), ("breath", Stomp2 + 0.10f - Boil - 0.18f), ("strike_1_windup", 0.13f), ("strike_2_lunge", 0.05f), ("strike", 0.42f), ("strike_4_pull", 0.12f), ("dip", 0.08f), ("settle", 0.10f) };
        private const string RedCode = "shader_type canvas_item; uniform float fury; uniform float pulse;\n"
            + "void fragment() {\n"
            + " vec3 c = COLOR.rgb; float pink = clamp((c.r - c.g - 0.16) / 0.12, 0.0, 1.0) * clamp((c.b - c.g - 0.04) / 0.08, 0.0, 1.0) * clamp((c.r - 0.30) / 0.2, 0.0, 1.0);\n"
            + " float k = clamp(pink * (fury * clamp(1.05 - UV.y * 0.9, 0.35, 1.0) * 0.62 + 0.25 * pulse), 0.0, 0.85); COLOR.rgb = mix(c, vec3(min(c.r * 1.04, 1.0), c.g * 0.52, c.b * 0.42), k);\n"
            + "}\n";
        private static Shader s_red;

        internal static async Task Tantrum(Dodoria self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            DodoriaStage st = DodoriaStage.Of(self);
            ShaderMaterial skin = null;
            if (st != null)
            {
                if (s_red == null || !GodotObject.IsInstanceValid(s_red)) { s_red = new Shader(); s_red.Code = RedCode; }
                skin = new ShaderMaterial(); skin.Shader = s_red;
            }
            DodoriaAct act = st == null ? null : st.Begin(targets, 3.0f, 2.42f, delegate (DodoriaAct a, float t)
            {
                float u = t - TantrumHit, pulse = Mathf.Max(t >= Stomp1 ? Mathf.Exp(-(t - Stomp1) / 0.10f) : 0f, t >= Stomp2 ? Mathf.Exp(-(t - Stomp2) / 0.10f) : 0f);
                float fury = Sm(Win(t, Boil + 0.10f, Stomp1 - 0.24f)) * (0.55f + (t >= Stomp1 ? 0.25f : 0f) + (t >= Stomp2 ? 0.20f : 0f)) * (1f - Sm(Win(u, 0.30f, 0.75f)));
                float x = (a.Foot.X + 150f) * (Out(Win(u, -0.19f, 0f)) * (1f - Sm(Win(u, 0.36f, 0.60f))));
                string pose = DodoriaAct.At(TantrumShow, t);
                if (pose == "breath")
                {
                    float lean = 0f, foot = 1f;
                    for (int i = 0; i < 2; i++)
                    {
                        float q = t - (i == 0 ? Stomp1 : Stomp2), s = i == 0 ? 1f : -1f;
                        if (q >= -0.24f && q < 0f) { float w = Win(q, -0.05f, 0f); lean = s * 7.5f * Out(Win(q, -0.24f, -0.08f)) * (1f - w * w); foot = s; }
                    }
                    Vector2 stay = new Vector2(1100f + foot * 330f, 1640f);          // the foot that stays down; the other comes up
                    a.PutAt(pose, At(stay.X, stay.Y) + new Vector2(x + 2.2f * Sin(t * 95f) * fury, 0f), lean, stay);
                }
                else { a.Put(pose, x); }
                if (t < 2.7f && a.Mine) { a.St.S.Material = skin; skin.SetShaderParameter("fury", fury); skin.SetShaderParameter("pulse", pulse); }
                else if (a.St.S.Material == skin) { a.St.S.Material = null; }
                a.B.Smoke(a.P(a.Foot), u, 0.55f, 190f, 110f, 6);
                a.B.Smoke(a.P(-62f, 0f), t - Stomp1, 0.50f, 150f, 70f, 10); a.B.Smoke(a.P(62f, 0f), t - Stomp2, 0.50f, 150f, 70f, 12);
                if (pulse > 0.03f && u < 0f)                                         // the red flash behind him as a foot comes down
                {
                    a.B.Halo(a.St.S, VegetaKiPen.MidOf(a.St.S), Vector2.One, 16f, 0.75f * pulse, Rage); a.B.Halo(a.St.S, VegetaKiPen.MidOf(a.St.S), Vector2.One, 6f, 0.95f * pulse, Rage);
                }
                float lv = Sm(Win(t, Boil + 0.10f, Stomp1 - 0.10f)) * (1f - 0.42f * Sm(Win(u, 0.15f, 0.55f))) * (1f - Sm(Win(t, 2.45f, 2.95f)));
                Glow(a, t, lv, Mathf.Max(0.35f * Sm(Win(t, 0.6f, 1f)), pulse) * (1f - Sm(Win(u, 0f, 0.4f))));
                a.Push(40f * VegetaKiScene.Knock(u, 1f));
                if (u >= 0f && a.Once(3)) { a.Wince(0.42f, Dodoria.TantrumDamage); }
                Hit(a, a.Body + new Vector2(12f, -10f), u, 84f, 2, true);
                Quake(a, 0, t >= Stomp1, ShakeStrength.Weak); Quake(a, 1, t >= Stomp2, ShakeStrength.Weak); Quake(a, 2, u >= 0f, ShakeStrength.Medium);
            });
            VegetaKiSfx.PlayOn(me, "dodoria_tantrum", 0);
            VegetaKiSfx.PlayAfter(me, "dodoria_punch", 1.58f, 1);
            DodoriaVoice.SayAfter(me, "tantrum_line", 0.1f);
            await Blow(self, Dodoria.TantrumDamage).BeforeDamage(delegate { return DodoriaAct.Until(act, TantrumHit); }).Execute(null);
            if (me.IsAlive) { await VegetaPowerCmd.Apply<StrengthPower>(me, (decimal)Dodoria.TantrumStrength, me, null, false); }
            await DodoriaAct.Until(act, 2.45f);
        }

        // ------------------------------------------------------------ Maximum Buster: a big ki ball, then beam after beam that
        // burst on the player, until it all blows up
        private const float BusterFire = 1.45f, BusterLoose = BusterFire + 0.23f, BusterLand = BusterLoose + 0.20f, BusterFirst = BusterLand + 0.24f, BusterStep = 0.15f, BusterFly = 0.11f;
        private const int BusterBeams = 8;
        private const float BusterBlast = BusterFirst + BusterStep * (BusterBeams - 1) + 0.26f;
        private static readonly (string, float)[] BusterCharge = { ("base", 0.30f), ("dip", 0.14f), ("buster_2_land", 0.11f), ("buster", 0.30f), ("buster_2_strain", 0.12f), ("buster", 0.20f), ("buster_2_strain", 9f) };
        private static readonly (string, float)[] BusterThrow = { ("fire_1a_in", 0.05f), ("fire_1_pull", 0.05f), ("fire_1b_load", 0.09f), ("fire_2_push", 0.04f), ("fire_3_blast", 0.06f), ("fire_3b_push", 0.10f), ("fire_3_blast", 9f) };

        private static string BusterPose(float t)
        {
            if (t < BusterFire) { return DodoriaAct.At(BusterCharge, t); }
            if (t < BusterFirst - 0.06f) { return DodoriaAct.At(BusterThrow, t - BusterFire); }
            if (t < BusterBlast) { float z = (t - BusterFirst + 0.06f) % BusterStep; return z > 0.02f && z < 0.08f ? "fire_3b_push" : z >= 0.08f ? "fire_3a_recoil" : "fire_3_blast"; }
            float q = t - BusterBlast;
            return q < 0.50f ? "fire_3_blast" : q < 0.62f ? "fire_2b_ease" : q < 0.70f ? "dip" : q < 0.80f ? "settle" : "base";
        }

        // his back boot stays on one spot, he steps forward from it
        private static float BusterStand(string pose)
        {
            float foot = pose.StartsWith("fire_1") ? 1810f : pose.StartsWith("fire_2") ? 1766f : pose.StartsWith("fire_3") ? 1954f : 1747f;
            return (1747f - foot) * C;
        }

        // his palms, one after the other
        private static Vector2 Palm(int i, string pose)
        {
            bool one = i % 2 == 0;
            Vector2 p = pose == "fire_3a_recoil" ? (one ? At(362.9f, 703.1f) : At(354.4f, 1061f)) : pose == "fire_3b_push" ? (one ? At(284.9f, 758.7f) : At(298.3f, 1116.4f)) : one ? At(318f, 722f) : At(322f, 1080f);
            return p + new Vector2(BusterStand("fire_3"), 0f);
        }

        internal static async Task MaximumBuster(Dodoria self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            DodoriaStage st = DodoriaStage.Of(self);
            Node2D[] lines = null;
            Vector2 chest = At(800f, 800f) + new Vector2(BusterStand("fire_1"), 0f), front = At(120f, 905f) + new Vector2(BusterStand("fire_3"), 0f), top = new Vector2(0f, (405f - 2140f) * C);
            const float ball = 44f;
            DodoriaAct act = st == null ? null : st.Begin(targets, 4.6f, BusterBlast + 0.80f, delegate (DodoriaAct a, float t)
            {
                if (lines == null) { lines = new Node2D[BusterBeams]; for (int i = 0; i < BusterBeams; i++) { lines[i] = new Node2D(); lines[i].Visible = false; a.F.Root.AddChild(lines[i]); } }
                float g = a.St.G, u = t - BusterLand, q = t - BusterBlast, last = 9f;
                for (int i = 0; i < BusterBeams; i++) { float v = t - BusterFirst - BusterStep * i - BusterFly; if (v >= 0f) { last = v; } }
                string pose = BusterPose(t);
                float stand = BusterStand(pose) + (t > 0.6f && t < BusterFire ? 1.8f * Sin(t * 80f) * Win(t, 0.7f, 1.2f) : 0f);
                a.Put(pose, stand);
                Vector2 mid = a.Body + new Vector2(6f, -6f), foot = new Vector2(mid.X, a.Foot.Y);

                // the player
                float k = u >= 0f ? 30f * Out(Win(u, 0f, 0.08f)) * (1f - Sm(Win(q, 0.55f, 0.90f))) : 0f;
                if (q >= 0f) { k += 26f * Out(Win(q, 0f, 0.07f)) * (1f - Sm(Win(q, 0.45f, 0.90f))); }
                if (u >= 0f && q < 0.5f) { k += 3f * Sin(t * 90f); }
                if (last < 0.08f && q < 0f) { k += 7f * (1f - last / 0.08f); }
                a.Push(k);
                if (u >= 0f && a.Once(10)) { a.Wince(BusterBlast - BusterLand + 0.25f, Dodoria.BusterDamage); }
                if (q >= 0.12f && a.Once(11)) { a.Wince(0.73f, 1); }
                a.B.Smoke(a.P(foot), q - 0.02f, 0.98f, 430f, 250f, 3); a.B.Smoke(a.P(foot), u - 0.02f, 0.52f, 240f, 120f, 5);

                Glow(a, t, Sm(Win(t, 0.42f, 0.80f)) * (1f - Sm(Win(q, -0.05f, 0.40f))), Sm(Win(t, 0.60f, 1.15f)) * (1f - 0.55f * Sm(Win(t, BusterFire + 0.2f, BusterFire + 0.5f))) * (1f - Sm(Win(q, -0.05f, 0.3f))));
                // the charge: ki streams in, the ball grows behind his fingertips
                if (t >= 0.52f && t < BusterFire)
                {
                    Vector2 tip = pose == "buster_2_land" ? new Vector2(1131.3f, 451.4f) : pose == "buster_2_strain" ? new Vector2(1155.7f, 419.7f) : new Vector2(1100f, 405f);
                    Vector2 m = a.P(stand + (tip.X - 1100f) * C, (tip.Y - 2140f) * C);
                    Stream(a.B, m, g, t, 0.52f, 0.68f, 0.26f, 34, 90f, 110f, 2.8f, 2.6f, Throw);
                    a.B.Ball(m, ball * (0.10f + 0.42f * Sm(Win(t, 0.52f, 1.20f)) + 0.48f * Sm(Win(t, 1.32f, BusterFire))) * (1f + 0.03f * Sin(t * 45f)), t, Throw);
                }

                // the throw: down in front of his chest, held there as he loads, then pushed out and gone, swelling
                if (t >= BusterFire && t < BusterLand)
                {
                    float w = t - BusterFire;
                    if (w < 0.19f)
                    {
                        float e = Sm(Win(w, 0f, 0.10f));
                        Vector2 p = top * ((1f - e) * (1f - e)) + (top + new Vector2(-60f, 10f)) * (2f * e * (1f - e)) + chest * (e * e) + new Vector2(8f * Sm(Win(w, 0.10f, 0.19f)), 0f);
                        a.F.Ball(a.P(p), ball * (1f + 0.10f * e), t, Throw);
                    }
                    else if (t < BusterLoose) { float e = Win(w, 0.19f, 0.23f); a.F.Ball(a.P((chest + new Vector2(8f, 0f)).Lerp(front, e)), ball * (1.1f + 0.1f * e), t, Throw); }
                    else { float e = Mathf.Pow(Win(t, BusterLoose, BusterLand), 1.4f); a.F.Shot(a.P(front), a.P(front.Lerp(mid, e)), ball * (1.20f + 0.25f * e), t, Throw, 7.5f); }
                }
                if (u >= 0f && u < 0.5f)                                             // it bursts on him
                {
                    Vector2 p = a.P(mid);
                    float f = 1f - Win(u, 0.13f, 0.27f);
                    if (u < 0.13f) { a.F.Land(p, u, 1.55f, t, Throw); }
                    else if (f > 0f) { a.F.Ring(p, 162f, 121f, t, 0.92f * f, Hot, 0.9f); a.F.Ball(p, 80f, t, Hot, 0.25f, f); }
                    a.F.Chips(a.P(foot), u, 10, 240f, 640f, 3, 8f);
                }
                if (u >= 0f && last < 0.16f && q < 0.1f) { a.F.Sparks(a.P(mid), last, 0.26f, Beam, 16, 320f, 860f, 480f, 51); }

                // thick beams, one hand after the other: out of the palm's own ball, they stop on the player and burst there
                for (int i = 0; i < BusterBeams; i++)
                {
                    float z = t - BusterFirst - BusterStep * i, fade = 1f - Win(z, 0.19f, 0.34f);
                    bool on = z >= 0f && fade > 0f && q < 0.12f;
                    lines[i].Visible = on;
                    if (z < -0.09f || fade <= 0f || q >= 0.12f) { continue; }
                    Vector2 from = a.P(Palm(i, pose));
                    if (!on) { a.F.Ball(from, 36f * Out(1f + z / 0.09f), t + i, Beam); continue; }
                    Vector2 way = a.P(On(mid, i)) - from;
                    float len = Mathf.Max(way.Length(), 1f), total = len + 330f * g, w = Win(z, 0f, BusterFly);
                    VegetaStripBeams.Smooth(lines[i], VegetaStripBeams.DodoriaOrange, t + i * 0.37f, from, way / len, Mathf.Max((len + 26f * g) * Mathf.Pow(w, 1.5f), 1f), total, 108f * g, fade, 36f * g, VegetaStripBeams.Hands, Win(z, 0.17f, 0.25f), Win(z, 0.13f, 0.18f));
                }
                for (int i = 0; i < BusterBeams; i++)
                {
                    float v = t - BusterFirst - BusterStep * i - BusterFly;
                    if (v < 0f || v >= 0.34f || q >= 0.10f) { continue; }
                    Vector2 p = a.P(On(mid, i));
                    a.F.Burst(p, 215f * Out(v / 0.06f) * (1f - 0.45f * Win(v, 0.10f, 0.34f)), t * 0.7f + i * 1.7f, Hot, (1f - Win(v, 0.12f, 0.32f)) * (1f - Win(q, 0f, 0.10f)), 5 + i);
                    a.F.Sparks(p, v, 0.32f, Hot, 10, 420f, 980f, 480f, 60 + i, 7f, 0.07f);
                    if (v < 0.26f) { a.F.Ball(p, (38f + 46f * Out(v / 0.08f)) * Mathf.Max(1f - Mathf.Pow(Win(v, 0.07f, 0.27f), 0.9f), 0.02f), t + i, Hot); }
                    Quake(a, 1 + i, true, ShakeStrength.VeryWeak);
                }
                if (q >= 0f && q < 1f)                                               // everything goes up at once
                {
                    Vector2 p = a.P(mid + new Vector2(0f, 6f));
                    a.F.Chips(a.P(foot), q, 26, 380f, 1100f, 9, 11f);
                    if (q < 0.60f) { float e = Out(q / 0.55f); a.F.Ring(a.P(foot + new Vector2(0f, 4f)), 90f + 560f * e, 22f + 118f * e, t, 1f - Win(q, 0.22f, 0.58f), Hot, 1.7f * (1f - 0.75f * Win(q, 0.08f, 0.56f))); }
                    if (q < 0.62f) { a.F.Burst(p, 470f * Out(q / 0.08f) * (1f - 0.65f * Win(q, 0.12f, 0.58f)), t * 0.7f, Hot, 1f - Win(q, 0.30f, 0.60f), 5); }
                    for (int j = 0; j < 2; j++) { a.F.Sparks(p, q - 0.02f * j, 0.62f, Hot, 16, 480f, 1450f, 650f, 20 + j, 9f, 0.07f); }
                    if (q < 0.68f) { a.F.Ball(p, (80f + 165f * Out(q / 0.18f)) * Mathf.Max(1f - Mathf.Pow(Win(q, 0.20f, 0.70f), 0.9f), 0.02f), t, Hot); }
                    a.F.Flash(p, 0.30f * (1f - Win(q, 0f, 0.10f)), new Vector3(1f, 0.86f, 0.58f));
                }
                Quake(a, 0, u >= 0f, ShakeStrength.Weak); Quake(a, 9, q >= 0f, ShakeStrength.Strong, ShakeDuration.Normal);
            });
            VegetaKiSfx.PlayOn(me, "dodoria_buster_charge", 0); VegetaKiSfx.PlayOn(me, "dodoria_buster_throw", 1); VegetaKiSfx.PlayOn(me, "dodoria_buster_beams", 2); VegetaKiSfx.PlayOn(me, "dodoria_buster_blast", 3);
            DodoriaVoice.SayAfter(me, "buster_line", 0.1f);
            await Blow(self, Dodoria.BusterDamage).BeforeDamage(delegate { return DodoriaAct.Until(act, BusterBlast); }).Execute(null);
            await DodoriaAct.Until(act, BusterBlast + 0.80f);
        }

        private static Vector2 On(Vector2 mid, int i) { return mid + new Vector2(14f + 26f * (R(i, 21) - 0.5f), (i % 2 == 0 ? -34f : 30f) + 34f * (R(i, 22) - 0.5f)); }

        // ------------------------------------------------------------ the plea: down on his knees, and he stays there
        private static readonly (string, float)[] PleaShow = { ("base", 0.30f), ("dip", 0.08f), ("plea_1_drop", 0.09f), ("plea", 0.30f), ("plea_3_shake", 0.12f), ("plea", 0.12f), ("plea_4_shake", 0.12f), ("plea", 0.14f), ("plea_3_shake", 0.12f), ("plea", 9f) };

        internal static async Task Plea(Dodoria self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            DodoriaStage st = DodoriaStage.Of(self);
            if (st != null)
            {
                st.Begging = true;
                st.Begin(targets, 1.5f, 1.4f, delegate (DodoriaAct a, float t)
                {
                    a.Put(DodoriaAct.At(PleaShow, t));
                    Puff(a, 0f, t - 0.47f, 190f, 80f, 9);
                    Quake(a, 0, t >= 0.47f, ShakeStrength.VeryWeak);
                });
            }
            VegetaKiSfx.Play(me, "dodoria_plea");
            await DodoriaVoice.Beg(self, targets);
            await CreatureCmd.GainBlock(me, (decimal)Dodoria.PleaBlock, (ValueProp)8, null, false);
        }

        // ------------------------------------------------------------ he flies away: turn, aura, lift off, and off up to the right
        private const float Lift = 1.10f, Stretch = Lift + 0.20f, Gone = 2.6f;

        internal static async Task FlyAway(Dodoria self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            DodoriaStage st = DodoriaStage.Of(self);
            DodoriaAct act = null;
            if (st != null)
            {
                HideBar(st.Node);
                act = st.Begin(targets, Gone, Gone, delegate (DodoriaAct a, float t)
                {
                    float u = t - Lift, lv = 0.95f * Sm(Win(t, Lift - 0.20f, Lift + 0.04f)), flare = 1.1f * Sm(Win(t, Lift - 0.05f, Lift + 0.05f)) * (1f - Sm(Win(t, Lift + 0.12f, Lift + 0.35f)));
                    if (u < 0f)
                    {
                        string pose = t < 0.12f ? "plea_1_drop" : t < 0.45f ? "base" : t < 0.54f ? "dip" : t < 0.60f ? "flee_0_start" : "flee";   // he gets up first
                        a.Put(pose, pose == "flee" ? 4f * Sin(t * 70f) * Win(t, 0.70f, 0.95f) - 10f * Sm(Win(t, 0.98f, Lift)) : 0f);
                    }
                    else
                    {
                        float w = Mathf.Max(0f, u - 0.20f), v = 110f * w + 1350f * w * w;
                        Vector2 at = new Vector2(v * 0.83f - 10f * (1f - Sm(Win(u, 0f, 0.1f))), (1100f - 1640f) * C - 74f * Sm(Win(u, 0f, 0.30f)) - v * 0.50f);
                        if (t < Stretch) { a.PutAt("flee", at, -6f * Sm(Win(u, 0f, 0.10f)) * (1f - Sm(Win(u, 0.10f, 0.18f))) + 14f * Sm(Win(u, 0.10f, 0.20f)), new Vector2(1100f, 1100f)); }
                        else
                        {
                            // the middle of his armour in the two drawings (1141,851 and 1021,947) stays on one path
                            float turn = -20f * (1f - Sm(Win(t, Stretch, Stretch + 0.20f))), q = t - Stretch;
                            Vector2 armour = at + new Vector2(1141f - 1100f, 851f - 1100f) * C, middle = armour + (new Vector2(1100f - 1021f, 1100f - 947f) * C).Rotated(Mathf.DegToRad(turn));
                            a.PutAt("fly", middle, turn - DodoriaStage.FlyTurn, new Vector2(1150f, 1150f));
                            lv = 0.95f * (0.70f + 0.30f * Sm(Win(q, 0f, 0.12f))); flare = Mathf.Max(0f, 0.5f * (1f - Win(q, 0f, 0.3f)));
                        }
                    }
                    Glow(a, t, lv, flare);
                    Puff(a, -10f, u, 300f, 170f, 5); a.F.Chips(a.P(-20f, 0f), u, 10, 180f, 480f, 51, 7f);
                    Quake(a, 0, u >= 0f, ShakeStrength.Weak);
                });
                act.Stay = true;
                act.After = delegate { if (st.There) { st.S.Visible = false; } };
            }
            VegetaKiSfx.Play(me, "dodoria_flee");
            DodoriaVoice.SayAfter(me, "flee_line", 0.15f);
            await DodoriaAct.Until(act, 1.60f);
            float read = DodoriaVoice.Shout(targets);                                // Vegeta calls after him
            await DodoriaAct.Until(act, Gone);
            if (read > 2f) { await Cmd.CustomScaledWait((read - 2f) * 0.7f, read - 2f, false, default(CancellationToken)); }
            DodoriaElite fight = me.CombatState == null ? null : me.CombatState.Encounter as DodoriaElite;
            if (fight != null) { fight.Escaped = true; }
            await CreatureCmd.Escape(me);
        }

        // his health bar goes and he cannot be aimed at any more, like the game's own runaways; the methods have other names in the two game versions
        private static void HideBar(NCreature node)
        {
            try
            {
                System.Reflection.MethodInfo m = AccessTools.Method(typeof(NCreature), "SetIsInteractable");
                if (m != null && m.GetParameters().Length == 2) { m.Invoke(node, new object[] { false, false }); }
                else { m = AccessTools.Method(typeof(NCreature), "ToggleIsInteractable"); if (m != null) { m.Invoke(node, new object[] { false }); } }
                m = AccessTools.Method(typeof(NCreature), "AnimateOutStateDisplay") ?? AccessTools.Method(typeof(NCreature), "AnimDisableUi");
                if (m != null && m.GetParameters().Length == 0) { m.Invoke(node, null); }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "DodoriaMoves"); }
        }

        // ------------------------------------------------------------ hurt and defeat
        private static readonly (string, float)[] HurtShow = { ("hurt_1_impact", 0.06f), ("hurt", 0.24f), ("hurt_3_recover", 0.10f) };

        internal static void Hurt(Dodoria self)
        {
            try
            {
                DodoriaStage st = DodoriaStage.Of(self);
                if (st == null || st.Fallen || st.Busy) { return; }
                int turn = st.Take();
                st.S.Material = null;
                Tween tw = st.S.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!st.Mine(turn) || st.Fallen) { return; }
                    float push = 22f * (t < 0.08f ? 1f : 1f - Mathf.Clamp((t - 0.08f) / 0.32f, 0f, 1f)), w = 1f + 1.2f * (1f - Mathf.Clamp(t / 0.14f, 0f, 1f));
                    st.S.SelfModulate = new Color(w, w, w);
                    if (st.Begging) { st.Put(t < 0.24f ? "plea_3_shake" : "plea", push * 0.5f); }   // on his knees he stays on them
                    else { st.Put(DodoriaAct.At(HurtShow, t), push); }
                }), 0f, 0.4f, 0.4);
                tw.TweenCallback(Callable.From(new Action(delegate { if (st.There) { st.S.SelfModulate = Colors.White; } if (st.Mine(turn)) { st.Rest(); } })));
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "DodoriaMoves"); }
        }

        internal const float FallSeconds = 1.55f;
        private const float Crash = 0.43f;
        private static readonly (string, float)[] FallShow = { ("hurt_1_impact", 0.07f), ("hurt", 0.17f), ("down_1_reel", 0.10f), ("down_2_fall", 0.09f), ("down_3_land", 0.08f), ("down", 99f) };

        internal static void Fall(Dodoria self)
        {
            try
            {
                DodoriaStage st = DodoriaStage.Of(self);
                if (st == null || st.Fallen) { return; }
                st.Fallen = true;                                                    // first: the stopped move must not stand him up again
                if (st.Now != null) { st.Now.Stop(); }
                int turn = st.Take();
                st.S.Material = null; st.S.SelfModulate = Colors.White; st.S.Visible = true;
                bool down = false;
                Tween tw = st.S.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!st.Mine(turn)) { return; }
                    st.Put(DodoriaAct.At(FallShow, t), 18f * Sm(Win(t, 0f, 0.2f)));
                    if (!down && t >= Crash) { down = true; VegetaKiSfx.PlayFree("android19_fall"); VegetaKiScene.Shake(ShakeStrength.Strong); }
                }), 0f, 4f, 4.0);
                tw.TweenCallback(Callable.From(new Action(delegate { if (st.Mine(turn) && st.Me.IsAlive) { st.Fallen = false; st.Rest(); } })));   // should another mod bring him back
                VegetaKiPen under = new VegetaKiPen((Node)st.Room.BackCombatVfxContainer ?? st.Room.CombatVfxContainer, "DodoriaFallBehind", 0);
                VegetaKiScene k = VegetaKiScene.Run(st.Room.CombatVfxContainer, null, st.G, 1.6f, false, delegate (VegetaKiScene s, float t)
                {
                    if (!st.There) { s.Stop(); return; }
                    float u = t - Crash;
                    Func<float, float, Vector2> p = delegate (float x, float y) { return st.Global(x + 18f, y); };
                    s.Back.Smoke(p(0f, 0f), u, 1.0f, 360f, 190f, 3); s.Back.Smoke(p(0f, 0f), u, 0.8f, 250f, 150f, 12);
                    s.Front.Smoke(p(20f, 6f), u - 0.04f, 0.85f, 330f, 105f, 9); s.Front.Smoke(p(-10f, 8f), u - 0.10f, 0.8f, 230f, 85f, 15); s.Front.Chips(p(0f, 0f), u, 12, 180f, 520f, 44, 8f);
                });
                if (k == null) { under.Free(); } else { k.Back = under; }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "DodoriaMoves"); }
        }
    }
}
