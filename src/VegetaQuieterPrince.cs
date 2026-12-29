// VegetaQuieterPrince: the "Quieter Prince" switch in the Vegeta Mod panel.

using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Config;

namespace VegetaMod.VegetaCode.Characters
{
    public static class VegetaQuieterPrince
    {
        private const ulong QuietMs = 3000;

        private sealed class Mouth { public ulong Shut; }      // when his last line is over
        private static readonly ConditionalWeakTable<Creature, Mouth> s_last = new ConditionalWeakTable<Creature, Mouth>();

        /// <summary>He spoke a moment ago: leave this shout out.</summary>
        public static bool Quiet(Creature who)
        {
            Mouth m;
            return VegetaModConfig.QuieterPrince && who != null && s_last.TryGetValue(who, out m) && Still(Time.GetTicksMsec(), m.Shut);
        }

        internal static bool Still(ulong now, ulong shut) { return now < shut + QuietMs; }

        /// <summary>He says something now.</summary>
        public static void Spoke(Creature who, AudioStream line)
        {
            if (who == null || line == null) { return; }
            ulong end = Time.GetTicksMsec() + (ulong)(line.GetLength() * 1000.0);
            Mouth m = s_last.GetOrCreateValue(who);
            if (end > m.Shut) { m.Shut = end; }
        }
    }
}
