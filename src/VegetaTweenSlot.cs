// VegetaTweenSlot: one running tween per node and property.
// Used by VegetaGravitySelect (the dial's pulse, the room's light) and VegetaTrainScreen (the buttons' hover growth).

using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Gravity;

public static class VegetaTweenSlot
{
	// node instance id + property name -> the tween running on it now
	private static readonly Dictionary<string, Tween> s_running = new Dictionary<string, Tween>();

	/// <summary>A new tween on this node for this property; the one still running on it, if any, is stopped first.</summary>
	public static Tween Start(Node node, string property)
	{
		string key = node.GetInstanceId() + ":" + property;
		// tweens Godot ended itself (their node was freed, a screen closed mid-animation) never report Finished: drop them here
		List<string> dead = null;
		foreach (KeyValuePair<string, Tween> entry in s_running)
		{
			if (entry.Key != key && (entry.Value == null || !GodotObject.IsInstanceValid(entry.Value) || !entry.Value.IsValid())) { (dead ??= new List<string>()).Add(entry.Key); }
		}
		if (dead != null) { foreach (string gone in dead) { s_running.Remove(gone); } }
		if (s_running.TryGetValue(key, out Tween before) && GodotObject.IsInstanceValid(before) && before.IsValid()) { before.Kill(); }
		Tween tween = node.CreateTween();
		s_running[key] = tween;
		tween.Finished += () =>
		{
			if (s_running.TryGetValue(key, out Tween now) && now == tween) { s_running.Remove(key); }
		};
		return tween;
	}
}
