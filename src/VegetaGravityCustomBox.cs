// VegetaGravityCustomBox: the gravity level on the Custom Mode page.
// In co-op the list of players stands in that space: there the box is one line under the page's title, its rules in a tip under the
// mouse.
// VegetaGravitySelect decides what is shown and does the stepping; this class only draws the box.

using System;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Patches;

internal static class VegetaGravityCustomBox
{
	private const string BoxName = "VegetaGravityBox";
	private static int s_rank;      // the level shown, for the tip

	// mode: 0 = hidden, 1 = read only, 2 = with arrows (VegetaGravitySelect.Mode)
	internal static void Show(Control screen, int mode, int rank, string rules)
	{
		Control ui = screen.GetNodeOrNull<Control>(BoxName);
		if (mode == 0)
		{
			if (ui != null) { ui.Visible = false; Tip(ui.GetNode<Control>("Rules"), false); }
			return;
		}
		if (ui == null) { ui = Build(screen); }
		if (ui == null) { return; }
		ui.Visible = true;
		ui.GetNode<Control>("Raise").Visible = ui.GetNode<Control>("Lower").Visible = mode == 2;
		s_rank = rank;
		if (Party(screen)) { rules = rules.Split('\n')[0]; }
		else if (mode == 2 && LocString.Exists("settings_ui", "VEGETAMOD-GRAVITY_ROOM.keysCustom"))
		{
			rules += "\n[color=#948c78]" + VegetaGravitySelect.T("keysCustom") + "[/color]";
		}
		ui.GetNode<RichTextLabel>("Rules/Text").Text = rules;
		Layout(screen, ui);
	}

	// the other players' list is on the page
	private static bool Party(Control screen)
	{
		Control others = screen.GetNodeOrNull<Control>("%RemotePlayerContainer");
		return others != null && others.Visible;
	}

	private static void Tip(Control box, bool on)
	{
		try
		{
			MegaCrit.Sts2.Core.Nodes.HoverTips.NHoverTipSet.Remove(box);
			if (on && s_rank > 0) { MegaCrit.Sts2.Core.Nodes.HoverTips.NHoverTipSet.CreateAndShow(box, VegetaGravitySelect.ScouterTip(s_rank), MegaCrit.Sts2.Core.HoverTips.HoverTipAlignment.Right); }
		}
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGravityCustomBox.Tip"); }
	}

