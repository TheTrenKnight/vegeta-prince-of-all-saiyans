// VegetaFightReset: game hook, prefix on CombatManager.Reset.

using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(CombatManager), "Reset")]
public static class VegetaFightReset
{
	public static void Prefix()
	{
		Forget(VegetaGogetaPower.ForgetFights);
		Forget(VegetaGogetaStandIn.ForgetFights);
		Forget(VegetaFusedAura.ForgetFights);
		Forget(VegetaFusionDance.ForgetFights);
		Forget(VegetaVegitoFusion.ForgetFights);
		Forget(VegetaVegitoMoves.ForgetFights);
		Forget(VegetaVegitoMoves2.ForgetFights);
		Forget(VegetaVegitoPunch.ForgetFights);
		Forget(VegetaVegitoChargePose.ForgetFights);
		Forget(VegetaVegitoHurt.ForgetFights);
		Forget(VegetaFrames.ForgetFights);
		Forget(VegetaCellSolarKamehamehaBeam.ForgetFights);
		Forget(VegetaRelicFlashHeight.ForgetSheets);
		Forget(VegetaFullPowerHitHold.ForgetFights);
		Forget(VegetaGogetaVisuals.ForgetFights);
		Forget(VegetaVegitoSwords.ForgetFights);
		Forget(VegetaGogetaCard.ForgetFights);
		Forget(VegetaGogetaStardustBreaker.ForgetDiscount);
		Forget(VegetaTailCut.ForgetFights);
		Forget(VegetaAura.ForgetSprites);
		Forget(VegetaCellHurt.ForgetSprites);
		Forget(VegetaCellSemiMoves.ForgetSprites);
		Forget(VegetaChargeAndGalickPoses.ForgetSprites);
		Forget(VegetaFxMotion.ForgetSprites);
		Forget(VegetaPoseGuard.ForgetSprites);
		Forget(VegetaPoseHold.ForgetSprites);
		// last: every held picture, then one collection, after all the lists above have let theirs go
		Forget(VegetaFrames.ForgetPictures);
	}

	// one list failing never stops the others, nor the game's own reset
	private static void Forget(Action clear)
	{
		try { clear(); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaFightReset"); }
	}
}
