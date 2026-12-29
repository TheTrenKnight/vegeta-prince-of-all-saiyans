using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    // The scouter scans the enemies again when the player presses the button on its ear piece.
    // - The level is the one of the scan after his fly-in, times the part of its HP that is left.
    // - Green above half of its HP, yellow above a quarter, red below.
    // - Only where the scouter bar is there (every form of Vegeta; the fusions have none). Looks only, and only on the screen of the
    //   player who pressed.
    internal static class VegetaRescan
    {
        private const float Climb = 0.45f, Stay = 1.55f, Gone = 1.85f;
        private static readonly Color Green = Color.Color8(120, 255, 140), Yellow = Color.Color8(255, 226, 110), Red = Color.Color8(255, 110, 96);
        private static readonly string[] LeftWords = { "{0}% left", "Queda {0} %", "Осталось {0}%", "残り{0}%", "剩余{0}%" }, ScanWords = { "scanning", "escaneando", "сканирование", "スキャン中", "扫描中" };

        private sealed class Level { internal decimal Full; internal int Form; }
        private static readonly ConditionalWeakTable<Creature, Level> s_levels = new ConditionalWeakTable<Creature, Level>();

        internal sealed class Foe
        {
            internal Creature Who;
            internal decimal Full;
            internal int Form;
            internal Rect2 At, Body;
            internal Rect2 Row;                            // its intents
            internal bool Seen, Rolls;
            internal Control Tag;                          // draws the ring and the lens, in the screen's own measure
            internal Label Small;
            internal string Number = "";
            internal float Digits, Clock;
            internal int Index;
            internal Color Colour = Green;
            internal float Fade = 1f;
            internal bool Held;
            internal Vector2 Head;
            internal float Radius;
            internal bool RingOnly;                        // the scouter cards: their one lens is at his eye
            internal float Heat, Crack, Burst = -1f;       // red, cracked, seconds since it burst (the scan after his fly-in)
            internal Vector2 Shake;
        }

        internal sealed class Batch
        {
            internal Node2D Root;
            internal VegetaScouterScan Scan;
            internal readonly List<Foe> Foes = new List<Foe>();
            internal float Clock;
        }

        private static Batch s_now;

        /// <summary>The button was pressed: scan every living enemy. False when a scan still runs or there is nobody to scan.</summary>
        internal static bool Start(Creature me)
        {
            NCombatRoom room = NCombatRoom.Instance;
            if (s_now != null && GodotObject.IsInstanceValid(s_now.Root) && !s_now.Root.IsQueuedForDeletion()) { return false; }
            s_now = null;
            if (room == null || room.CombatVfxContainer == null || me == null || me.CombatState == null) { return false; }
            Batch b = new Batch { Root = new Node2D { Name = "VegetaRescan", ZIndex = 30 } };
            foreach (Creature c in me.CombatState.HittableEnemies) { if (c != null && c.IsAlive && c.Monster != null) { b.Foes.Add(new Foe { Who = c }); } }
            if (b.Foes.Count == 0) { b.Root.Free(); return false; }
            room.CombatVfxContainer.AddChild(b.Root);
            if (!Build(b)) { b.Root.QueueFree(); return false; }
            s_now = b;
            VegetaKiSfx.PlayFrom(me, "vegeta_scouter_scan", VegetaScouterPose.ScanSlot, VegetaScouterPose.ScanLock - Climb);
            Tween tw = b.Root.CreateTween();
            tw.TweenMethod(Callable.From<float>(t => Show(b, t)), 0f, Gone, Gone);
            tw.TweenCallback(Callable.From(new Action(delegate { End(b); })));
            return true;
        }

        internal static void ForgetFights() { if (s_now != null) { End(s_now); } }

        private static void End(Batch b) { if (s_now == b) { s_now = null; } if (GodotObject.IsInstanceValid(b.Root)) { b.Root.QueueFree(); } }

        internal static void Keep(Creature c, decimal level) { if (c != null) { s_levels.GetValue(c, x => new Level { Full = Math.Max(1m, level), Form = VegetaPowerLevel.FormOf(x) }); } }

        private static float S(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }

        private static float Left(Creature c) { return c.MaxHp <= 0 ? 0f : Mathf.Clamp((float)c.CurrentHp / c.MaxHp, 0f, 1f); }

        private static Color ColourOf(Creature c) { float left = Left(c); return left > 0.5f ? Green : left > 0.25f ? Yellow : Red; }

        private static Vector2 Light(Creature c) { float left = Left(c); return new Vector2(left <= 0.5f && left > 0.25f ? 1f : 0f, left <= 0.25f ? 1f : 0f); }

        private static decimal FullOf(Creature c)
        {
            int form = VegetaPowerLevel.FormOf(c);
            Level kept = s_levels.GetValue(c, x => new Level { Full = Math.Max(1m, VegetaPowerLevel.Of(x)), Form = form });
            if (kept.Form != form) { kept.Form = form; kept.Full = Math.Max(1m, VegetaPowerLevel.Of(c)); }
            return kept.Full;
        }

        internal static decimal Part(Creature c) { return c.MaxHp <= 0 ? 0m : Math.Max(0m, Math.Min(1m, (decimal)c.CurrentHp / c.MaxHp)); }

        private static string Say(decimal n) { return n.ToString("N0", CultureInfo.InvariantCulture); }

        private static void Show(Batch b, float t)
        {
            if (!GodotObject.IsInstanceValid(b.Root) || b.Root.IsQueuedForDeletion()) { return; }
            try
            {
                float step = t - b.Clock, shown = S(0f, 0.12f, t) * (1f - S(Stay, Gone, t));
                b.Clock = t;
                b.Scan.ShowRescan(t / Climb, t, Light);
                for (int i = 0; i < b.Foes.Count; i++)
                {
                    Foe f = b.Foes[i];
                    if (f.Tag == null) { continue; }
                    if (Here(f.Who) && VegetaPowerLevel.FormOf(f.Who) != f.Form) { Again(b, f); if (f.Tag == null) { continue; } }
                    if (!Here(f.Who)) { f.Fade = Mathf.MoveToward(f.Fade, 0f, step / 0.15f); }
                    f.Tag.Visible = shown * f.Fade > 0.01f;
                    if (!f.Tag.Visible) { continue; }
                    bool rolls = t < Climb;
                    decimal full = f.Full, now = Math.Max(1m, Math.Round(full * Part(f.Who)));
                    if (rolls) { now = Math.Floor(full * (decimal)(0.1 + 1.2 * VegetaKiPen.Rnd((int)(t * 25f), 31 + i))); }
                    Color c = ColourOf(f.Who);
                    f.Number = Say(now); f.Colour = c; f.Rolls = rolls; f.Clock = t;
                    Follow(f);
                    f.Small.Text = rolls ? VegetaFormBar.Own(ScanWords) : string.Format(CultureInfo.InvariantCulture, VegetaFormBar.Own(LeftWords), Math.Max(1, Mathf.RoundToInt(100f * Left(f.Who))));
                    f.Tag.Modulate = new Color(1f, 1f, 1f, shown * f.Fade); f.Tag.QueueRedraw();
                }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] rescan stopped: " + ex.Message); End(b); }
        }

        internal static bool Here(Creature c) { return c != null && c.IsAlive && c.CombatState != null; }

        // he changed form while his reading was up: a new one, as wide as the new number, off the others
        private static void Again(Batch b, Foe f)
        {
            if (GodotObject.IsInstanceValid(f.Tag)) { f.Tag.Visible = false; f.Tag.QueueFree(); }
            f.Tag = null;
            Measure(f);
            Beside(b, f);
            Arrange(b);
        }

        private static bool Build(Batch b)
        {
            Vector2 lens;
            if (!VegetaFormBar.Crosshair(out lens)) { return false; }
            Transform2D screen = b.Root.GetGlobalTransformWithCanvas().AffineInverse();
            List<Creature> who = new List<Creature>();
            foreach (Foe f in b.Foes) { who.Add(f.Who); }
            VegetaScouterScan.Aside = true;
            try { b.Scan = new VegetaScouterScan(b.Root, b.Root.ToLocal(lens), (screen * Vector2.Zero).Y, 2.07f, false, who); }
            finally { VegetaScouterScan.Aside = false; }
            for (int i = 0; i < b.Foes.Count; i++) { b.Foes[i].Index = i; Measure(b.Foes[i]); Beside(b, b.Foes[i]); }
            Arrange(b);
            return true;
        }

        /// <summary>A lens and a ring for each of <who> on <root>, for the scouter cards and the scan after his fly-in; the caller moves them with Tell.</summary>
        internal static Batch Lenses(Node2D root, IEnumerable<Creature> who, bool ringOnly)
        {
            Batch b = new Batch { Root = root };
            foreach (Creature c in who) { if (c != null && c.IsAlive && c.Monster != null) { b.Foes.Add(new Foe { Who = c, Index = b.Foes.Count, RingOnly = ringOnly }); } }
            foreach (Foe f in b.Foes) { Measure(f); Beside(b, f); }
            Arrange(b);
            return b;
        }

        internal static void Tell(Batch b, float t, float alpha)
        {
            foreach (Foe f in b.Foes) { if (f.Tag != null && !f.RingOnly && f.Row.Size.X <= 0f && Intents(f).Size.X > 0f) { Arrange(b); break; } }   // the intents came up after it began
            foreach (Foe f in b.Foes)
            {
                if (f.Tag == null) { continue; }
                f.Clock = t; f.Tag.Visible = alpha > 0.01f && Here(f.Who);
                if (!f.Tag.Visible) { continue; }
                Follow(f);
                f.Small.Visible = !f.RingOnly && f.Burst < 0f;
                f.Small.Position = f.At.Position + f.Shake + new Vector2(0f, 64f * VegetaScanLens.U - 14f);
                f.Tag.Modulate = new Color(1f, 1f, 1f, alpha); f.Tag.QueueRedraw();
            }
        }

        internal static string Left(bool scanning, Creature c) { return scanning ? VegetaFormBar.Own(ScanWords) : string.Format(CultureInfo.InvariantCulture, VegetaFormBar.Own(LeftWords), Math.Max(1, Mathf.RoundToInt(100f * Left(c)))); }

        private static void Follow(Foe f) { Rect2 now; if (VegetaScouterScan.BoxOf(f.Who, out now)) { f.Body = now; } }

        private static Vector2 HeadOf(Foe f, out float radius)
        {
            Vector2 head = VegetaScanLens.Head(f.Who, f.Body, f.Form, out radius);
            if (Here(f.Who) && !VegetaScanLens.Stray) { f.Held = true; f.Head = head - f.Body.Position; f.Radius = radius; }
            else if (f.Held) { head = f.Body.Position + f.Head; radius = f.Radius; }
            return head;
        }

        private static void Measure(Foe f) { f.Seen = VegetaScouterScan.BoxOf(f.Who, out f.Body); f.Full = FullOf(f.Who); f.Form = VegetaPowerLevel.FormOf(f.Who); }

        // the top of its intents on the screen, and how wide they are
        private static Rect2 Intents(Foe f)
        {
            Rect2 row = new Rect2(f.Body.GetCenter().X, f.Body.Position.Y - 20f, 0f, 0f);
            NCreature node = NCombatRoom.Instance == null ? null : NCombatRoom.Instance.GetCreatureNode(f.Who);
            if (node == null || node.IntentContainer == null) { return row; }
            bool any = false;
            foreach (Node child in node.IntentContainer.GetChildren(false))
            {
                Control c = child as Control;
                if (c == null || c.IsQueuedForDeletion() || !c.Visible) { continue; }
                row = any ? row.Merge(c.GetGlobalRect()) : c.GetGlobalRect(); any = true;
            }
            return row;
        }

        private static void Arrange(Batch b)
        {
            const float u = VegetaScanLens.U;
            float edge = b.Root.GetViewportRect().Size.X - 6f, gap = VegetaScanLens.Gap * u, high = VegetaScanLens.High * u;
            List<Foe> row = new List<Foe>();
            foreach (Foe f in b.Foes) { if (f.Tag != null && f.Seen && (f.At.Size.X <= 0f || Here(f.Who))) { row.Add(f); } }
            bool small = row.Count > 3;
            foreach (Foe f in row)
            {
                string most = Say(f.Full);
                f.Digits = (most.Length > 30 ? 15.5f : small || most.Length > 20 ? 17f : 21f) * u;
                float wide = Math.Max(134f * u, VegetaScanLens.Wide(most, f.Digits) + 24f * u), r;
                Rect2 intents = f.Row = Intents(f);
                float x = VegetaScanLens.Head(f.Who, f.Body, f.Form, out r).X - wide * 0.5f, y = intents.Position.Y - 14f * u - high;
                if (y < 84f)                               // under the bar at the top
                {
                    y = 84f;
                    if (intents.Size.X > 0f && y + high > intents.Position.Y) { x = intents.End.X + 12f + wide <= edge ? intents.End.X + 12f : intents.Position.X - 12f - wide; }
                }
                f.At = new Rect2(x, y, wide, high);
            }
            row.Sort((p, q) => p.At.GetCenter().X.CompareTo(q.At.GetCenter().X));
            for (int i = 0; i < row.Count; i++)
            {
                float x = Math.Max(row[i].At.Position.X, 6f);
                for (int j = 0; j < i; j++) { if (SameRow(row[i], row[j], high)) { x = Math.Max(x, row[j].At.End.X + gap); } }
                row[i].At.Position = new Vector2(x, row[i].At.Position.Y);
            }
            float last = edge;
            for (int i = row.Count - 1; i >= 0; i--)
            {
                float x = Math.Min(row[i].At.Position.X, last - row[i].At.Size.X);
                for (int j = i + 1; j < row.Count; j++) { if (SameRow(row[i], row[j], high)) { x = Math.Min(x, row[j].At.Position.X - gap - row[i].At.Size.X); } }
                row[i].At.Position = new Vector2(x, row[i].At.Position.Y);
            }
            foreach (Foe f in row) { f.Small.Position = f.At.Position + new Vector2(0f, 64f * u - 14f); f.Small.Size = new Vector2(f.At.Size.X, 28f); }
        }

        private static bool SameRow(Foe a, Foe b, float high) { return Math.Abs(a.At.Position.Y - b.At.Position.Y) < high + 4f * VegetaScanLens.U; }

        private static void Beside(Batch b, Foe f)
        {
            f.At = new Rect2(); f.Held = false;
            if (!f.Seen) { return; }
            f.Small = VegetaFormBar.Words("", Mathf.RoundToInt(14f * VegetaScanLens.U), HorizontalAlignment.Center);
            f.Small.AddThemeColorOverride("font_color", Color.Color8(225, 235, 225));
            Control tag = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            tag.Draw += () =>
            {
                float radius;
                Vector2 head = HeadOf(f, out radius);
                VegetaScanLens.Clear(ref head, ref radius, f.Row);
                if (f.Burst >= 0f) { VegetaScanLens.Burst(tag, f.At, f.Burst); return; }
                VegetaScanLens.Ring(tag, head, radius, f.Index, f.Clock);
                if (!f.RingOnly) { VegetaScanLens.Lens(tag, new Rect2(f.At.Position + f.Shake, f.At.Size), f.Number, f.Digits, f.Colour, f.Index, f.Clock, f.Rolls, f.Heat, f.Crack); }
            };
            tag.AddChild(f.Small);
            b.Root.AddChild(tag);
            Vector2 zoom = b.Root.GetGlobalTransform().Scale;
            tag.Position = b.Root.ToLocal(Vector2.Zero); tag.Scale = new Vector2(1f / Mathf.Max(0.01f, zoom.X), 1f / Mathf.Max(0.01f, zoom.Y));
            f.Tag = tag;
        }
    }
}
