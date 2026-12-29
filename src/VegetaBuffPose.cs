using System;
using System.Collections.Generic;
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
    // Vegeta's five no-art Skills.
    // - Ignorance: charge flex; a gold barrier bubble swells around him and pulses twice.
    // - Spiritual Body: charge flex; he turns see-through and flickers in a pale blue glow, two afterimages drift out to his sides.
    // - Beerus's Wisdom: charge flex; a violet glow over him (additive, in front, so a form's drawn aura does not hide it), violet
    //   sparkles rise.
    // - Senzu Bean: charge flex; a green glow over him, green sparkles rise, his sprite tinted green and back.
    // - Wounded Pride: his hurt pose; a red flash on him, a small shake, a dark red pulse at his feet.
    // His sprite's SelfModulate (used by nothing else on him) carries the tint / see-through and is set back to white; the shake
    // moves his Offset by a delta and takes it back.
    public static class VegetaBuffPose
    {
        private const float Hold = 0.7f;
        private static readonly Dictionary<string, string> Cards = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "VEGETAMOD-VEGETA_IGNORANCE", "ignorance" }, { "VEGETAMOD-VEGETA_SPIRITUAL_BODY", "spirit" }, { "VEGETAMOD-VEGETA_BEERUS_WISDOM", "beerus" },
            { "VEGETAMOD-VEGETA_SENZU_BEAN", "senzu" }, { "VEGETAMOD-VEGETA_WOUNDED_PRIDE", "pride" }
        };

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                string kind;
                if (player == null || player.Creature == null || id == null || !Cards.TryGetValue(id, out kind) || card.Owner != player) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                Buff(me, kind);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] buff pose skipped: " + ex.Message);
            }
        }

        private static void Buff(Creature me, string kind)
        {
            if (me == null || me.IsDead) { return; }
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
            string pose;
            if (kind == "pride") { pose = VegetaFormVisuals.ResolveHurtPosePath(me); }
            else
            {
                string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
                pose = string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal) ? null
                    : attack.Substring(0, attack.Length - "_attack_pose.png".Length) + "_charge_pose.png";
            }
            if (!string.IsNullOrEmpty(pose) && ResourceLoader.Exists(pose, "")) { VegetaHakaiVfx.SwapPose(me, model, pose, Hold); }
            Effect(room, model, kind);
        }

        private static void Effect(NCombatRoom room, Sprite2D model, string kind)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            VegetaKiBuffs.Play(layer, model, kind);
        }
    }
}
