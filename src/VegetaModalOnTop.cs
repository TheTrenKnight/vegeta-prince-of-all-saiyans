// VegetaModalOnTop: game hook, postfix on NModalContainer.Add: the game's pop-up boxes (Disconnected, "Are you sure?", first-time
// tips) draw above everything the mod draws.
// When a joined co-op player was told "The host abandoned the game", his bright standing picture lay on top of the box and its Ok
// button; a base-game character in the same spot stays dimmed behind it.

using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NModalContainer), nameof(NModalContainer.Add))]
public static class VegetaModalOnTop
{
	private const int ModalLayer = 1000;   // above every layer number the mod uses (the highest is 100); the engine's limit is 4096
	private const int MaxLook = 20000;      // the most nodes looked at for a Vegeta figure (a pop-up is rare, so this runs seldom)

	private static int? s_gameLayer;        // the holder's own layer before we ever raised it

	public static void Postfix(NModalContainer __instance)
	{
		try
		{
			if (__instance == null) { return; }
			s_gameLayer ??= __instance.ZIndex;
			int want = VegetaOnScreen(__instance) ? ModalLayer : s_gameLayer.Value;
			if (__instance.ZIndex != want) { __instance.ZIndex = want; }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaModalOnTop");
		}
	}

	// is any of Vegeta's in-run figures in the scene right now?
	private static bool VegetaOnScreen(Node from)
	{
		SceneTree tree = from.GetTree();
		if (tree == null || tree.Root == null) { return false; }
		Stack<Node> left = new Stack<Node>();
		left.Push(tree.Root);
		int seen = 0;
		while (left.Count > 0 && seen++ < MaxLook)
		{
			Node node = left.Pop();
			if (VegetaPatchCode.IsVegetaVisual(node)) { return true; }
			foreach (Node child in node.GetChildren()) { left.Push(child); }
		}
		return false;
	}
}