	private static Control Build(Control screen)
	{
		RichTextLabel look = screen.GetNodeOrNull<Control>("%AscensionPanel")?.GetNodeOrNull<RichTextLabel>("HBoxContainer/AscensionDescription/Description");
		Texture2D arrow = ResourceLoader.Exists(VegetaGravitySelect.ArrowPicture) ? ResourceLoader.Load<Texture2D>(VegetaGravitySelect.ArrowPicture) : null;
		if (look == null || arrow == null)
		{
			GD.Print("[Vegeta] Gravity Room: the Custom page's text style or the arrow picture was not found; no box there.");
			return null;
		}
		Control ui = new Control { Name = BoxName, MouseFilter = Control.MouseFilterEnum.Ignore };
		ui.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		PanelContainer box = new PanelContainer { Name = "Rules", MouseFilter = Control.MouseFilterEnum.Pass };
		StyleBoxFlat style = new StyleBoxFlat { BgColor = new Color(0.086f, 0.055f, 0.157f, 0.86f), BorderColor = new Color(0.24f, 0.17f, 0.38f, 1f) };   // as on his own page
		style.SetBorderWidthAll(2);
		style.SetCornerRadiusAll(14);
		style.ContentMarginLeft = 22f; style.ContentMarginRight = 22f; style.ContentMarginTop = 12f; style.ContentMarginBottom = 14f;
		box.AddThemeStyleboxOverride("panel", style);
		RichTextLabel text = new RichTextLabel
		{
			Name = "Text",
			BbcodeEnabled = true,
			FitContent = true,
			ScrollActive = false,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		text.AddThemeFontOverride("normal_font", look.GetThemeFont("normal_font"));
		text.AddThemeFontOverride("bold_font", look.GetThemeFont("bold_font"));
		box.AddChild(text);
		box.MouseEntered += () => Tip(box, Party(screen));
		box.MouseExited += () => Tip(box, false);
		box.TreeExiting += () => Tip(box, false);
		ui.AddChild(box);
		ui.AddChild(VegetaGravitySelect.RockerHalf("Raise", arrow, 1));
		ui.AddChild(VegetaGravitySelect.RockerHalf("Lower", arrow, -1));
		screen.AddChild(ui);
		screen.Resized += () =>
		{
			try { if (GodotObject.IsInstanceValid(ui) && ui.Visible) { Layout(screen, ui); } }
			catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGravityCustomBox.Resized"); }
		};
		SceneTree frames = screen.GetTree();
		if (frames != null)
		{
			Action tick = null;
			tick = () =>
			{
				try
				{
					if (!GodotObject.IsInstanceValid(screen) || !GodotObject.IsInstanceValid(ui) || !ui.IsInsideTree()) { frames.ProcessFrame -= tick; return; }
					if (!ui.IsVisibleInTree() || !ui.GetNode<Control>("Raise").Visible) { return; }
					if (!MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext.ActiveScreenContext.Instance.IsCurrent((MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext.IScreenContext)screen)) { return; }
					int step = VegetaGravitySelect.Pressed("ui_alt_up") ? 1 : VegetaGravitySelect.Pressed("ui_alt_down") ? -1 : 0;
					if (step != 0) { VegetaGravitySelect.Step(step); }
				}
				catch (Exception ex)
				{
					frames.ProcessFrame -= tick;
					VegetaLog.Caught(ex, "VegetaGravityCustomBox.Keys");
				}
			};
			frames.ProcessFrame += tick;
		}
		return ui;
	}

	// the box stands on the mode list, as wide as the list and the seed field together, and grows upward; the arrows are in its
	// bottom right corner, so they stay under the mouse when a level brings more lines; the text keeps clear of them.
	// Its text shrinks a size at a time until it stays clear of the page's title.
	private static void Layout(Control screen, Control ui)
	{
		Control list = screen.GetNodeOrNull<Control>("%GameModeDropdown"), seed = screen.GetNodeOrNull<Control>("%SeedInput"), title = screen.GetNodeOrNull<Control>("%CustomModeTitle");
		if (list == null) { return; }
		Transform2D here = screen.GetGlobalTransform().AffineInverse();
		float unit = screen.Size.Y / 1440f;
		Vector2 at = here * list.GlobalPosition;
		float right = seed == null ? at.X + 760f * unit : (here * (seed.GlobalPosition + new Vector2(seed.Size.X, 0f))).X;
		float top = title == null ? 0.16f * screen.Size.Y : (here * (title.GlobalPosition + new Vector2(0f, title.Size.Y))).Y + 12f * unit;
		float wide = Math.Max(560f * unit, right - at.X), bottom = Party(screen) ? top + 62f * unit : at.Y - 22f * unit, key = 40f * unit;
		PanelContainer box = ui.GetNode<PanelContainer>("Rules");
		RichTextLabel text = box.GetNode<RichTextLabel>("Text");
		int font = Math.Max(12, (int)(28f * unit));
		float keys = 2.2f * key + 8f * unit, room = wide - 44f - keys;
		StyleBoxFlat style = box.GetThemeStylebox("panel") as StyleBoxFlat;
		if (style != null) { style.ContentMarginRight = 22f + keys; }
		Vector2 size;
		while (true)
		{
			text.AddThemeFontSizeOverride("normal_font_size", font);
			text.AddThemeFontSizeOverride("bold_font_size", font);
			text.CustomMinimumSize = new Vector2(room, 0f);
			text.Size = new Vector2(room, 0f);
			box.ResetSize();
			size = box.GetCombinedMinimumSize();
			if (font <= 11 || bottom - size.Y >= top) { break; }
			font--;
		}
		box.Size = new Vector2(wide, size.Y);
		box.Position = new Vector2(at.X, bottom - size.Y);
		foreach (bool up in new[] { true, false })
		{
			Control half = ui.GetNode<Control>(up ? "Raise" : "Lower");
			half.Size = new Vector2(key, key);
			half.Position = box.Position + new Vector2(wide - (up ? 2.2f : 1.2f) * key - 8f * unit, size.Y - key - Math.Min(10f * unit, (size.Y - key) / 2f));
			TextureRect arrow = half.GetNode<TextureRect>("Arrow");
			float w = key * 0.6f, h = arrow.Texture == null ? w : w * arrow.Texture.GetHeight() / arrow.Texture.GetWidth();
			arrow.Size = new Vector2(w, h);
			arrow.Position = new Vector2((key - w) / 2f, (key - h) / 2f);
			arrow.PivotOffset = arrow.Size / 2f;
		}
	}
}
