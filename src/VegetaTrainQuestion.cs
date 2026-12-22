using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Gravity;

public static class VegetaTrainQuestion
{
	private const string Table = "settings_ui";
	private const string Key = "VEGETAMOD-GRAVITY_ROOM.";

	private static string T(string key)
	{
		return new LocString(Table, Key + key).GetFormattedText();
	}

	public static Task<int?> Ask(bool dexterityOpen)
	{
		TaskCompletionSource<int?> done = new TaskCompletionSource<int?>();
		try
		{
			Control room = NRestSiteRoom.Instance;
			if (room == null || !GodotObject.IsInstanceValid(room)) { done.TrySetResult(null); return done.Task; }
			float unit = Math.Max(0.5f, room.Size.Y / 1440f);

			Control layer = new Control { Name = "VegetaTrainQuestion", MouseFilter = Control.MouseFilterEnum.Stop };
			layer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			ColorRect shade = new ColorRect { Color = new Color(0f, 0f, 0f, 0.55f), MouseFilter = Control.MouseFilterEnum.Ignore };
			shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			layer.AddChild(shade);

			void Answer(int? value)
			{
				if (done.Task.IsCompleted) { return; }
				if (GodotObject.IsInstanceValid(layer)) { layer.QueueFree(); }
				done.TrySetResult(value);
			}
			// should the rest site go away under the question (the run ends, the game closes), the wait ends too
			layer.TreeExiting += () => done.TrySetResult(null);

			CenterContainer centre = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
			centre.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			layer.AddChild(centre);

			PanelContainer panel = new PanelContainer();
			panel.AddThemeStyleboxOverride("panel", Box(new Color(0.086f, 0.055f, 0.157f, 0.96f), new Color(0.24f, 0.17f, 0.38f), unit, 28f));
			centre.AddChild(panel);
			VBoxContainer column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			column.AddThemeConstantOverride("separation", (int)(22f * unit));
			panel.AddChild(column);

			Label title = new Label { Text = T("trainTitle"), HorizontalAlignment = HorizontalAlignment.Center };
			title.AddThemeFontSizeOverride("font_size", (int)(40f * unit));
			title.AddThemeColorOverride("font_color", new Color(0.94f, 0.77f, 0.31f));
			column.AddChild(title);

			HBoxContainer row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			row.AddThemeConstantOverride("separation", (int)(26f * unit));
			column.AddChild(row);
			Button strength = Choice(T("trainStrength"), Icon<VegetaMod.VegetaCode.Powers.VegetaGravityStrengthPower>(), unit, new Color(0.95f, 0.42f, 0.36f), () => Answer(0));
			row.AddChild(strength);
			Button dexterity = Choice(T("trainDexterity"), Icon<VegetaMod.VegetaCode.Powers.VegetaGravityDexterityPower>(), unit, new Color(0.47f, 0.86f, 0.47f), () => Answer(1));
			if (!dexterityOpen)
			{
				// trained already in this act: shown, greyed, not clickable
				dexterity.Disabled = true;
				dexterity.FocusMode = Control.FocusModeEnum.None;
				dexterity.MouseDefaultCursorShape = Control.CursorShape.Arrow;
				dexterity.Modulate = new Color(1f, 1f, 1f, 0.42f);
				dexterity.AddThemeStyleboxOverride("disabled", Box(new Color(0.12f, 0.09f, 0.18f), new Color(0.22f, 0.18f, 0.30f), unit, 14f));
				dexterity.AddThemeColorOverride("font_disabled_color", new Color(0.47f, 0.86f, 0.47f));
			}
			row.AddChild(dexterity);

			Label note = new Label { Text = T(dexterityOpen ? "trainDexterityNote" : "trainDexterityUsed"), HorizontalAlignment = HorizontalAlignment.Center };
			note.AddThemeFontSizeOverride("font_size", (int)(24f * unit));
			note.AddThemeColorOverride("font_color", dexterityOpen ? new Color(0.72f, 0.70f, 0.78f) : new Color(0.93f, 0.60f, 0.45f));
			column.AddChild(note);

			Button back = new Button { Text = T("trainBack"), FocusMode = Control.FocusModeEnum.All, MouseDefaultCursorShape = Control.CursorShape.PointingHand, Flat = true };
			back.AddThemeFontSizeOverride("font_size", (int)(28f * unit));
			back.AddThemeColorOverride("font_color", new Color(0.78f, 0.76f, 0.82f));
			back.AddThemeColorOverride("font_hover_color", Colors.White);
			back.Pressed += () => Answer(null);
			column.AddChild(back);

			// controller / keyboard: is one in use right now? (the rest site button that was pressed holds the focus then)
			bool focusedBefore = room.GetViewport() != null && room.GetViewport().GuiGetFocusOwner() != null;
			room.AddChild(layer);
			Button right = dexterityOpen ? dexterity : strength;
			strength.FocusNeighborLeft = strength.FocusNeighborTop = strength.GetPath();
			strength.FocusNeighborRight = right.GetPath();
			strength.FocusNeighborBottom = back.GetPath();
			dexterity.FocusNeighborLeft = strength.GetPath();
			dexterity.FocusNeighborRight = dexterity.FocusNeighborTop = dexterity.GetPath();
			dexterity.FocusNeighborBottom = back.GetPath();
			back.FocusNeighborTop = back.FocusNeighborLeft = back.FocusNeighborRight = strength.GetPath();
			back.FocusNeighborBottom = back.GetPath();
			if (focusedBefore) { strength.GrabFocus(); }
			SceneTree tree = layer.GetTree();
			Action tick = null;
			tick = () =>
			{
				try
				{
					if (!GodotObject.IsInstanceValid(layer) || !layer.IsInsideTree() || done.Task.IsCompleted) { tree.ProcessFrame -= tick; return; }
					if (!ActiveScreenContext.Instance.IsCurrent(NRestSiteRoom.Instance)) { return; }
					if (Pressed("mega_back") || (Pressed("ui_cancel") && !Pressed("mega_pause_and_back"))) { Answer(null); return; }
					Control owner = layer.GetViewport().GuiGetFocusOwner();
					if ((owner == null || !layer.IsAncestorOf(owner)) && (Pressed("ui_left") || Pressed("ui_right") || Pressed("ui_up") || Pressed("ui_down")))
					{
						strength.GrabFocus();
					}
					else if (owner != null && Pressed("ui_select"))
					{
						if (owner == strength) { Answer(0); }
						else if (owner == dexterity && dexterityOpen) { Answer(1); }
						else if (owner == back) { Answer(null); }
					}
				}
				catch (Exception ex)
				{
					tree.ProcessFrame -= tick;
					VegetaLog.Caught(ex, "VegetaTrainQuestion.Tick");
				}
			};
			tree.ProcessFrame += tick;
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaTrainQuestion.Ask");
			done.TrySetResult(null);
		}
		return done.Task;
	}

