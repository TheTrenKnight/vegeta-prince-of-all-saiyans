using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Models.Events;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches
{
	[HarmonyPatch(typeof(TheArchitect), "DefineDialogues")]
	public static class VegetaArchitectDialoguePatch
	{

		public static void Postfix(AncientDialogueSet __result)
		{
			VegetaRunAndUiHooks.ArchitectDialogue(__result);
		}
	}
}
