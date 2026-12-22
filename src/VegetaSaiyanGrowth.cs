using System;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Relics
{
    // Saiyan Growth: at the end of a fight, if Vegeta's HP is below the relic's threshold, gain Max HP (the game's GainMaxHp also
    // heals that much).
    // Replaces VegetaRelicCode.AfterFightHeal by a forward (s398_forwards.txt); the old EndCombatHeal* properties are no longer
    // read.
    public static class VegetaSaiyanGrowth
    {
        public const int ScouterThresholdPercent = 50;
        public const int ScouterMaxHp = 2;
        public const int PedigreeThresholdPercent = 60;
        public const int PedigreeMaxHp = 3;
        public static async Task AfterFightHeal(RelicModel relic)
        {
            if (relic == null) { return; }
            bool pedigree = relic is VegetaRoyalPedigree;
            int threshold = pedigree ? PedigreeThresholdPercent : ScouterThresholdPercent;
            int gain = pedigree ? PedigreeMaxHp : ScouterMaxHp;
            Creature me = relic.Owner != null ? relic.Owner.Creature : null;
            if (me == null || me.CurrentHp <= 0 || me.CurrentHp * 100 >= me.MaxHp * threshold) { return; }
            Flash(relic);
            await CreatureCmd.GainMaxHp(me, (decimal)gain);
        }

        private static void Flash(RelicModel relic)
        {
        	try
        	{
        		if (relic != null) { relic.Flash(); }
        	}
        	catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaSaiyanGrowth");
        	}
        }
    }
}