	private static bool Pressed(string action)
	{
		return InputMap.HasAction(action) && Input.IsActionJustPressed(action);
	}

	private static Texture2D Icon<T>() where T : PowerModel
	{
		try { return ModelDb.Power<T>().BigIcon ?? ModelDb.Power<T>().Icon; }
		catch (Exception) { return null; }
	}

	private static StyleBoxFlat Box(Color fill, Color edge, float unit, float pad)
	{
		StyleBoxFlat box = new StyleBoxFlat { BgColor = fill, BorderColor = edge };
		box.SetBorderWidthAll(Math.Max(1, (int)(3f * unit)));
		box.SetCornerRadiusAll((int)(14f * unit));
		box.SetContentMarginAll(pad * unit);
		return box;
	}

	private static Button Choice(string text, Texture2D icon, float unit, Color word, Action pressed)
	{
		Button button = new Button
		{
			Text = text,
			Icon = icon,
			ExpandIcon = true,
			FocusMode = Control.FocusModeEnum.All,
			MouseDefaultCursorShape = Control.CursorShape.PointingHand,
			CustomMinimumSize = new Vector2(360f * unit, 110f * unit)
		};
		button.AddThemeFontSizeOverride("font_size", (int)(34f * unit));
		button.AddThemeConstantOverride("icon_max_width", (int)(72f * unit));
		button.AddThemeConstantOverride("h_separation", (int)(16f * unit));
		button.AddThemeColorOverride("font_color", word);
		button.AddThemeColorOverride("font_hover_color", Colors.White);
		button.AddThemeColorOverride("font_pressed_color", Colors.White);
		button.AddThemeStyleboxOverride("normal", Box(new Color(0.16f, 0.11f, 0.26f), new Color(0.33f, 0.25f, 0.50f), unit, 14f));
		button.AddThemeStyleboxOverride("hover", Box(new Color(0.24f, 0.17f, 0.38f), new Color(0.94f, 0.77f, 0.31f), unit, 14f));
		button.AddThemeStyleboxOverride("pressed", Box(new Color(0.30f, 0.21f, 0.46f), new Color(0.94f, 0.77f, 0.31f), unit, 14f));
		button.Pressed += pressed;
		return button;
	}
}
