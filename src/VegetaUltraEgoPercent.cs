using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
    public static class VegetaUltraEgoPercent
    {
        public const int PercentPerPoint = 5;

        private sealed class Share
        {
            public int Strength;
            public int Plating;
        }

        private static readonly ConditionalWeakTable<PowerModel, Share> Shares = new ConditionalWeakTable<PowerModel, Share>();

        // full 5% steps of Max HP that are missing
        public static int Steps(Creature c)
        {
            if (c.MaxHp <= 0)
            {
                return 0;
            }
            int missing = Math.Max(0, c.MaxHp - c.CurrentHp);
            return missing * 100 / (c.MaxHp * PercentPerPoint);
        }

        private static int StrengthOf(Creature c)
        {
            StrengthPower p = c.GetPower<StrengthPower>();
            return p == null ? 0 : p.Amount;
        }

        private static int PlatingOf(Creature c)
        {
            PlatingPower p = c.GetPower<PlatingPower>();
            return p == null ? 0 : p.Amount;
        }

        public static async Task Sync(PowerModel form, Creature creature, CardModel cardSource)
        {
            if (creature == null)
            {
                return;
            }
            bool destroyer = form is VegetaUltraEgoDestroyerPower;
            Share share = Shares.GetOrCreateValue(form);
            int steps = Steps(creature);
            int strengthTarget = (destroyer ? VegetaUltraEgoStats.DestroyerStrength : VegetaUltraEgoStats.UltraEgoStrength) + steps;
            int platingTarget = (destroyer ? VegetaUltraEgoStats.DestroyerPlating : VegetaUltraEgoStats.UltraEgoPlating) + steps;

            int strengthDelta = strengthTarget - share.Strength;
            if (strengthDelta != 0)
            {
                int before = StrengthOf(creature);
                await VegetaMod.VegetaCode.Patches.VegetaRunAndUiHooks.Str(creature, strengthDelta, creature, cardSource, false);
                share.Strength += StrengthOf(creature) - before;
            }

            int stillOurs = Math.Min(share.Plating, PlatingOf(creature));
            int platingDelta = platingTarget - stillOurs;
            if (platingDelta != 0)
            {
                await VegetaPowerCmd.Apply<PlatingPower>(creature, platingDelta, creature, cardSource);
            }
            share.Plating = platingTarget;
        }

        public static async Task OnRemoved(PowerModel form, Creature oldOwner)
        {
            Share share;
            if (oldOwner != null && Shares.TryGetValue(form, out share))
            {
                Shares.Remove(form);
                if (share.Strength != 0)
                {
                    await VegetaMod.VegetaCode.Patches.VegetaRunAndUiHooks.Str(oldOwner, -share.Strength, oldOwner, null, false);
                }
                int stillOurs = Math.Min(share.Plating, PlatingOf(oldOwner));
                if (stillOurs > 0)
                {
                    await VegetaPowerCmd.Apply<PlatingPower>(oldOwner, -stillOurs, oldOwner, null);
                }
            }
            VegetaFormVisuals.Refresh(oldOwner);
        }
    }
}
