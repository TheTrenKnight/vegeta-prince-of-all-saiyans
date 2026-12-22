// VegetaCardPoses: the one place that says which pose kinds run after a card is played, and in what order.
// Before, each of the 12 classes below was its own Harmony postfix on VegetaFxDirector.CardPlayed.
// Each pose class still decides for itself whether the played card is one of its cards (its own card list), and catches its own
// errors.
using System;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
    public static class VegetaCardPoses
    {
        private static readonly Action<Player, CardPlay>[] InOrder =
        {
            VegetaBlockPose.AfterCardPlayed,         // Defend-type cards: the block pose
            VegetaChargePose.AfterCardPlayed,        // Charge Ki and the power-up cards: the charge pose and aura flare
            VegetaSupportPose.AfterCardPlayed,       // cards that help a teammate: the Ki ball thrown to them
            VegetaCardTrickPose.AfterCardPlayed,     // draw / hand cards: the ball streaking to the hand
            VegetaBuffPose.AfterCardPlayed,          // self-buff cards: the buff pose
            VegetaGogetaChargePose.AfterCardPlayed,  // fused Gogeta's charge pose
            VegetaTauntPose.AfterCardPlayed,         // taunt cards: the taunt pose and Weak ripple
            VegetaNoArtAttacks.AfterCardPlayed,      // attacks without their own move art (Shine Shot and others)
            VegetaPoseAttacks.AfterCardPlayed,       // attacks with their own pose (Uppercut, Dragon Throw and others)
            VegetaDiveKickPose.AfterCardPlayed,      // Dive Kick
            VegetaPowerDown.AfterCardPlayed,         // notes the card-play time, so a form drop right after a card plays its power-down
        };

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            foreach (Action<Player, CardPlay> pose in InOrder)
            {
                pose(player, cardPlay);
            }
        }
    }
}
