using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // TryPlayHitReaction's hurt swap lasted 0.22 s in every form; in Ultra Ego and Ultra Ego Destroyer it now holds 0.55 s.
    // Wiring: the ldc.r4 0.22 passed to TrySwapToPose becomes ldarg.0 + call HurtSeconds(creature).
    public static class VegetaHurtTiming
    {
        public const float DefaultHurt = 0.22f;
        public const float EgoHurt = 0.55f;

        public static float HurtSeconds(Creature creature)
        {
            try
            {
                if (creature != null && (creature.HasPower<VegetaUltraEgoPower>() || creature.HasPower<VegetaUltraEgoDestroyerPower>()))
                {
                    return EgoHurt;
                }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaHurtTiming");
            }
            return DefaultHurt;
        }
    }
}
