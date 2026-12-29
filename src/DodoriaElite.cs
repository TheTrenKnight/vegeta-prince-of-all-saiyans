// DodoriaElite: the Dodoria elite fight (Act 1, Overgrowth), on Namek (scenes/backgrounds/vegetamod_dodoria in the pack). Never added to an act by BaseLib (IsValidForAct false):
// DodoriaElitePoolPatch puts it into the Overgrowth elite order per run, so the "mod elites" settings only change spawning, never registration (saves stay safe).

using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Monsters.FriezaForce;

namespace VegetaMod.VegetaCode.Encounters;

public sealed class DodoriaElite : CustomEncounterModel
{
	private const string EscapedKey = "DodoriaEscaped";

	private bool _escaped;

	// he got away: the rewards have no relic (DodoriaRewardPatch). Saved with the room, so leaving the game on the reward screen does not bring the relic back
	public bool Escaped
	{
		get { return _escaped; }
		set { AssertMutable(); _escaped = value; }
	}

	public DodoriaElite()
		: base(RoomType.Elite)
	{
	}

	public override IEnumerable<MonsterModel> AllPossibleMonsters => new MonsterModel[] { ModelDb.Monster<Dodoria>() };

	public override BackgroundAssets CustomEncounterBackground(ActModel parentAct, Rng rng)
	{
		return new BackgroundAssets("vegetamod_dodoria", rng);
	}

	// his drawings are loaded with the fight, not in the middle of a move
	public override IEnumerable<string> ExtraAssetPaths => DodoriaStage.AllPictures();

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
	{
		return new (MonsterModel, string?)[] { (ModelDb.Monster<Dodoria>().ToMutable(), null) };
	}

	public override Dictionary<string, string> SaveCustomState()
	{
		return new Dictionary<string, string> { [EscapedKey] = _escaped.ToString() };
	}

	public override void LoadCustomState(Dictionary<string, string> state)
	{
		string v;
		bool gone;
		Escaped = state != null && state.TryGetValue(EscapedKey, out v) && bool.TryParse(v, out gone) && gone;
	}

	public override bool IsValidForAct(ActModel act)
	{
		return false;
	}
}
