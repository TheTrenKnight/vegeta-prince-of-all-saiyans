using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Uncommon;

namespace VegetaMod.VegetaCode.Presentation
{
    // Dirty Fireworks: four firecrackers in one sound.
    public static class VegetaKiSfxPunch
    {
        public static void Start(Player player, CardPlay cardPlay)
        {
            if (player == null || cardPlay == null) { return; }
            if (cardPlay.Card is VegetaDirtyFireworks) { VegetaKiSfx.PlayOn(player.Creature, "vegeta_df_1", 1); }
            else if (cardPlay.Card is VegetaAllOutAttack) { VegetaKiSfx.Play(player.Creature, "vegeta_all_out_attack"); }
        }
    }
}
