// Blitz shows its map as one row in the top bar and turns the marker over so that it points up at the room (NBlitzTopBarMap calls
// NMapMarker.Invert; the marker is then drawn with a scale of -1 from top to bottom).

using System;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch]
public static class VegetaBlitzMarkerPatch
{
	private const string PlainFile = "map_marker_char_name.png";
	private const string BlitzFile = "map_marker_blitz.png";
	private const string BlitzPath = "res://Vegeta/Images/Charui/" + BlitzFile;
	private const string PlainPath = "res://Vegeta/Images/Charui/" + PlainFile;

	private static readonly FieldInfo s_inverted = AccessTools.Field(typeof(NMapMarker), "_isInverted");

	private static bool Prepare()
	{
		return TargetMethod() != null && s_inverted != null;
	}

	private static MethodBase TargetMethod()
	{
		return AccessTools.Method(typeof(NMapMarker), "Invert");
	}

	// Vegeta.cs gives the path without res://, the game may hand it back either way
	private static bool Same(string path, string ours)
	{
		return path == ours || "res://" + path == ours;
	}

	private static void Postfix(NMapMarker __instance)
	{
		try
		{
			string now = __instance.Texture == null ? null : __instance.Texture.ResourcePath;
			if (string.IsNullOrEmpty(now)) { return; }
			bool turned = (bool)s_inverted.GetValue(__instance);
			// only Vegeta's own marker, by its whole path: many character mods call theirs map_marker_char_name.png too
			string want = turned && Same(now, PlainPath) ? BlitzPath
				: !turned && Same(now, BlitzPath) ? PlainPath : null;
			if (want == null || !ResourceLoader.Exists(want)) { return; }
			Texture2D picture = ResourceLoader.Load<Texture2D>(want, null, ResourceLoader.CacheMode.Reuse);
			if (picture != null) { __instance.Texture = picture; }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaBlitzMarkerPatch");
		}
	}
}
