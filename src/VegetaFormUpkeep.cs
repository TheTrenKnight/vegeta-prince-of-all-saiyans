using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
    // Every form's Ki upkeep at the very end of turn start.
    // The game starts a turn with energy reset, draw, the player-turn-start passes (early / normal / late) and then the side-turn-
    // start passes (normal / late); within a pass powers run before relics.
    public static class VegetaFormUpkeep
    {
        private static bool TakesPart(Creature me, IReadOnlyList<Creature> participants)
        {
            if (participants == null) { return true; }
            for (int i = 0; i < participants.Count; i++) { if (participants[i] == me) { return true; } }
            return false;
        }

        private static Player Owner(PowerModel power, CombatSide side, IReadOnlyList<Creature> participants)
        {
            Creature me = power == null ? null : power.Owner;
            if (me == null || me.IsDead || side != me.Side || me.Player == null || me.Player.PlayerCombatState == null) { return null; }
            if (!TakesPart(me, participants)) { return null; }
            return me.Player;
        }

        public static Task Ss4(PowerModel power, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
        {
            Player p = Owner(power, side, participants);
            return p == null ? Task.FromResult(0) : VegetaFormCode.Ss4Blutz(power, new ThrowingPlayerChoiceContext(), p);
        }

        public static Task God(PowerModel power, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
        {
            Player p = Owner(power, side, participants);
            return p == null ? Task.FromResult(0) : VegetaGodPride.Upkeep(power, new ThrowingPlayerChoiceContext(), p);
        }

        public static Task Blue(PowerModel power, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
        {
            Player p = Owner(power, side, participants);
            return p == null ? Task.FromResult(0) : VegetaFormCode.BlueKi(power, new ThrowingPlayerChoiceContext(), p);
        }

        public static Task Evolved(PowerModel power, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
        {
            Player p = Owner(power, side, participants);
            return p == null ? Task.FromResult(0) : VegetaGodPride.Upkeep(power, new ThrowingPlayerChoiceContext(), p);
        }

        // Super Saiyan 1-3 (forward of VegetaFormCode.SsUpkeep): VegetaSupremacy.SsUpkeep's stage costs, on his turns only
        public static Task Ss(PowerModel power, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combat)
        {
            if (Owner(power, side, participants) == null) { return Task.FromResult(0); }
            return VegetaSupremacy.SsUpkeep(power, side, participants, combat);
        }

        // Super Vegeta (forward of VegetaSuperVegetaPower.AfterSideTurnStartLate): its 1 Ki upkeep, as before, on his turns only
        public static async Task SuperVegeta(PowerModel model, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combat)
        {
            VegetaSuperVegetaPower self = (VegetaSuperVegetaPower)model;
            Creature owner = self.Owner;
            if (owner == null || owner.GetPower<VegetaSuperVegetaPower>() != self) { return; }
            if (Owner(self, side, participants) == null) { return; }
            ((VegetaPower)self).FlashNow();
            if (owner.Player.PlayerCombatState.Stars < 1)
            {
                await PowerCmd.Remove<VegetaSuperVegetaPower>(owner);
                VegetaFormVisuals.Refresh(owner);
            }
            else
            {
                await PlayerCmd.LoseStars(1m, owner.Player);
            }
        }
    }
}
