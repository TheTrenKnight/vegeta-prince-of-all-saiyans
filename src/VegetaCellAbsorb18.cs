using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // Semi-Perfect Cell absorbs Android 18.
    // Played by VegetaCellBossBrain.BecomePerfect in place of the plain flash and picture swap.
    public static class VegetaCellAbsorb18
    {
        public const float SwapAt = 2.30f;
        private const float Length = 3.0f;
        private const string Dir = "res://Vegeta/Images/Cell/";
        private const float K = 520f / 1448f;
        private const float JugL = 200f;
        private const float JugW = 82f;
        private const float AngOpen = 140f;
        private const float AngOver = 160f;
        private const float AngNub = 115f;
        private const float Nub = 0.24f;
        private const float HerX = 300f;
        private const float HerH = 380f;
        private const float LegCut = 462f;
        private static readonly Vector2 Centre = new Vector2(660f, 330f);
        private static readonly Vector2 Pivot = new Vector2(404f, 774f);     // the curl's end on his 2172x1448 canvas
        private static readonly Color Jug = new Color(0.86f, 0.74f, 0.58f);
        private static readonly Color JugLight = new Color(0.93f, 0.85f, 0.71f);
        private static readonly Color JugShade = new Color(0.74f, 0.6f, 0.45f);
        private static readonly Color JugLine = new Color(0.17f, 0.1f, 0.06f);
        private static readonly Color Ridge = new Color(0.5f, 0.38f, 0.27f);
        private static readonly Color MouthIn = new Color(0.4f, 0.26f, 0.16f);
        private static readonly Color MouthDeep = new Color(0.24f, 0.14f, 0.08f);
        private static readonly Color Navy = new Color(0.2f, 0.18f, 0.36f);
        private static readonly Color NavyLight = new Color(0.36f, 0.33f, 0.58f);
        private static readonly Color Green = new Color(0.5f, 1f, 0.45f);

        private static Texture2D Load(string name)
        {
            string p = Dir + name + ".png";
            return ResourceLoader.Exists(p, "") ? ResourceLoader.Load<Texture2D>(p, null, ResourceLoader.CacheMode.Reuse) : null;
        }

        // 0 when it cannot play (the caller then swaps his picture with the old flash)
        public static float Play(Creature boss)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Node2D root = VegetaCellStage.ModelRoot(boss);
                NCombatRoom room = NCombatRoom.Instance;
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (s == null || root == null || layer == null || s.Texture == null || !GodotObject.IsInstanceValid(s)) { return 0f; }
                Texture2D t1 = Load("cell_semi_tail_1"), t2 = Load("cell_semi_tail_2"), t4 = Load("cell_semi_tail_4"), t5 = Load("cell_semi_tail_5");
                Texture2D open = Load("cell_semi_tail_3_open"), soft = Load("cell_semi_tail_3_soft"), her = Load("cell_android18");
                if (t1 == null || t2 == null || t4 == null || t5 == null || open == null || soft == null || her == null) { return 0f; }
                Texture2D[] f = new Texture2D[5]; f[0] = t1; f[1] = t2; f[2] = soft; f[3] = t4; f[4] = t5;
                VegetaCellSemiMoves.Play(s, f, VegetaCellSemiMoves.Times(0.30f, 0.45f, 0.60f, 1.75f, 1.85f, 1.95f));
                float fx = s.FlipH ? -1f : 1f;
                Node2D stage = new Node2D();
                stage.ShowBehindParent = true;
                stage.Scale = new Vector2(fx / K, 1f / K);
                stage.Position = s.Offset + new Vector2(-fx * Centre.X / K, -Centre.Y / K);
                s.AddChild(stage);
                Sprite2D a18 = new Sprite2D();
                a18.Texture = her; a18.Centered = false;
                float sa = HerH / her.GetHeight();
                a18.Scale = new Vector2(sa, sa);
                stage.AddChild(a18);
                Node2D jug = MakeJug();
                jug.Visible = false;
                stage.AddChild(jug);
                Vector2 piv = Centre + (Pivot - new Vector2(1086f, 724f)) * K;
                // his own pixels over the softened curl, faded out while the jug is big
                Sprite2D hard = new Sprite2D();
                hard.Texture = open; hard.Centered = s.Centered; hard.Offset = s.Offset; hard.FlipH = s.FlipH; hard.Visible = false;
                s.AddChild(hard);
                // light on the battle layer, placed through the stage
                Vector2 body = Centre + new Vector2(10f, -30f);
                Sprite2D glowBody = VegetaCellSemiMoves.Glow(layer, stage.ToGlobal(body), 204.8f * Unit(stage), -1);
                Vector2 glowScale = new Vector2(glowBody.Scale.X, glowBody.Scale.X * 4.5f / 3.2f);
                Sprite2D flash = VegetaCellSemiMoves.Glow(layer, stage.ToGlobal(body), 448f * Unit(stage), 5);
                Line2D ring = new Line2D(); ring.ZIndex = 5; layer.AddChildSafely(ring);
                Vector2 rootHome = root.Position;
                bool swapped = false;
                Tween tw = stage.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    try
                    {
                        if (!GodotObject.IsInstanceValid(s) || !GodotObject.IsInstanceValid(stage)) { return; }
                        Draw(t, s, root, rootHome, stage, a18, jug, hard, soft, piv, glowBody, glowScale, flash, ring, body);
                        if (t >= SwapAt && !swapped)
                        {
                            swapped = true;
                            VegetaCellStage.ShowPhase(boss, 2, false);
                        }
                    }
                    catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] absorb tick: " + ex.Message); }
                }), 0f, Length, Length);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (GodotObject.IsInstanceValid(root)) { root.Position = rootHome; }
                    if (!swapped) { VegetaCellStage.ShowPhase(boss, 2, false); }
                    Free(hard); Free(glowBody); Free(flash); Free(ring); Free(stage);
                })));
                return SwapAt;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Cell] Absorb Android 18 fx failed: " + ex.Message);
                return 0f;
            }
        }

        // global px per stage px
        private static float Unit(Node2D stage) { return Math.Abs(stage.GlobalScale.Y); }

        private static float EaseOut(float x) { float u = Mathf.Clamp(x, 0f, 1f); return 1f - (1f - u) * (1f - u) * (1f - u); }
        private static float EaseIo(float x) { float u = Mathf.Clamp(x, 0f, 1f); return u * u * (3f - 2f * u); }

        private static void Draw(float t, Sprite2D s, Node2D root, Vector2 rootHome, Node2D stage, Sprite2D a18, Node2D jug, Sprite2D hard,
            Texture2D soft, Vector2 piv, Sprite2D glowBody, Vector2 glowScale, Sprite2D flash, Line2D ring, Vector2 body)
        {
            bool open = s.Texture == soft;
            // his glow and shake before the swap
            float glowing = 0f;
            if (t >= 1.95f && t < SwapAt)
            {
                float u = (t - 1.95f) / 0.35f;
                glowing = Mathf.Clamp(u * 1.2f, 0f, 1f);
                s.Modulate = Colors.White.Lerp(new Color(1.4f, 1.9f, 1.3f), glowing);
                if (GodotObject.IsInstanceValid(root)) { root.Position = rootHome + new Vector2(3f * Mathf.Sin(t * 120f) * u * Unit(stage), 0f); }
            }
            else if (t >= SwapAt && GodotObject.IsInstanceValid(root)) { root.Position = rootHome; }
            // the jug: grows out of the curl's end, pulses, shrinks to the nub
            float sc = Nub; float ang = AngNub;
            if (t >= 0.60f && t < 0.85f) { sc = Mathf.Lerp(Nub, 1f, EaseOut((t - 0.60f) / 0.25f)); ang = Mathf.Lerp(AngOpen, AngOver, EaseIo((t - 0.65f) / 0.2f)); }
            else if (t >= 0.85f && t < 1.30f) { sc = 1f + 0.04f * Mathf.Sin((t - 0.85f) * 26f); ang = AngOver + 2f * Mathf.Sin((t - 0.85f) * 13f); }
            else if (t >= 1.30f && t < 1.50f) { float u = EaseIo((t - 1.30f) / 0.2f); sc = Mathf.Lerp(1f, Nub, u); ang = Mathf.Lerp(AngOver, AngNub, u); }
            jug.Visible = open;
            jug.Position = piv;
            jug.Rotation = Mathf.DegToRad(ang);
            jug.Scale = new Vector2(sc, sc < 1f ? Mathf.Lerp(0.34f, 1f, (sc - Nub) / (1f - Nub)) : sc);
            float softF = Mathf.Clamp((sc - Nub) / (0.5f - Nub), 0f, 1f);
            hard.Visible = open;
            hard.Offset = s.Offset; hard.FlipH = s.FlipH;
            hard.Modulate = new Color(1f, 1f, 1f, 1f - softF);
            // Android 18: whole until the jug is over her, then only her legs below its lower edge, drawn up into it
            Texture2D ht = a18.Texture;
            float sa = HerH / ht.GetHeight();
            float top = 590f - HerH;
            a18.RegionEnabled = false;
            a18.Position = new Vector2(HerX - ht.GetWidth() * sa / 2f, top);
            a18.Visible = t < 1.32f && (t < 0.60f || open);
            if (t >= 0.78f && t < 1.32f)
            {
                float suck = EaseIo((t - 1.05f) / 0.27f);
                float lift = Mathf.Lerp(0f, 590f - LegCut + 6f, suck);
                float kick = t > 0.85f ? 3f * Mathf.Sin(t * 30f) : 0f;
                float cut = (LegCut + lift - top) / sa;
                a18.Visible = a18.Visible && cut < ht.GetHeight() - 2f;
                a18.RegionEnabled = true;
                a18.RegionRect = new Rect2(0f, cut, ht.GetWidth(), Math.Max(1f, ht.GetHeight() - cut));
                a18.Position = new Vector2(HerX - ht.GetWidth() * sa / 2f + kick - 30f * suck, LegCut);
            }
            // light: the green body glow, the white flash, the ring
            float uu = Unit(stage);
            glowBody.GlobalPosition = stage.ToGlobal(body);
            glowBody.Scale = glowScale * (1f + 0.4f * glowing);
            float bodyA = glowing * 0.8f;
            if (t >= SwapAt) { bodyA = Mathf.Clamp(1f - (t - SwapAt) / 0.6f, 0f, 1f) * 0.8f; }
            glowBody.Modulate = new Color(Green.R, Green.G, Green.B, bodyA);
            float fa = Mathf.Clamp((t - 2.23f) / 0.07f, 0f, 1f) * Mathf.Clamp(1f - (t - SwapAt) / 0.35f, 0f, 1f);
            flash.GlobalPosition = stage.ToGlobal(body);
            flash.Modulate = new Color(1f, 1f, 0.95f, 0.95f * fa);
            ring.ClearPoints();
            float ru = (t - SwapAt) / 0.6f;
            if (ru > 0f && ru < 1f)
            {
                for (int i = 0; i <= 40; i++)
                {
                    float a = Mathf.Tau * i / 40f;
                    ring.AddPoint(stage.ToGlobal(new Vector2(Centre.X, 585f) + new Vector2(Mathf.Cos(a) * (60f + 330f * ru), Mathf.Sin(a) * (14f + 70f * ru))));
                }
                ring.DefaultColor = new Color(0.7f, 1f, 0.6f, 0.85f * (1f - ru));
                ring.Width = (8f * (1f - ru) + 1f) * uu;
            }
        }

        // ------------------------------------------------------------ the jug (local: +x from the neck at 0,0 to the mouth at JugL,0)
        private static float Hw(float s)
        {
            if (s < 0.6f) { float u = Mathf.Clamp((s - 0.1f) / 0.5f, 0f, 1f); return JugW * (0.32f + 0.68f * u * u * (3f - 2f * u)); }
            float v = (s - 0.6f) / 0.4f;
            return JugW * (1f - 0.14f * v * v);
        }

        private static Polygon2D Poly(List<Vector2> pts, Color c)
        {
            Polygon2D p = new Polygon2D(); p.Polygon = pts.ToArray(); p.Color = c; p.Antialiased = true; return p;
        }

        private static Line2D Line(List<Vector2> pts, Color c, float w, bool closed)
        {
            Line2D l = new Line2D(); l.Points = pts.ToArray(); l.DefaultColor = c; l.Width = w; l.Closed = closed; l.Antialiased = true;
            l.JointMode = Line2D.LineJointMode.Round; l.BeginCapMode = Line2D.LineCapMode.Round; l.EndCapMode = Line2D.LineCapMode.Round;
            return l;
        }

        private static List<Vector2> Ellipse(Vector2 c, float rx, float ry)
        {
            List<Vector2> e = new List<Vector2>();
            for (int i = 0; i < 36; i++) { float a = Mathf.Tau * i / 36f; e.Add(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry)); }
            return e;
        }

        private static Node2D MakeJug()
        {
            Node2D n = new Node2D();
            int steps = 30;
            List<Vector2> top = new List<Vector2>(); List<Vector2> bot = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                float s = (float)i / steps;
                top.Add(new Vector2(s * JugL, -Hw(s))); bot.Add(new Vector2(s * JugL, Hw(s)));
            }
            List<Vector2> outline = new List<Vector2>(top);
            for (int i = bot.Count - 1; i >= 0; i--) { outline.Add(bot[i]); }
            n.AddChild(Poly(outline, Jug));
            // light along the upper side, shade along the lower
            List<Vector2> lt = new List<Vector2>(top);
            for (int i = steps; i >= 0; i--) { float s = (float)i / steps; lt.Add(new Vector2(s * JugL, -Hw(s) * 0.25f)); }
            n.AddChild(Poly(lt, JugLight));
            List<Vector2> sh = new List<Vector2>(bot);
            for (int i = steps; i >= 0; i--) { float s = (float)i / steps; sh.Add(new Vector2(s * JugL, Hw(s) * 0.62f)); }
            n.AddChild(Poly(sh, JugShade));
            // ridges: thin curved lines across the body, from the top edge two-thirds of the way down
            for (int j = 0; j < 6; j++)
            {
                float s = 0.34f + 0.09f * j;
                List<Vector2> r = new List<Vector2>();
                for (int q = 0; q < 9; q++)
                {
                    float u = q / 8f;
                    r.Add(new Vector2(s * JugL - 9f * Mathf.Sin(u * Mathf.Pi), Mathf.Lerp(-Hw(s) * 0.82f, Hw(s) * 0.38f, u)));
                }
                n.AddChild(Line(r, Ridge, 1.8f, false));
            }
            n.AddChild(Line(outline, JugLine, 3.2f, true));
            // the mouth: a thick lighter lip, dark inside
            float mx = JugL; float my = Hw(1f);
            n.AddChild(Poly(Ellipse(new Vector2(mx, 0f), my * 0.36f, my * 0.98f), JugLight));
            n.AddChild(Poly(Ellipse(new Vector2(mx + 1f, 0f), my * 0.25f, my * 0.78f), MouthIn));
            n.AddChild(Poly(Ellipse(new Vector2(mx - 3f, my * 0.1f), my * 0.15f, my * 0.55f), MouthDeep));
            n.AddChild(Line(Ellipse(new Vector2(mx + 1f, 0f), my * 0.25f, my * 0.78f), JugLine, 2f, true));
            n.AddChild(Line(Ellipse(new Vector2(mx, 0f), my * 0.36f, my * 0.98f), JugLine, 3.2f, true));
            // the collar: his stinger's navy base round the neck, outlined only on the jug's side (its back lies under his tail end)
            float cr = Hw(0f) * 1.45f;
            n.AddChild(Poly(Ellipse(new Vector2(JugL * 0.02f, 0f), JugL * 0.11f, cr), Navy));
            List<Vector2> hl = new List<Vector2>();
            for (int i = 10; i < 20; i++) { float a = Mathf.Tau * i / 20f; hl.Add(new Vector2(Mathf.Cos(a) * JugL * 0.06f, -cr * 0.35f + Mathf.Sin(a) * cr * 0.42f)); }
            n.AddChild(Line(hl, NavyLight, 3f, false));
            List<Vector2> arc = new List<Vector2>();
            for (int i = 0; i <= 18; i++) { float a = -Mathf.Pi / 2f + Mathf.Pi * i / 18f; arc.Add(new Vector2(JugL * 0.02f + Mathf.Cos(a) * JugL * 0.11f, Mathf.Sin(a) * cr)); }
            n.AddChild(Line(arc, JugLine, 3f, false));
            return n;
        }

        private static void Free(Node n)
        {
            if (n != null && GodotObject.IsInstanceValid(n)) { n.QueueFree(); }
        }
    }
}
