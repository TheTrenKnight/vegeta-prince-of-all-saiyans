using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Patches
{
    // Vegeta's core rules, run for the character itself.
    // - HP lost in combat: the hurt reaction (pose, flinch, hit sound, "getting hit" voice, low-HP lines) and the Ultra Ego meter.
    // - card played: The Legendary Super Saiyan / Super Vegeta follow-up (Charge Ki or Born a Prince + End Transformation to the
    //   Hand), Blutz Wave Energy from Ego cards.
    // - combat entered: Ultra Ego state reset; turn 1 is marked for the transformation-card retrieval.
    // - turn start: turn 1's transformation-card retrieval; Ultra Ego turn tracking.
    // - combat end: Pride, Ultra Ego, Destroyer, Blutz Wave Energy and Super Saiyan 4 removed; Ultra Ego state reset.
    // Per-player state (follow-up pending, turn 1 pending) lives here, keyed weakly by the Player, instead of on the relic.
    public static class VegetaCoreHooks
    {
        private sealed class State
        {
            public bool FollowupPending;
            public bool FirstTurnPending;
        }

        private static readonly ConditionalWeakTable<Player, State> s_state = new ConditionalWeakTable<Player, State>();

        private static State Of(Player p) { return s_state.GetOrCreateValue(p); }

        public static bool IsVegeta(Player p) { return p != null && p.Character is VegetaMod.VegetaCode.Characters.Vegeta; }

        // The Legendary Super Saiyan / Super Vegeta: their play marks the follow-up that runs once the card has finished (VegetaFormRules)
        public static void MarkFollowup(Player p)
        {
            if (IsVegeta(p)) { Of(p).FollowupPending = true; }
        }

        private static async Task Then(Task first, Func<Task> next)
        {
            if (first != null) { await first; }
            await next();
        }

        // ---- HP lost
        public static async Task HpChanged(Creature creature, decimal delta)
        {
            if (delta < 0m && VegetaMod.VegetaCode.Presentation.VegetaHitMoment.SeenHp(creature)) { return; }
            Player owner = creature == null ? null : creature.Player;
            if (!IsVegeta(owner) || owner.Creature != creature || delta >= 0m || !CombatManager.Instance.IsInProgress || creature.CombatState == null) { return; }
            VegetaCombatPresentation.TryPlayHitReaction(creature);
        }

        // ---- card played
        public static async Task CardPlayed(PlayerChoiceContext ctx, CardPlay play)
        {
            CardModel card = play == null ? null : play.Card;
            Player owner = card == null ? null : card.Owner;
            if (!IsVegeta(owner)) { return; }
            State st = Of(owner);
            if (st.FollowupPending && VegetaTransformRules.SameFollowupCard(((AbstractModel)card).Id, ((AbstractModel)ModelDb.Card<VegetaTheLegendarySuperSaiyan>()).Id))
            {
                st.FollowupPending = false;
                await TransformFollowup(owner, card);
            }
        }

        private static async Task TransformFollowup(Player player, CardModel transform)
        {
            if (CombatManager.Instance.IsInProgress && player.PlayerCombatState != null && player.Creature != null && player.Creature.CombatState != null)
            {
                await VegetaFormRetrieval.RetrieveChargeKi(player, (AbstractModel)(object)transform);
                ModelId end = ((AbstractModel)ModelDb.Card<VegetaEndTransformation>()).Id;
                if (!player.PlayerCombatState.AllCards.Any((CardModel c) => ((AbstractModel)c).Id == end))
                {
                    await CardPileCmd.AddGeneratedCardToCombat((CardModel)(object)player.Creature.CombatState.CreateCard<VegetaEndTransformation>(player), (PileType)2, player, (CardPilePosition)1);
                }
            }
        }

        // ---- combat entered
        public static void RoomEntered(IRunState runState, AbstractRoom room)
        {
            if (!(room is CombatRoom) || runState == null) { return; }
            foreach (Player p in ((IPlayerCollection)runState).Players)
            {
                if (!IsVegeta(p)) { continue; }
                State st = Of(p);
                st.FollowupPending = false;
                st.FirstTurnPending = true;
            }
        }

        // ---- turn start
        public static async Task TurnStart(Player player)
        {
            if (!IsVegeta(player)) { return; }
            State st = Of(player);
            if (st.FirstTurnPending)
            {
                st.FirstTurnPending = false;
                await VegetaFormRetrieval.RetrieveTransform(player, (AbstractModel)(object)player.Character);
            }
        }

        // ---- combat end
        public static async Task CombatEnd(IRunState runState)
        {
            if (runState == null) { return; }
            foreach (Player p in ((IPlayerCollection)runState).Players.ToList())
            {
                if (!IsVegeta(p)) { continue; }
                State st = Of(p);
                st.FollowupPending = false;
                st.FirstTurnPending = false;
                Creature me = p.Creature;
                if (me != null)
                {
                    await PowerCmd.Remove<VegetaSaiyanPridePower>(me);
                    await PowerCmd.Remove<VegetaInsightUltraEgoPower>(me);
                    await PowerCmd.Remove<VegetaUltraEgoPower>(me);
                    await PowerCmd.Remove<VegetaUltraEgoDestroyerPower>(me);
                    await PowerCmd.Remove<VegetaBlutzWaveEnergyPower>(me);
                    await PowerCmd.Remove<VegetaSuperSaiyan4Power>(me);
                }
            }
        }

        // ---- the game's hooks (each wraps the hook's own Task, so the moved code runs after every listener, in the hook's await chain)
        [HarmonyPatch(typeof(Hook), "AfterCurrentHpChanged")]
        public static class HpPatch
        {
            public static void Postfix(ref Task __result, Creature creature, decimal delta)
            {
                try { if (creature != null && delta < 0m && IsVegeta(creature.Player)) { Task first = __result; __result = Then(first, () => HpChanged(creature, delta)); } }
                catch (Exception ex) { GD.PrintErr("[Vegeta] core HP hook: " + ex.Message); }
            }
        }

        [HarmonyPatch(typeof(Hook), "AfterCardPlayed")]
        public static class CardPatch
        {
            public static void Postfix(ref Task __result, PlayerChoiceContext choiceContext, CardPlay cardPlay)
            {
                try
                {
                    CardModel card = cardPlay == null ? null : cardPlay.Card;
                    if (card != null && IsVegeta(card.Owner)) { Task first = __result; __result = Then(first, () => CardPlayed(choiceContext, cardPlay)); }
                }
                catch (Exception ex) { GD.PrintErr("[Vegeta] core card hook: " + ex.Message); }
            }
        }

        [HarmonyPatch(typeof(Hook), "AfterRoomEntered")]
        public static class RoomPatch
        {
            public static void Postfix(ref Task __result, IRunState runState, AbstractRoom room)
            {
                try { RoomEntered(runState, room); }
                catch (Exception ex) { GD.PrintErr("[Vegeta] core room hook: " + ex.Message); }
                try { if (room is CombatRoom && runState != null) { VegetaMod.VegetaCode.Presentation.VegetaCrashLanding.Begin(runState, (CombatRoom)room); } }
                catch (Exception ex) { GD.PrintErr("[Vegeta] crash landing: " + ex.Message); }
            }
        }

        [HarmonyPatch(typeof(Hook), "AfterPlayerTurnStart")]
        public static class TurnPatch
        {
            public static void Postfix(ref Task __result, Player player)
            {
                try { if (IsVegeta(player)) { Task first = __result; __result = Then(first, () => TurnStart(player)); } }
                catch (Exception ex) { GD.PrintErr("[Vegeta] core turn hook: " + ex.Message); }
            }
        }

        [HarmonyPatch(typeof(Hook), "AfterCombatEnd")]
        public static class EndPatch
        {
            public static void Postfix(ref Task __result, IRunState runState)
            {
                try { Task first = __result; __result = Then(first, () => CombatEnd(runState)); }
                catch (Exception ex) { GD.PrintErr("[Vegeta] core combat-end hook: " + ex.Message); }
            }
        }
    }
}
