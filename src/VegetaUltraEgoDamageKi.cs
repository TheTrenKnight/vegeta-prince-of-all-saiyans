using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
    // Ultra Ego / Ultra Ego Destroyer Ki only when an enemy attack damages you.
    public static class VegetaUltraEgoDamageKi
    {
        public static Task OnDamageReceived(PowerModel form, PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, int ki, bool retaliate)
        {
            if (result == null || result.UnblockedDamage <= 0) { return Task.FromResult(0); }
            return VegetaUltraEgoKi.OnDamageReceived(form, choiceContext, target, result, props, dealer, ki, retaliate);
        }
    }
}
