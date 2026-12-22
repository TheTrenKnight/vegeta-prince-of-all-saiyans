using System;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
    // Super Saiyan Blue Evolved is its own form.
    public static class VegetaBlueEvolvedRules
    {

        public static bool BlueOrEvolved(Creature c)
        {
            return c != null && (c.HasPower<VegetaSuperSaiyanBluePower>() || c.HasPower<VegetaSuperSaiyanBlueEvolvedPower>());
        }

        public static bool IsEvolved(Creature c)
        {
            return c != null && c.HasPower<VegetaSuperSaiyanBlueEvolvedPower>();
        }

        // 0 none, 1 God, 2 Blue, 3 Blue Evolved
        public static int Stage(Creature c)
        {
            if (c == null) { return 0; }
            if (c.HasPower<VegetaSuperSaiyanBlueEvolvedPower>()) { return 3; }
            if (c.HasPower<VegetaSuperSaiyanBluePower>()) { return 2; }
            return c.HasPower<VegetaSuperSaiyanGodPower>() ? 1 : 0;
        }

        // VegetaFormCode.ClearSaiyanForms, plus Blue Evolved
        public static async Task ClearSaiyanForms(Creature c)
        {
            await PowerCmd.Remove<VegetaSuperSaiyanBlueEvolvedPower>(c);
            await PowerCmd.Remove<VegetaSuperSaiyanBluePower>(c);
            await PowerCmd.Remove<VegetaSuperSaiyanGodPower>(c);
            await PowerCmd.Remove<VegetaSuperSaiyanPower>(c);
            await VegetaTransformRules.RemoveMajinAndSuperVegeta(c);
            await PowerCmd.Remove<VegetaSuperSaiyan4Power>(c);
        }

        // VegetaGodEnergy.Upkeep: the form that is active pays its stage's cost; if it can't, it drops one form
        public static async Task Upkeep(PowerModel power, PlayerChoiceContext ctx, Player player)
        {
            Creature me = power.Owner;
            if (me == null || me.IsDead || player == null || player != me.Player || player.PlayerCombatState == null) { return; }
            int stage = Stage(me);
            bool mine = (power is VegetaSuperSaiyanGodPower && stage == 1) || (power is VegetaSuperSaiyanBluePower && stage == 2)
                || (power is VegetaSuperSaiyanBlueEvolvedPower && stage == 3);
            if (!mine) { return; }
            ((VegetaPower)power).FlashNow();
            int cost = VegetaGodPride.UpkeepCost(me, stage);
            if (cost <= 0) { return; }
            if (player.PlayerCombatState.Stars >= cost)
            {
                await PlayerCmd.LoseStars((decimal)cost, player);
                return;
            }
            if (stage == 3)
            {
                await PowerCmd.Remove<VegetaSuperSaiyanBlueEvolvedPower>(me);
                await VegetaPowerCmd.Apply(ctx, ModelDb.Power<VegetaSuperSaiyanBluePower>().ToMutable(0), me, 1m, me, null);
            }
            else if (stage == 2)
            {
                await VegetaCardMoves.EnterGod(ctx, player, null, false);
            }
            else
            {
                await PowerCmd.Remove<VegetaSuperSaiyanGodPower>(me);
            }
            VegetaFormVisuals.Refresh(me);
            try
            {
                VegetaGodEnergy.Reload(me);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaBlueEvolvedRules");
            }
        }
    }
}
