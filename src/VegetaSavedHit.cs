using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Patches
{
    public static class VegetaSavedHit
    {
        private sealed class Hit { internal PlayerChoiceContext Context; internal DamageResult Result; internal ValueProp Props; internal Creature Dealer; internal CardModel Card; }

        private static readonly Dictionary<Creature, Hit> s_hits = new Dictionary<Creature, Hit>();

        public static void ForgetFights() { s_hits.Clear(); }

        [HarmonyPatch(typeof(Hook), "AfterDamageGiven")]
        public static class GivenPatch
        {
            public static void Prefix(PlayerChoiceContext choiceContext, Creature dealer, DamageResult results, ValueProp props, Creature target, CardModel cardSource)
            {
                if (target == null || !target.IsPlayer) { return; }
                s_hits.Remove(target);
                if (results == null || !results.WasTargetKilled || !target.IsDead || results.UnblockedDamage <= 0 || VegetaGogetaPower.IsFused(target) || VegetaGogetaPower.FellFused(target)) { return; }
                s_hits[target] = new Hit { Context = choiceContext, Result = results, Props = props, Dealer = dealer, Card = cardSource };
            }
        }

        [HarmonyPatch(typeof(Hook), "AfterPreventingDeath")]
        public static class SavedPatch
        {
            public static void Postfix(ref Task __result, Creature creature)
            {
                if (__result != null && creature != null && s_hits.ContainsKey(creature)) { __result = Then(__result, creature); }
            }

            private static async Task Then(Task first, Creature me)
            {
                await first;
                Hit hit;
                if (me.IsDead || !s_hits.TryGetValue(me, out hit)) { return; }   // still at 0 HP: the game asks again
                s_hits.Remove(me);
                if (!CombatManager.Instance.IsInProgress) { return; }
                Task all = Listeners(me, hit);
                VegetaEgoDamagePatch.Postfix(ref all, hit.Context, me, hit.Result, hit.Dealer, hit.Card);
                await all;
            }

            private static async Task Listeners(Creature me, Hit hit)
            {
                foreach (PowerModel power in new List<PowerModel>(me.Powers))
                {
                    if (!(power is VegetaHumblingExperiencePower || power is VegetaGreatApePower || power is VegetaUltraEgoPower || power is VegetaUltraEgoDestroyerPower) || power.Owner != me) { continue; }
                    try { await power.AfterDamageReceived(hit.Context, me, hit.Result, hit.Props, hit.Dealer, hit.Card); }
                    catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSavedHit"); }
                }
                if (me.Player == null) { return; }
                foreach (RelicModel relic in new List<RelicModel>(me.Player.Relics))
                {
                    if (!(relic is VegetaMod.VegetaCode.Relics.VegetaSaiyanScouter) || relic.IsMelted) { continue; }
                    try { await relic.AfterDamageReceived(hit.Context, me, hit.Result, hit.Props, hit.Dealer, hit.Card); }
                    catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSavedHit"); }
                }
            }
        }

        [HarmonyPatch(typeof(Hook), "AfterDeath")]
        public static class FellPatch
        {
            public static void Prefix(Creature creature, bool wasRemovalPrevented) { if (creature != null && !wasRemovalPrevented) { s_hits.Remove(creature); } }
        }
    }
}
