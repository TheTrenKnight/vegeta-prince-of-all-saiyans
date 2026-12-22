// CellGames: The Cell Games event: the Accept / Decline choice that leads into the Cell fight instead of the Architect. Its options
// are built in VegetaEvents.CellOptions.

using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Events;

public sealed class CellGames : VegetaEventModel
{
	public override string CustomInitialPortraitPath => "res://images/events/vegetamod-cell_games.png";

	public override bool IsShared => true;

	public override bool IsAllowed(IRunState runState)
	{
		return false;
	}

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return VegetaEvents.CellOptions(this);
	}

	public override Task Resume(AbstractRoom room)
	{
		return VegetaSmallCode.CellResume(this, room);
	}

	public Task ScheduleEnterArchitect()
	{
		return VegetaSmallCode.ArchitectLater(this);
	}

	public Task EnterArchitect()
	{
		return VegetaSmallCode.ArchitectNow(this);
	}
}
