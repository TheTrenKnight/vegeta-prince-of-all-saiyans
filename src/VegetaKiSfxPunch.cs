using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Dirty Fireworks' ki sound: a postfix on VegetaPoseEventAndVfxFixes.MeleeImpact - the impact of each of his punches, where the
    // card's purple tint is applied while Dirty Fireworks is playing (s_dfUntilMs) - plays one explosion per punch, in step with it.
    [HarmonyPatch(typeof(VegetaPoseEventAndVfxFixes), "MeleeImpact")]
    public static class VegetaKiSfxPunch
    {
        private static int s_slot;

        public static void Postfix(Creature enemy)
        {
            try
            {
                if (enemy == null || Time.GetTicksMsec() > VegetaPoseEventAndVfxFixes.s_dfUntilMs) { return; }
                s_slot = s_slot % 4 + 1;
                VegetaKiSfx.PlayOn(enemy, "vegeta_df_boom", s_slot);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Dirty Fireworks ki sound skipped: " + ex.Message);
            }
        }
    }
}
