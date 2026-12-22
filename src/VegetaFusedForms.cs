using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Powers
{
    public static class VegetaFusedForms
    {
        public const int Super = 0;
        public const int Ssj4 = 1;
        public const int Blue = 2;

        public static async Task TakeOthersOff(Creature me, int keep)
        {
            if (me == null) { return; }
            if (keep != Super)
            {
                VegetaSuperSaiyanGogetaPower super = me.GetPower<VegetaSuperSaiyanGogetaPower>();
                if (super != null) { await PowerCmd.Remove(super); }
            }
            if (keep != Ssj4)
            {
                VegetaSuperSaiyan4GogetaPower ssj4 = me.GetPower<VegetaSuperSaiyan4GogetaPower>();
                if (ssj4 != null)
                {
                    await PowerCmd.Remove(ssj4);
                    await RemoveMoves(me, Ssj4);
                }
            }
            if (keep != Blue)
            {
                VegetaGogetaBluePower blue = me.GetPower<VegetaGogetaBluePower>();
                if (blue != null)
                {
                    await PowerCmd.Remove(blue);
                    await RemoveMoves(me, Blue);
                }
            }
        }

        private static async Task RemoveMoves(Creature me, int form)
        {
            Player player = me.Player;
            PlayerCombatState state = player == null ? null : player.PlayerCombatState;
            if (state == null) { return; }
            List<CardModel> old = state.AllCards.Where(c => form == Ssj4
                ? VegetaFusionCards.IsSsj4Move(c)
                : VegetaFusionCards.IsBlueMove(c)).ToList();
            if (old.Count > 0) { await CardPileCmd.RemoveFromCombat(old, false); }
        }
    }
}
