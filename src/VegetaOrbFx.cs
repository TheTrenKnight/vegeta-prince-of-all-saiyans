using System;
using Godot;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaOrbFx
    {
        private const string Dir = "res://Vegeta/Images/Vfx/Orbs/", Child = "VegetaOrbFx";
        private const string Empty = "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_2.png";
        private const float Reach = 40f / 256f;   // the light round a ball reaches past the edges of its square

        // shows the loop in the place of <node>'s own picture
        internal static bool Show(Node root, string path, string loop) { return Lay(root, path, loop, Child, 0); }

        // layer 0 lies at the back, all of them behind the cost's number
        private static bool Lay(Node root, string path, string loop, string child, int layer)
        {
            try
            {
                TextureRect node = root == null ? null : root.GetNodeOrNull<TextureRect>(new NodePath(path));
                string file = Dir + loop + ".tres";
                if (node == null || !ResourceLoader.Exists(file, "") || !ResourceLoader.Exists(Empty, "")) { return false; }
                Texture2D moving = ResourceLoader.Load<Texture2D>(file, null, ResourceLoader.CacheMode.Reuse), none = ResourceLoader.Load<Texture2D>(Empty, null, ResourceLoader.CacheMode.Reuse);
                if (moving == null || none == null) { return false; }
                TextureRect film = node.GetNodeOrNull<TextureRect>(child);
                if (film == null)
                {
                    film = new TextureRect();
                    film.Name = child; film.MouseFilter = Control.MouseFilterEnum.Ignore; film.UseParentMaterial = true;   // the game flashes the Ki counter through its icon's material
                    film.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize; film.StretchMode = TextureRect.StretchModeEnum.Scale;
                    node.AddChild(film);
                    node.MoveChild(film, layer);
                    film.AnchorLeft = film.AnchorTop = -Reach; film.AnchorRight = film.AnchorBottom = 1f + Reach;
                    film.OffsetLeft = film.OffsetTop = film.OffsetRight = film.OffsetBottom = 0f;
                }
                film.Texture = moving; film.Visible = true;
                node.Texture = none;
                return true;
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaOrbFx"); return false; }
        }

        // a card slot that shows someone else's card now
        internal static void Hide(Node root, string path)
        {
            TextureRect node = root == null ? null : root.GetNodeOrNull<TextureRect>(new NodePath(path));
            foreach (string child in new string[] { Child, StarsChild, ShineChild })
            {
                TextureRect film = node == null ? null : node.GetNodeOrNull<TextureRect>(child);
                if (film != null) { film.Visible = false; }
            }
        }

        private const string Icon = "%EnergyIcon", StarsChild = "VegetaOrbStars", ShineChild = "VegetaOrbShine";

        internal static void Card(Node card)
        {
            if (Lay(card, Icon, "card_ball", Child, 0) && Lay(card, Icon, "card_ball", StarsChild, 1)) { Lay(card, Icon, "card_shine", ShineChild, 2); }
            CardStars(card);
        }

        // as many stars as the number on the card says: more than 7 = 7; 0, X and ? = none
        internal static void CardStars(Node card)
        {
            try
            {
                TextureRect node = card == null ? null : card.GetNodeOrNull<TextureRect>(new NodePath(Icon));
                TextureRect stars = node == null ? null : node.GetNodeOrNull<TextureRect>(StarsChild), ball = node == null ? null : node.GetNodeOrNull<TextureRect>(Child);
                Label number = card == null ? null : card.GetNodeOrNull<Label>(new NodePath("%EnergyLabel"));
                if (stars == null || ball == null || !ball.Visible) { return; }
                int cost;
                if (number == null || !int.TryParse(number.Text, out cost)) { cost = 0; }
                string file = Dir + "card_stars_" + Math.Min(7, cost) + ".png";
                stars.Visible = cost > 0 && ResourceLoader.Exists(file, "");
                if (stars.Visible) { stars.Texture = ResourceLoader.Load<Texture2D>(file, null, ResourceLoader.CacheMode.Reuse); }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaOrbFx"); }
        }
    }
}
