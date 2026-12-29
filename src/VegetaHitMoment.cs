using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using VegetaMod.VegetaCode.Monsters.Androids;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Monsters.FriezaForce;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Presentation
{
    // The old places still call the flinch when no number was made for that hit; Seen and SeenHp keep it from playing twice.
    // Pictures and sounds only: nothing here changes the fight.
    public static class VegetaHitMoment
    {
        private static readonly ConditionalWeakTable<DamageResult, object> s_seen = new ConditionalWeakTable<DamageResult, object>();
        private static readonly ConditionalWeakTable<Creature, List<ulong>> s_hits = new ConditionalWeakTable<Creature, List<ulong>>();
        private static readonly object Yes = new object();

        // the flinch for this hit has been shown already
        public static bool Seen(DamageResult result)
        {
            object o;
            return result != null && s_seen.TryGetValue(result, out o);
        }

        // the same for the HP hook, which knows no DamageResult: each hit shown is taken off once
        public static bool SeenHp(Creature who)
        {
            List<ulong> shown;
            if (who == null || !s_hits.TryGetValue(who, out shown)) { return false; }
            ulong now = Time.GetTicksMsec();
            shown.RemoveAll(delegate (ulong at) { return now - at > 10000uL; });
            if (shown.Count == 0) { return false; }
            shown.RemoveAt(0);
            return true;
        }

        private static void Show(Creature who, DamageResult result)
        {
            if (who == null || result == null || result.UnblockedDamage <= 0 || Seen(result) || !CombatManager.Instance.IsInProgress || who.CombatState == null) { return; }
            if (VegetaCoreHooks.IsVegeta(who.Player))
            {
                if (who.Player.Creature != who) { return; }
                s_seen.Add(result, Yes);
                s_hits.GetOrCreateValue(who).Add(Time.GetTicksMsec());
                VegetaCombatPresentation.TryPlayHitReaction(who);
                VegetaGogetaPower.HurtNow(who, result);
                return;
            }
            bool stands = !result.WasTargetKilled && who.IsAlive;
            if (who.Monster is Android19 && stands)
            {
                s_seen.Add(result, Yes);
                Android19Moves.Hurt(who); Android19Voice.Hurt(who);
            }
            else if (who.Monster is Dodoria && stands)
            {
                s_seen.Add(result, Yes);
                DodoriaMoves.Hurt((Dodoria)who.Monster);
            }
            else if (who.Monster is CellBoss)
            {
                CellBoss cell = (CellBoss)who.Monster;
                s_seen.Add(result, Yes);
                // the hit that ends a phase leaves him at 1 HP; the brain marks it a moment later (AfterCurrentHpChanged)
                VegetaCellHurt.Hit(who, result.UnblockedDamage, cell.PhaseTransitionPending || (cell.Phase < 3 && who.CurrentHp <= 1));
            }
            else if (who.Monster is CellJuniorBase && stands)
            {
                s_seen.Add(result, Yes);
                VegetaCellJrPoses.Hit(who, false);
            }
        }

        [HarmonyPatch(typeof(NDamageNumVfx), "Create", new Type[] { typeof(Creature), typeof(DamageResult) })]
        public static class NumberPatch
        {
            public static void Postfix(Creature target, DamageResult result)
            {
                try { Show(target, result); }
                catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaHitMoment"); }
            }
        }
    }
}
