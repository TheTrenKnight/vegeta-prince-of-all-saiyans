using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches
{
    internal static class VegetaSceneWait
    {
        // until the scene of <me> is over (null: everybody's); it ends itself at the latest a few seconds after its last picture
        internal static async Task For(Creature me)
        {
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            while (tree != null && VegetaTransformScene.Runs(me) && CombatManager.Instance != null && !CombatManager.Instance.IsOverOrEnding)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }

        internal static async Task<int> Card(Task<int> plays, Creature me) { int n = await plays; await For(me); return n; }

        internal static async Task Again(Task played, CardModel card, Creature me) { await played; if (Steps(card)) { await For(me); } }

        internal static bool EmptyRepeat(CardPlay play)
        {
            CardModel card = play == null ? null : play.Card;
            return (card is VegetaMod.VegetaCode.Cards.Ancient.VegetaTheLegendarySuperSaiyan || card is VegetaMod.VegetaCode.Cards.Ancient.VegetaSuperSaiyanGodTransform) && (VegetaMod.VegetaCode.Forms.VegetaFormRules.FreePlay(play) ? LastStage(card) : play.PlayIndex > 0 && !Steps(card));
        }

        private static bool LastStage(CardModel card)
        {
            Creature me = card.Owner == null ? null : card.Owner.Creature;
            if (me == null) { return false; }
            if (card is VegetaMod.VegetaCode.Cards.Ancient.VegetaSuperSaiyanGodTransform) { return VegetaMod.VegetaCode.Forms.VegetaGodPride.Stage(me) >= 3; }
            var super = me.GetPower<VegetaMod.VegetaCode.Powers.VegetaSuperSaiyanPower>();
            return super != null && super.Amount >= 3;
        }

        private static bool Steps(CardModel card)
        {
            if (card is VegetaMod.VegetaCode.Cards.Ancient.VegetaTheLegendarySuperSaiyan) { return VegetaMod.VegetaCode.Cards.VegetaCardRules.LegendaryReady(card, true); }
            return card is VegetaMod.VegetaCode.Cards.Ancient.VegetaSuperSaiyanGodTransform && VegetaMod.VegetaCode.Forms.VegetaGodPride.StepReady(card, true);
        }

        internal static async Task Enemies(Task before) { await before; await For(null); }
    }

    // the last step before a card's play begins, by hand or not (CardModel.OnPlayWrapper)
    [HarmonyPatch(typeof(CardModel), "GeneratePlayCount")]
    public static class VegetaSceneWaitCard
    {
        public static void Postfix(CardModel __instance, ref Task<int> __result)
        {
            Player owner = __instance == null ? null : __instance.Owner;
            if (__result != null && owner != null && owner.Creature != null && VegetaTransformScene.Runs(owner.Creature)) { __result = VegetaSceneWait.Card(__result, owner.Creature); }
        }
    }

    [HarmonyPatch(typeof(Hook), "AfterCardPlayed")]
    public static class VegetaSceneWaitAgain
    {
        public static void Postfix(CardPlay cardPlay, ref Task __result)
        {
            CardModel card = cardPlay == null ? null : cardPlay.Card;
            if (__result == null || card == null || cardPlay.PlayIndex + 1 >= cardPlay.PlayCount || card.Owner == null || card.Owner.Creature == null) { return; }
            __result = VegetaSceneWait.Again(__result, card, card.Owner.Creature);
        }
    }

    [HarmonyPatch(typeof(Hook), "BeforeSideTurnStart")]
    public static class VegetaSceneWaitEnemies
    {
        public static void Postfix(CombatSide side, ref Task __result)
        {
            if (__result != null && side == CombatSide.Enemy && VegetaTransformScene.Runs(null)) { __result = VegetaSceneWait.Enemies(__result); }
        }
    }
}
