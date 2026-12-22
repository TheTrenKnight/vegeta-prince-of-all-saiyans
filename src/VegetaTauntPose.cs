using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's taunt for "Does a machine like yourself ever experience fear?".
    // Run from VegetaCardPoses, right after VegetaFxDirector.CardPlayed; not on fused Gogeta.
    public static class VegetaTauntPose
    {
        private const float Hold = 0.8f;
        private const string Card = "VEGETAMOD-VEGETA_EXPERIENCE_FEAR";
        private static readonly Color Dark = new Color(0.5f, 0.15f, 0.6f);
        private static GradientTexture2D s_glow;

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || id == null || card.Owner != player) { return; }
                if (!string.Equals(id, Card, StringComparison.OrdinalIgnoreCase)) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                Taunt(me, cardPlay.Target);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] taunt pose skipped: " + ex.Message);
            }
        }

        private static void Taunt(Creature me, Creature target)
        {
            if (me == null || me.IsDead) { return; }
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
            string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
            if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
            string pose = attack.Substring(0, attack.Length - "_attack_pose.png".Length) + "_taunt_pose.png";
            if (!ResourceLoader.Exists(pose, "")) { return; }
            VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
            NCreature tn = target == null ? null : room.GetCreatureNode(target);
            Ripple(room, model, node.VfxSpawnPosition, tn != null ? tn.VfxSpawnPosition : node.VfxSpawnPosition + new Vector2(400f, 0f));
        }

        // a dark, normal-blended glow travelling from his chest to the target
        private static void Ripple(NCombatRoom room, Sprite2D model, Vector2 from, Vector2 to)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            if (s_glow == null)
            {
                Gradient g = new Gradient();
                g.SetColor(0, new Color(1f, 1f, 1f, 1f)); g.SetOffset(0, 0f);
                g.SetColor(1, new Color(1f, 1f, 1f, 0f)); g.SetOffset(1, 1f);
                g.AddPoint(0.5f, new Color(1f, 1f, 1f, 0.35f));
                s_glow = new GradientTexture2D();
                s_glow.Gradient = g; s_glow.Fill = GradientTexture2D.FillEnum.Radial;
                s_glow.FillFrom = new Vector2(0.5f, 0.5f); s_glow.FillTo = new Vector2(1f, 0.5f); s_glow.Width = 128; s_glow.Height = 128;
            }
            float k = Mathf.Abs(model.GlobalScale.Y) / 0.06f;
            Sprite2D r = new Sprite2D();
            r.Texture = s_glow; r.ZIndex = 30; r.Modulate = new Color(Dark.R, Dark.G, Dark.B, 0f);
            layer.AddChild(r);
            Tween tw = r.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                if (!GodotObject.IsInstanceValid(r)) { return; }
                float rt = Mathf.Clamp((u - 0.2f) / 0.6f, 0f, 1f);
                float a = u < 0.2f || u > 0.8f ? 0f : Mathf.Sin(rt * Mathf.Pi);
                r.GlobalPosition = from.Lerp(to, rt);
                r.Scale = new Vector2(0.25f, 0.9f) * k * (0.6f + 0.6f * rt);
                r.Modulate = new Color(Dark.R, Dark.G, Dark.B, 0.7f * a);
            }), 0f, 1f, 1f);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(r)) { r.QueueFree(); } })));
        }
    }
}
