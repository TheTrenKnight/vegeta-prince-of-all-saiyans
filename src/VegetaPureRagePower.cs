// VegetaPureRagePower: the power "Pure Rage".
// Text: At the start of each turn, gain Ki.

using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Extensions;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaPureRagePower : VegetaPower
{
	private const string IconFile = "vegeta_energy_blast_summoned_power.png";

	public override string CustomPackedIconPath
	{
		get
		{
			return "vegeta_energy_blast_summoned_power.png".PowerImagePath();
		}
	}

	public override string CustomBigIconPath
	{
		get
		{
			return "vegeta_energy_blast_summoned_power.png".BigPowerImagePath();
		}
	}

	public override PowerType Type
	{
		get
		{
			return PowerType.Buff;
		}
	}

	public override PowerStackType StackType
	{
		get
		{
			return PowerStackType.Counter;
		}
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (base.Owner != null && player == base.Owner.Player && base.Amount > 0)
		{
			FlashNow();
			await PlayerCmd.GainStars(base.Amount, player);
		}
	}
}
