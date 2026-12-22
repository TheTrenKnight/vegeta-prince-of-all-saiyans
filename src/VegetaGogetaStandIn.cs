using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Characters
{
    // Another character who fuses looks like Gogeta.
    // When the fusion ends the defusion plays over it (VegetaDefusion) and their own model comes back once it's done.
    // Called after every Gogeta look change (fusing, the three Gogeta forms, the fusion ending, the fight ending). Vegeta himself is
    // left to his own sprite chooser.
    public static class VegetaGogetaStandIn
    {
        private const string NodeName = "VegetaGogetaStandIn";
        private static readonly Vector2 StandSpot = new Vector2(0f, -180f);      // = VegetaSpriteChooser's standing spot / size
        private static readonly Vector2 StandSize = new Vector2(0.176f, 0.176f);

        private static NCreatureVisuals VisualsOf(Creature c)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = (room != null && c != null) ? room.GetCreatureNode(c) : null;
            return node != null ? node.Visuals : null;
        }

        public static Sprite2D Find(Creature c)
        {
            NCreatureVisuals v = VisualsOf(c);
            return v != null ? v.GetNodeOrNull<Sprite2D>(NodeName) : null;
        }

        // their own body (what the defusion hides until it is done)
        public static Node2D Body(Creature c)
        {
            NCreatureVisuals v = VisualsOf(c);
            return v != null ? v.GetCurrentBody() : null;
        }

        // Gogeta's standing picture for the current form, the same choice as VegetaGogetaVisuals.
        private const string Charui = "res://Vegeta/Images/Charui/vegeta_combat_model_gogeta";

        // Vegito: his own pictures (VegetaGogetaVisuals.Vegito*Path); his form powers are named after him
        private const string VegitoCharui = "res://Vegeta/Images/Charui/vegeta_combat_model_vegito";

        private static string Picture(Creature c)
        {
            if (!c.IsDead && c.HasPower<VegetaVegitoPower>())
            {
                if (c.HasPower<VegetaSuperSaiyan4VegitoPower>()) { return VegitoCharui + "_super_saiyan_4.png"; }
                if (c.HasPower<VegetaVegitoBluePower>()) { return VegitoCharui + "_blue.png"; }
                if (c.HasPower<VegetaSuperSaiyanVegitoPower>()) { return VegitoCharui + "_super_saiyan.png"; }
                return VegitoCharui + ".png";
            }
            if (c.IsDead || !c.HasPower<VegetaGogetaPower>()) { return null; }
            if (c.HasPower<VegetaSuperSaiyan4GogetaPower>()) { return Charui + "_super_saiyan_4.png"; }
            if (c.HasPower<VegetaGogetaBluePower>()) { return Charui + "_blue.png"; }
            if (c.HasPower<VegetaSuperSaiyanGogetaPower>()) { return Charui + "_super_saiyan.png"; }
            return Charui + ".png";
        }

        // the defusion takes over from the stand-in (VegetaDefusion.Play): the stand-in goes at once, their body is shown again
        // (the defusion holds it invisible until its end) and look changes during the fusion's break are ignored until Done
        private static readonly System.Collections.Generic.HashSet<Creature> s_leaving = new System.Collections.Generic.HashSet<Creature>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_leaving.Clear(); }

        public static void Release(Creature c)
        {
            if (c == null) { return; }
            s_leaving.Add(c);
            Remove(c);
        }

        public static void Done(Creature c)
        {
            if (c != null) { s_leaving.Remove(c); }
        }

        private static void Remove(Creature c)
        {
            NCreatureVisuals v = VisualsOf(c);
            Sprite2D standIn = v != null ? v.GetNodeOrNull<Sprite2D>(NodeName) : null;
            if (standIn == null) { return; }
            standIn.Name = NodeName + "Gone";   // renamed first: QueueFree waits for the frame's end
            standIn.QueueFree();
            Node2D body = v.GetCurrentBody();
            if (body != null && GodotObject.IsInstanceValid(body)) { body.Visible = true; }
        }

        public static void Apply(Creature c)
        {
            try
            {
                if (c == null || VegetaSpriteChooser.IsVegeta(c) || s_leaving.Contains(c)) { return; }
                NCreatureVisuals v = VisualsOf(c);
                if (v == null) { return; }
                Node2D body = v.GetCurrentBody();
                Sprite2D standIn = v.GetNodeOrNull<Sprite2D>(NodeName);
                string path = Picture(c);
                if (path == null || !ResourceLoader.Exists(path, ""))
                {
                    // only undo what the stand-in did (a body hidden for any other reason is left alone)
                    Remove(c);
                    return;
                }
                if (standIn == null)
                {
                    standIn = new Sprite2D();
                    standIn.Name = NodeName;
                    standIn.Centered = true;
                    standIn.Position = StandSpot;
                    standIn.Scale = StandSize;
                    v.AddChild(standIn);
                }
                Texture2D tex = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                if (tex != null) { standIn.Texture = tex; }
                standIn.Visible = true;
                if (body != null && GodotObject.IsInstanceValid(body)) { body.Visible = false; }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta stand-in skipped: " + ex.Message);
            }
        }
    }
}
