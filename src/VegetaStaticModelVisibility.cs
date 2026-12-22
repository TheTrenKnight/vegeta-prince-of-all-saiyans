// VegetaStaticModelVisibility: Hides and shows Vegeta's pictures around overlays (popups, reward and game-over screens), and applies
// the optional overlay hooks at start.

using Godot;
using HarmonyLib;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaStaticModelVisibility
{

	public static void TryApplyOverlayPatches(Harmony harmony)
	{
		VegetaPatchCode.PatchOverlays(harmony);
	}

	public static void HideAll(Node root)
	{
		SetModels(root, visible: false, includeRoomStaticModel: true);
	}

	public static void ShowAllActiveModels(Node root)
	{
		SetModels(root, visible: true, includeRoomStaticModel: true);
	}

	public static void HideRoomModelsOnly(Node root)
	{
		SetRoomModels(root, visible: false);
	}

	public static void ShowRoomModelsOnly(Node root)
	{
		SetRoomModels(root, visible: true);
	}

	private static void SetRoomModels(Node root, bool visible)
	{
		VegetaPatchCode.SetRoomModels(root, visible);
	}

	public static void PrepareGameOverVisuals(Node root, Node preservedRoot)
	{
		VegetaPatchCode.GameOverBodies(root, preservedRoot);
	}

	public static void NormalizeRaisedVegetaCreatureLayers(Node root)
	{
		VegetaPatchCode.LowerBodies(root);
	}

	public static void RestoreVegetaCreatureLayers(Node root)
	{
		VegetaPatchCode.RestoreBodies(root);
	}

	private static void SetModels(Node root, bool visible, bool includeRoomStaticModel)
	{
		VegetaPatchCode.SetModels(root, visible, includeRoomStaticModel);
	}
}
