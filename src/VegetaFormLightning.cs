using System;
using Godot;

namespace VegetaMod.VegetaCode.Characters
{
    // Super Saiyan 2's and Majin's lightning: long thin bolts right across his body that jump to a new place ten times a second.
    public static class VegetaFormLightning
    {
        private const string Second = "res://Vegeta/Images/Vfx/ssj2_lightning.png", Third = "res://Vegeta/Images/Vfx/ssj3_lightning.png";
        private const int Across = 4, Down = 2;
        private const float PerSecond = 10f, PixelsPerUnit = 2f;

        // true when it drew (or left out) this moment's flash, so the old bolts stay off
        public static bool Show(VegetaAura.Aura a, float presence)
        {
            try
            {
                bool strong = (a.To.Lightning ? a.To : a.From).Strong;
                string file = strong ? Third : Second;
                Sprite2D s = a.FormBolts;
                if (s == null || !GodotObject.IsInstanceValid(s))
                {
                    if (!ResourceLoader.Exists(file)) { return false; }
                    s = new Sprite2D();
                    s.Name = "FormLightning";
                    s.Hframes = Across;
                    s.Vframes = Down;
                    s.Scale = Vector2.One / PixelsPerUnit;
                    s.ZIndex = 2;
                    a.Node.AddChild(s);
                    a.FormBolts = s;
                }
                if (s.Texture == null || s.Texture.ResourcePath != file)
                {
                    if (!ResourceLoader.Exists(file)) { Hide(a); return false; }
                    s.Texture = ResourceLoader.Load<Texture2D>(file);
                }
                VegetaAura.HideLines(a);
                int k = (int)(Time.GetTicksMsec() * 0.001 * PerSecond) % 100000;
                s.Visible = a.Bursting || VegetaAura.Noise(k * 1.73f + 0.31f) >= (strong ? 0.08f : 0.18f);
                if (!s.Visible) { return true; }
                s.Frame = (k * 3 + k / 4) % Across + (VegetaAura.Noise(k * 3.17f + 2.9f) < 0.5f ? Across : 0);
                s.FlipH = k / 4 % 2 == 1;
                s.Modulate = new Color(1f, 1f, 1f, presence * VegetaAura.Unit(a.Level / 0.24f));
                return true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] form lightning skipped: " + ex.Message);
                return false;
            }
        }

        public static void Hide(VegetaAura.Aura a)
        {
            if (a.FormBolts != null && GodotObject.IsInstanceValid(a.FormBolts)) { a.FormBolts.Visible = false; }
        }
    }
}
