using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // Super Perfect Cell's lightning, live.
    public static class VegetaCellLightning
    {
        private const string NodeName = "CellLightning";
        private const string SheetFile = "res://Vegeta/Images/Cell/cell_lightning_bolts.png";
        private const int Groups = 12;   // every bolt has its own rhythm

        private static readonly float[][] Bolts =
        {
            new float[] { 0, 0, 300, 315, -264f, -134f },
            new float[] { 304, 0, 154, 132, -271f, -376f },
            new float[] { 462, 0, 209, 210, -180f, -481f },
            new float[] { 675, 0, 234, 160, -87f, -645f },
            new float[] { 0, 319, 194, 176, -36f, -300f },
            new float[] { 198, 319, 197, 335, 116f, -421f },
            new float[] { 399, 319, 180, 149, 163f, -192f },
            new float[] { 583, 319, 258, 278, 198f, 33f },
            new float[] { 845, 319, 154, 157, 142f, 390f },
            new float[] { 0, 658, 198, 127, 12f, 609f },
            new float[] { 202, 658, 189, 109, -131f, 512f },
            new float[] { 395, 658, 366, 158, -139f, 334f },
        };

        // horn tips, neck, hips, knees, feet: x, y from the middle of the picture (picture pixels); first the standing picture, then hit pictures 1 to 7
        private static readonly float[][] Joints =
        {
            new float[] { -65f, -660f, -95f, -330f, -125f, -40f, -85f, 210f, -20f, 610f },
            new float[] { 230f, -570f, 80f, -290f, -100f, 60f, -130f, 280f, 40f, 610f },
            new float[] { 330f, -390f, 90f, -250f, -100f, 50f, -150f, 310f, 50f, 600f },
            new float[] { -130f, -450f, 50f, -210f, -20f, 60f, -180f, 240f, -230f, 590f },
            new float[] { -290f, -170f, -20f, -20f, 20f, 200f, -20f, 370f, 110f, 620f },
            new float[] { -300f, 0f, -30f, 180f, -20f, 400f, -40f, 500f, 0f, 610f },
            new float[] { -300f, 150f, -60f, 270f, 20f, 440f, -60f, 530f, -30f, 640f },
            new float[] { -200f, -310f, 10f, -60f, 20f, 180f, -60f, 360f, 20f, 620f },
        };

        private sealed class State
        {
            public Node2D Node;
            public Sprite2D Model;
            public Creature Who;
            public Sprite2D[] Show = new Sprite2D[Groups];
            public float[] Clock = new float[Groups], Life = new float[Groups], Next = new float[Groups];
            public int[] Round = new int[Groups];
            public float[][] Bolt = new float[Groups][];
            public Texture2D Seen;
            public int Hurt;
            public float Last;
        }

        public static void Set(Creature creature, bool on)
        {
            try
            {
                Sprite2D model = VegetaCellStage.ModelSprite(creature);
                Node holder = model != null ? model.GetParent() : null;
                if (holder == null) { return; }
                Node old = holder.GetNodeOrNull(NodeName);
                if (!on)
                {
                    if (old != null) { old.QueueFree(); }
                    return;
                }
                if (old != null || !ResourceLoader.Exists(SheetFile)) { return; }
                Texture2D sheet = ResourceLoader.Load<Texture2D>(SheetFile);
                if (sheet == null) { return; }
                State a = new State();
                a.Node = new Node2D();
                a.Model = model;
                a.Who = creature;
                a.Node.Name = NodeName;
                a.Node.Position = model.Position;
                a.Node.Scale = model.Scale.Abs();
                holder.AddChild(a.Node);
                for (int g = 0; g < Groups; g++)
                {
                    Sprite2D s = new Sprite2D();
                    s.Name = "Bolt" + (g + 1);
                    s.Texture = sheet;
                    s.RegionEnabled = true;
                    s.Visible = false;
                    s.ZIndex = 2;
                    a.Node.AddChild(s);
                    a.Show[g] = s;
                    a.Next[g] = 0.05f * (g * 5 % Groups);
                }
                Tween t = a.Node.CreateTween();
                t.SetLoops(0);
                t.TweenMethod(Callable.From<float>(delegate (float now) { Tick(a, now); }), 0f, 3600f, 3600.0);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] lightning skipped: " + ex.Message); }
        }

        private static float Noise(float v) { return MathF.Abs(MathF.Sin(v * 12.9898f) * 43758.547f) % 1f; }

        private static void Tick(State a, float now)
        {
            try
            {
                if (!GodotObject.IsInstanceValid(a.Node) || !GodotObject.IsInstanceValid(a.Model)) { return; }
                float step = now >= a.Last ? now - a.Last : now;
                a.Last = now;
                a.Node.Visible = a.Model.Visible && a.Who != null && !a.Who.IsDead;
                if (!a.Node.Visible) { return; }
                a.Node.Position = a.Model.Position + a.Model.Offset * a.Node.Scale;
                if (a.Seen != a.Model.Texture) { a.Seen = a.Model.Texture; a.Hurt = HurtPicture(a.Seen); }
                for (int g = 0; g < Groups; g++)
                {
                    a.Clock[g] += step;
                    if (a.Clock[g] >= a.Next[g]) { Flash(a, g); }
                    float u = a.Life[g] > 0f ? a.Clock[g] / a.Life[g] : 1f;
                    a.Show[g].Visible = u < 1f;
                    if (u >= 1f) { continue; }
                    Pose(a, g, u < 0.45f ? 0f : 13.7f);
                    a.Show[g].SelfModulate = new Color(1f, 1f, 1f, u < 0.8f ? 1f : (1f - u) / 0.2f);
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Cell] lightning stopped: " + ex.Message);
                if (GodotObject.IsInstanceValid(a.Node)) { a.Node.QueueFree(); }
            }
        }

        // 1 to 7 while he shows that hit picture, else 0
        private static int HurtPicture(Texture2D t)
        {
            string p = t == null ? "" : t.ResourcePath;
            int i = p.IndexOf("cell_superperfect_hurt_", StringComparison.Ordinal);
            int n = i < 0 || i + 23 >= p.Length ? 0 : p[i + 23] - '0';
            return n > 0 && n < Joints.Length ? n : 0;
        }

        private static Vector2 Joint(int pose, int k) { return new Vector2(Joints[pose][2 * k], Joints[pose][2 * k + 1]); }

        // where a point beside the standing body lies in a hit picture, and how far that part of him has turned
        private static Vector2 Follow(float x, float y, int pose, out float turn)
        {
            turn = 0f;
            if (pose == 0) { return new Vector2(x, y); }
            int k = 0;
            while (k < 3 && y > Joints[0][2 * k + 3]) { k++; }
            Vector2 a0 = Joint(0, k), b0 = Joint(0, k + 1), a1 = Joint(pose, k), b1 = Joint(pose, k + 1);
            float t = Mathf.Clamp((y - a0.Y) / (b0.Y - a0.Y), 0f, 1f);
            turn = (b0 - a0).AngleTo(b1 - a1);
            return a1.Lerp(b1, t) + (new Vector2(x, y) - a0.Lerp(b0, t)).Rotated(turn);
        }

        // how a bolt lies: new with every flash, and again halfway through (jump)
        private static void Pose(State a, int g, float jump)
        {
            float r = a.Round[g] * 7.31f + g * 31.1f + jump;
            float turn;
            a.Show[g].Position = Follow(a.Bolt[g][4], a.Bolt[g][5], a.Hurt, out turn);
            a.Show[g].Rotation = turn + (Noise(r + 1.7f) - 0.5f) * 0.30f;
            a.Show[g].Scale = Vector2.One * Mathf.Lerp(0.94f, 1.18f, Noise(r + 3.3f));
        }

        private static void Flash(State a, int g)
        {
            float r = ++a.Round[g] * 7.31f + g * 31.1f;
            int count = (Bolts.Length - g + Groups - 1) / Groups;
            float[] b = Bolts[g + Groups * (a.Round[g] % count)];
            Sprite2D s = a.Show[g];
            s.RegionRect = new Rect2(b[0], b[1], b[2], b[3]);
            a.Bolt[g] = b;
            a.Clock[g] = 0f;
            a.Life[g] = Mathf.Lerp(0.18f, 0.40f, Noise(r + 5.9f));
            a.Next[g] = a.Life[g] + Mathf.Lerp(0.05f, 0.32f, Noise(r + 8.1f));
        }
    }
}
