// VegetaSoundButton: the sound button in the top bar.
// With a Vegeta in the run there is also "Quieter Prince", on or off (VegetaQuieterPrince).

using System;
using System.Reflection;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Models;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Gravity;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
public static class VegetaSoundButtonPatch
{
	[HarmonyPostfix]
	public static void Postfix(NTopBar __instance, IRunState runState)
	{
		try { VegetaSoundButton.Attach(__instance, runState); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSoundButton.Attach"); }
	}
}

// the game has just set which top bar item the controller goes to next: the button joins at the end (the method is private before v0.115.0)
[HarmonyPatch(typeof(NTopBar), "UpdateNavigation")]
public static class VegetaSoundButtonNavigationPatch
{
	[HarmonyPostfix]
	public static void Postfix(NTopBar __instance)
	{
		try { VegetaSoundButton.JoinNavigation(__instance); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSoundButton.JoinNavigation"); }
	}
}

public static class VegetaSoundButton
{
	private const string ButtonName = "VegetaSoundButton", PanelName = "VegetaSoundPanel", QuieterName = "VegetaQuieterSwitch", MusicName = "VegetaBossMusicSwitch", ScouterName = "VegetaScouterSwitch", FadedName = "VegetaFadedSwitch", TongueName = "VegetaVoiceTongueSwitch";
	private const float PanelWide = 440f, PanelTop = 93f, RowHigh = 36f;

	private static readonly Color Ink = new Color(0.094f, 0.129f, 0.157f), Cream = new Color(0.933f, 0.886f, 0.769f), Grey = new Color(0.588f, 0.573f, 0.525f);
	private static readonly Color Stone = new Color(0.169f, 0.243f, 0.290f), StoneLight = new Color(0.227f, 0.322f, 0.376f), Edge = new Color(0.078f, 0.118f, 0.145f);
	private static readonly Color Groove = new Color(0.098f, 0.145f, 0.176f), Gold = new Color(0.910f, 0.722f, 0.290f), GreyFill = new Color(0.408f, 0.424f, 0.408f);

	// one line of the panel
	private sealed class Row
	{
		public VegetaSoundKind Voice;
		public TextureRect Mute;
		public Label Name, Percent;
		public HSlider Slider;
		public StyleBoxFlat Fill;
	}

	// a name with a small slide switch
	private sealed class Switch
	{
		public Control Area;
		public StyleBoxFlat Groove;
		public TextureRect Knob;
	}

	private sealed class Ui
	{
		public NTopBar Bar;
		public Control Button, Panel;
		public TextureRect Icon;
		public Row Voices, Effects, Aura;         // Aura: null when this player is not Vegeta
		public Panel Tip, FadedTip;
		public Switch Quieter, Music, Faded;       // Quieter null: no Vegeta in the run; Faded and Scouter null: this player is not Vegeta
		public Panel Scouter, Tongue;
		public Label ScouterText, TongueText;
		public bool? Keys;   // a controller or the keyboard alone is in use: the button and the sliders can be stepped to
	}

	public static void Attach(NTopBar bar, IRunState run)
	{
		if (bar == null || !Wanted(run) || bar.GetNodeOrNull<Control>(PanelName) != null) { return; }
		Control map = bar.GetNodeOrNull<Control>("%Map");
		Container row = map == null ? null : map.GetParent() as Container;
		if (row == null) { GD.Print("[Vegeta] Sound button: the map button was not found; no sound button this run."); return; }
		Label look = bar.GetNodeOrNull<Label>("%TimerLabel");
		Font font = look == null ? bar.GetThemeDefaultFont() : look.GetThemeFont("font");

		Ui ui = new Ui { Bar = bar };
		BuildButton(ui, font);
		BuildPanel(ui, font, AnyVegeta(run), MeVegeta(run));
		row.AddChild(ui.Button);
		row.MoveChild(ui.Button, map.GetIndex());
		bar.AddChild(ui.Panel);
		Refresh(ui);
		Watch(ui);
		GD.Print("[Vegeta] Sound button: in the top bar (voices " + VegetaSoundVolume.Volume(VegetaSoundKind.Voices) + "%, heard " + VegetaSoundVolume.Heard(VegetaSoundKind.Voices)
			+ "; effects " + VegetaSoundVolume.Volume(VegetaSoundKind.Effects) + "%, heard " + VegetaSoundVolume.Heard(VegetaSoundKind.Effects) + ").");
	}

	private static bool Wanted(IRunState run)
	{
		if (run == null) { return false; }
		return AnyVegeta(run) || VegetaModConfig.CellForAllCharacters || (VegetaModConfig.ModElites && VegetaModConfig.ModElitesForAllCharacters) || OurFights(run);
	}

	private static bool OurFights(IRunState run)
	{
		RunState state = run as RunState;
		if (state == null || state.Acts == null) { return false; }
		foreach (ActModel act in state.Acts)
		{
			RoomSet rooms = act == null ? null : VegetaGameInternals.Get<RoomSet>(VegetaGameInternals.ActRooms, act);
			if (rooms == null || rooms.eliteEncounters == null) { continue; }
			foreach (EncounterModel fight in rooms.eliteEncounters) { if (fight != null && fight.GetType().Assembly == typeof(VegetaSoundButton).Assembly) { return true; } }
		}
		return false;
	}

	private static bool AnyVegeta(IRunState run)
	{
		foreach (Player p in run.Players)
		{
			if (p != null && p.Character is VegetaMod.VegetaCode.Characters.Vegeta) { return true; }
		}
		return false;
	}

	private static bool MeVegeta(IRunState run)
	{
		foreach (Player p in run.Players)
		{
			if (p != null && p.Character is VegetaMod.VegetaCode.Characters.Vegeta && LocalContext.IsMe(p)) { return true; }
		}
		return false;
	}

	// ---- building

	private static void BuildButton(Ui ui, Font font)
	{
		Control button = new Control
		{
			Name = ButtonName,
			CustomMinimumSize = new Vector2(104f, 80f),
			MouseFilter = Control.MouseFilterEnum.Stop,
			FocusMode = Control.FocusModeEnum.None
		};
		ui.Button = button;
		ui.Icon = Picture(new Vector2(53.5f, 30f), 64f);
		ui.Icon.Texture = s_scouter ??= FromText(VegetaSoundButtonArt.Scouter);
		button.AddChild(ui.Icon);
		Label name = Text(font, 16, "Vegeta Mod", HorizontalAlignment.Center);   // the mod's name: the same in every language
		name.Position = new Vector2(-8f, 52f);
		name.Size = new Vector2(120f, 24f);
		button.AddChild(name);
		TextureRect icon = ui.Icon;
		button.MouseEntered += () => { Grow(icon, 1.12f); Click("event:/sfx/ui/clicks/ui_hover"); };
		button.MouseExited += () => Grow(icon, 1f);
		button.FocusEntered += () => Grow(icon, 1.12f);
		button.FocusExited += () => Grow(icon, 1f);
		button.GuiInput += input =>
		{
			bool key = input.IsActionPressed("ui_select");
			if (!key && !LeftClick(input)) { return; }
			button.AcceptEvent();
			Open(ui, !ui.Panel.Visible, key);
		};
	}

	private static void BuildPanel(Ui ui, Font font, bool quieter, bool scouter)
	{
		float y = scouter ? 102f : 66f, high = y + (scouter ? 158f : 120f);
		Panel panel = new Panel { Name = PanelName, Visible = false, MouseFilter = Control.MouseFilterEnum.Stop, Size = new Vector2(PanelWide, high) };
		panel.AddThemeStyleboxOverride("panel", Cut(Stone, Edge, 5, 14));
		Panel line = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(6f, 6f), Size = new Vector2(PanelWide - 12f, high - 12f) };
		StyleBoxFlat thin = Cut(Stone, StoneLight, 2, 11);
		thin.DrawCenter = false;
		line.AddThemeStyleboxOverride("panel", thin);
		panel.AddChild(line);
		ui.Panel = panel;
		ui.Voices = BuildRow(ui, font, VegetaSoundKind.Voices, 30f);
		ui.Effects = BuildRow(ui, font, VegetaSoundKind.Effects, 30f + RowHigh);
		if (scouter) { ui.Aura = BuildRow(ui, font, VegetaSoundKind.Aura, 30f + 2f * RowHigh); }
		panel.AddChild(new ColorRect { Color = StoneLight, MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(18f, y + 27f), Size = new Vector2(PanelWide - 36f, 2f) });
		y += 50f;
		if (quieter) { ui.Quieter = BuildSwitch(ui, font, y, false, QuieterName, Own(QuieterWords), ui.Tip = BuildTip(ui, font, high, Own(QuieterTips)), () => VegetaModConfig.QuieterPrince = !VegetaModConfig.QuieterPrince); }
		ui.Music = BuildSwitch(ui, font, y, quieter, MusicName, Own(MusicWords), null, () => VegetaModConfig.BossMusic = !VegetaModConfig.BossMusic);
		if (scouter) { BuildScouter(ui, font, high, y += 38f); }
		ui.TongueText = BuildChoice(ui, font, y + 38f, TongueName, Own(TongueWords), 226f, 420f, step => VegetaModConfig.VoiceLanguage = VegetaVoiceLanguage.Turn(), out ui.Tongue);
	}

	private static void BuildScouter(Ui ui, Font font, float high, float y)
	{
		ui.ScouterText = BuildChoice(ui, font, y, ScouterName, Own(ScouterWords), 82f, 246f, step => VegetaModConfig.FormBar = Turn(VegetaModConfig.FormBar, step), out ui.Scouter);
		ui.Faded = BuildSwitch(ui, font, y, true, FadedName, Own(FadedWords), ui.FadedTip = BuildTip(ui, font, high, Own(FadedTips)), () => VegetaModConfig.FormBarFaded = !VegetaModConfig.FormBarFaded);
	}

	// a word too long for its room is set smaller
	private static int Fit(Font font, string word, int size, float room)
	{
		float wide = font == null ? 0f : font.GetStringSize(word, HorizontalAlignment.Left, -1f, size).X;
		return wide > room ? Mathf.FloorToInt(size * room / wide) : size;
	}

	// an on / off setting: its name and a slide switch, both to be clicked; <right>: the second of the two in its line
	private static Switch BuildSwitch(Ui ui, Font font, float y, bool right, string node, string word, Panel tip, Action turn)
	{
		const float high = 36f;
		float left = right ? 258f : 20f, end = right ? 420f : 246f, room = right ? 111f : 170f;      // size 20: the game's letters run wider than the drawn plan's, "Boss music" came out smaller than the rest
		Switch made = new Switch();
		Control area = new Control { Name = node, MouseFilter = Control.MouseFilterEnum.Stop, FocusMode = Control.FocusModeEnum.None, Position = new Vector2(left - 4f, y - high / 2f), Size = new Vector2(end - left + 8f, high) };
		made.Area = area;
		Label name = Text(font, Fit(font, word, 20, room), word, HorizontalAlignment.Left);
		name.Position = new Vector2(4f, 0f);
		name.Size = new Vector2(room, high);
		area.AddChild(name);
		Panel groove = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(end - left + 4f - 44f, high / 2f - 12f), Size = new Vector2(44f, 24f) };
		StyleBoxFlat box = new StyleBoxFlat { BgColor = Groove, BorderColor = Edge };
		box.SetBorderWidthAll(3);
		box.SetCornerRadiusAll(12);
		groove.AddThemeStyleboxOverride("panel", box);
		area.AddChild(groove);
		made.Groove = box;
		made.Knob = Picture(new Vector2(13f, 12f), 30f * 128f / 112f);      // 30 across: Picture is for the wider speaker drawings
		groove.AddChild(made.Knob);
		Action look = () => { box.BorderColor = area.HasFocus() ? Gold : Edge; if (tip != null) { tip.Visible = area.HasFocus(); } };
		area.MouseEntered += () => { box.BorderColor = Gold; if (tip != null) { tip.Visible = true; } Click("event:/sfx/ui/clicks/ui_hover"); };
		area.MouseExited += look;
		area.FocusEntered += look;
		area.FocusExited += look;
		area.GuiInput += input =>
		{
			if (!LeftClick(input) && !input.IsActionPressed("ui_select")) { return; }
			area.AcceptEvent();
			Click("event:/sfx/ui/clicks/ui_click");
			turn();
			Save();
			Refresh(ui);
		};
		ui.Panel.AddChild(area);
		return made;
	}

	private static void Save()
	{
		BaseLib.Config.ModConfigRegistry.Get<VegetaModConfig>()?.SaveDebounced(500);
	}

	// what a line does, dropped down under the panel while the line is pointed at
	private static Panel BuildTip(Ui ui, Font font, float top, string words)
	{
		const int size = 20;
		const float wide = PanelWide - 48f;
		TextServer.LineBreakFlag breaks = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive;
		float high = font == null ? 60f : font.GetMultilineStringSize(words, HorizontalAlignment.Left, wide, size, -1, breaks).Y;
		Label text = Text(font, size, words, HorizontalAlignment.Left);
		text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		text.AddThemeConstantOverride("line_spacing", 0);
		text.Position = new Vector2(24f, 12f);
		text.Size = new Vector2(wide, high);
		Panel tip = new Panel { Name = "VegetaQuieterTip", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(0f, top + 4f), Size = new Vector2(PanelWide, high + 24f) };
		tip.AddThemeStyleboxOverride("panel", Cut(Groove, Edge, 4, 12));
		tip.AddChild(text);
		ui.Panel.AddChild(tip);
		return tip;
	}

	// a setting with a choice: the left half of its plate goes one back, the right half one on
	private static Label BuildChoice(Ui ui, Font font, float y, string node, string word, float room, float end, Action<int> turn, out Panel made)
	{
		int size = Fit(font, word, 20, room);
		float wide = font == null ? room : Math.Min(room, font.GetStringSize(word, HorizontalAlignment.Left, -1f, size).X);
		Label name = Text(font, size, word, HorizontalAlignment.Left);
		name.Position = new Vector2(20f, y - 18f);
		name.Size = new Vector2(wide, 36f);
		ui.Panel.AddChild(name);

		float left = Mathf.Round(20f + wide + 8f), long0 = end - left;
		Panel plate = new Panel { Name = node, MouseFilter = Control.MouseFilterEnum.Stop, FocusMode = Control.FocusModeEnum.None, Position = new Vector2(left, y - 15f), Size = new Vector2(long0, 30f) };
		StyleBoxFlat box = Cut(Groove, Edge, 3, 8);
		plate.AddThemeStyleboxOverride("panel", box);
		Label text = Text(font, 19, "", HorizontalAlignment.Center);
		text.ClipText = true;      // or a long word widens the label for good before it is set smaller
		text.Position = new Vector2(14f, -2f);
		text.Size = new Vector2(long0 - 28f, 34f);
		plate.AddChild(text);
		plate.AddChild(new Polygon2D { Color = Gold, Antialiased = true, Polygon = new[] { new Vector2(8f, 15f), new Vector2(17f, 8.25f), new Vector2(17f, 21.75f) } });
		plate.AddChild(new Polygon2D { Color = Gold, Antialiased = true, Polygon = new[] { new Vector2(long0 - 8f, 15f), new Vector2(long0 - 17f, 8.25f), new Vector2(long0 - 17f, 21.75f) } });
		plate.MouseEntered += () => { box.BorderColor = Gold; Click("event:/sfx/ui/clicks/ui_hover"); };
		plate.MouseExited += () => { if (!plate.HasFocus()) { box.BorderColor = Edge; } };
		plate.FocusEntered += () => box.BorderColor = Gold;
		plate.FocusExited += () => box.BorderColor = Edge;
		plate.GuiInput += input =>
		{
			int step = 0;
			if (LeftClick(input)) { step = ((InputEventMouseButton)input).Position.X < plate.Size.X / 2f ? -1 : 1; }
			else if (input.IsActionPressed("ui_left")) { step = -1; }
			else if (input.IsActionPressed("ui_right") || input.IsActionPressed("ui_select")) { step = 1; }
			if (step == 0) { return; }
			plate.AcceptEvent();
			Click("event:/sfx/ui/clicks/ui_click");
			turn(step);
			Save();
			Refresh(ui);
		};
		ui.Panel.AddChild(plate);
		made = plate;
		return text;
	}

	internal static VegetaFormBarPlace Turn(VegetaFormBarPlace now, int step)
	{
		return (VegetaFormBarPlace)((((int)now + step) % 3 + 3) % 3);
	}

	private static Row BuildRow(Ui ui, Font font, VegetaSoundKind voice, float y)
	{
		Row row = new Row { Voice = voice };

		Control key = new Control { MouseFilter = Control.MouseFilterEnum.Stop, FocusMode = Control.FocusModeEnum.None, Position = new Vector2(12f, y - 18f), Size = new Vector2(42f, 36f) };
		row.Mute = Picture(new Vector2(20f, 18f), 38f);
		key.AddChild(row.Mute);
		TextureRect icon = row.Mute;
		key.MouseEntered += () => Grow(icon, 1.12f);
		key.MouseExited += () => Grow(icon, 1f);
		key.GuiInput += input => { if (LeftClick(input)) { key.AcceptEvent(); Mute(ui, voice); } };
		ui.Panel.AddChild(key);

		string word = Word(voice);
		row.Name = Text(font, Fit(font, word, 22, 82f), word, HorizontalAlignment.Left);
		row.Name.Position = new Vector2(58f, y - 18f);
		row.Name.Size = new Vector2(82f, 36f);
		ui.Panel.AddChild(row.Name);

		row.Percent = Text(font, 20, "", HorizontalAlignment.Right);
		row.Percent.Position = new Vector2(364f, y - 18f);
		row.Percent.Size = new Vector2(56f, 36f);
		ui.Panel.AddChild(row.Percent);

		HSlider slider = new HSlider
		{
			MinValue = 0, MaxValue = 100, Step = 5,
			Position = new Vector2(148f, y - 18f),
			Size = new Vector2(214f, 36f),
			FocusMode = Control.FocusModeEnum.None
		};
		row.Fill = Groove0(Gold);
		slider.AddThemeStyleboxOverride("slider", Groove0(Groove));
		slider.AddThemeStyleboxOverride("grabber_area", row.Fill);
		slider.AddThemeStyleboxOverride("grabber_area_highlight", row.Fill);
		slider.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		Texture2D lit = s_knobLit ??= Knob(VegetaSoundButtonArt.KnobLit);
		if (lit != null) { slider.AddThemeIconOverride("grabber_highlight", lit); }
		slider.ValueChanged += value => { VegetaSoundVolume.SetVolume(voice, (int)Math.Round(value)); Refresh(ui); };
		slider.GuiInput += input => { if (input.IsActionPressed("ui_select")) { slider.AcceptEvent(); Mute(ui, voice); } };
		row.Slider = slider;
		ui.Panel.AddChild(slider);
		return row;
	}

	private static TextureRect Picture(Vector2 middle, float wide)
	{
		Vector2 size = new Vector2(wide, wide * 112f / 128f);
		return new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Size = size,
			Position = middle - size / 2f,
			PivotOffset = size / 2f
		};
	}

	private static Label Text(Font font, int size, string text, HorizontalAlignment side)
	{
		Label label = new Label { Text = text, HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
		if (font != null) { label.AddThemeFontOverride("font", font); }
		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", Cream);
		label.AddThemeColorOverride("font_outline_color", Ink);
		label.AddThemeConstantOverride("outline_size", size > 20 ? 8 : 6);
		return label;
	}

	// a plate with cut corners, like the game's End Turn button
	private static StyleBoxFlat Cut(Color fill, Color border, int wide, int corner)
	{
		StyleBoxFlat box = new StyleBoxFlat { BgColor = fill, BorderColor = border, CornerDetail = 1 };
		box.SetBorderWidthAll(wide);
		box.SetCornerRadiusAll(corner);
		return box;
	}

	private static StyleBoxFlat Groove0(Color fill)
	{
		StyleBoxFlat box = new StyleBoxFlat { BgColor = fill, BorderColor = Edge };
		box.SetBorderWidthAll(3);
		box.SetCornerRadiusAll(8);
		box.ContentMarginTop = box.ContentMarginBottom = 8.5f;   // the groove's height is what its margins need
		return box;
	}

	// ---- pictures (made once)

	private static Texture2D s_scouter, s_both, s_muted, s_knob, s_knobLit, s_knobMuted, s_knobOn, s_knobOff;

	private static ImageTexture FromText(string png)
	{
		Image image = new Image();
		Error read = image.LoadPngFromBuffer(Convert.FromBase64String(png));
		if (read != Error.Ok) { GD.PrintErr("[Vegeta] Sound button: a picture could not be read (" + read + ")."); return null; }
		image.GenerateMipmaps();
		return ImageTexture.CreateFromImage(image);
	}

	private static Texture2D Knob(string png)
	{
		ImageTexture knob = FromText(png);
		knob?.SetSizeOverride(new Vector2I(32, 32));
		return knob;
	}

	private static Texture2D Speaker(bool heard)
	{
		return heard ? s_both ??= FromText(VegetaSoundButtonArt.Both) : s_muted ??= FromText(VegetaSoundButtonArt.Muted);
	}

	// ---- use

	private static void Mute(Ui ui, VegetaSoundKind voice)
	{
		Click("event:/sfx/ui/clicks/ui_click");
		VegetaSoundVolume.ToggleMute(voice);
		Refresh(ui);
	}

	private static void Open(Ui ui, bool open, bool byKey)
	{
		Click("event:/sfx/ui/clicks/ui_click");
		if (open) { Refresh(ui); Place(ui); }
		Show(ui, open);
		if (open && byKey) { ui.Voices.Slider.GrabFocus(); }
	}

	private static void Show(Ui ui, bool open)
	{
		Control now = ui.Panel.IsInsideTree() ? ui.Panel.GetViewport().GuiGetFocusOwner() : null;
		bool held = now != null && ui.Panel.IsAncestorOf(now);
		if (ui.Tip != null) { ui.Tip.Visible = false; }
		if (ui.FadedTip != null) { ui.FadedTip.Visible = false; }
		ui.Panel.Visible = open;
		if (!open && held && ui.Button.FocusMode == Control.FocusModeEnum.All) { ui.Button.GrabFocus(); }
	}

	// under the button, never past the right edge of the screen
	private static void Place(Ui ui)
	{
		float middle = ui.Button.GlobalPosition.X - ui.Bar.GlobalPosition.X + ui.Button.Size.X / 2f - 37f;
		float left = Mathf.Min(middle - PanelWide / 2f, ui.Bar.GetViewportRect().Size.X - PanelWide - 12f);
		ui.Panel.Position = new Vector2(Mathf.Round(left), PanelTop);
	}

	private static void Refresh(Ui ui)
	{
		Refresh(ui.Voices);
		Refresh(ui.Effects);
		if (ui.Aura != null) { Refresh(ui.Aura); }
		Refresh(ui.Quieter, VegetaModConfig.QuieterPrince);
		Refresh(ui.Music, VegetaModConfig.BossMusic);
		Refresh(ui.Faded, VegetaModConfig.FormBarFaded);
		ui.TongueText.Text = Own(VegetaVoiceLanguage.Japanese ? JapaneseWords : EnglishWords);
		if (ui.Scouter == null) { return; }
		VegetaFormBarPlace place = VegetaModConfig.FormBar;
		ui.ScouterText.Text = new LocString("settings_ui", "VEGETAMOD-FORM_BAR." + place).GetFormattedText();      // the words of the settings' drop-down
		ui.ScouterText.AddThemeFontSizeOverride("font_size", Fit(ui.ScouterText.GetThemeFont("font"), ui.ScouterText.Text, 19, ui.Scouter.Size.X - 38f));
		ui.ScouterText.AddThemeColorOverride("font_color", place == VegetaFormBarPlace.Hidden ? Grey : Cream);
	}

	private static void Refresh(Switch one, bool on)
	{
		if (one == null) { return; }
		one.Groove.BgColor = on ? Gold : Groove;
		one.Knob.Texture = on ? s_knobOn ??= FromText(VegetaSoundButtonArt.Knob) : s_knobOff ??= FromText(VegetaSoundButtonArt.KnobMuted);
		one.Knob.Position = new Vector2(on ? 31f : 13f, 12f) - one.Knob.Size / 2f;
	}

	private static void Refresh(Row row)
	{
		bool heard = VegetaSoundVolume.Heard(row.Voice);
		int percent = VegetaSoundVolume.Volume(row.Voice);
		row.Mute.Texture = Speaker(heard);
		row.Name.AddThemeColorOverride("font_color", heard ? Cream : Grey);
		row.Percent.AddThemeColorOverride("font_color", heard ? Cream : Grey);
		row.Percent.Text = percent + "%";
		row.Fill.BgColor = heard ? Gold : GreyFill;
		Texture2D knob = heard ? s_knob ??= Knob(VegetaSoundButtonArt.Knob) : s_knobMuted ??= Knob(VegetaSoundButtonArt.KnobMuted);
		if (knob != null && row.Slider.GetThemeIcon("grabber") != knob) { row.Slider.AddThemeIconOverride("grabber", knob); }
		row.Slider.SetValueNoSignal(percent);
	}

	// each frame while the top bar is there: the panel stays under its button and goes when the game slides the bar away, and the button can
	// be stepped to only while a controller (or the keyboard alone) is in use, so a mouse click on it never takes the hand's focus
	private static void Watch(Ui ui)
	{
		SceneTree tree = Engine.GetMainLoop() as SceneTree;
		if (tree == null) { return; }
		Window root = tree.Root;
		Window.WindowInputEventHandler outside = input =>
		{
			try { CloseOnUseOutside(ui, input); }
			catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSoundButton.CloseOnUseOutside"); }
		};
		root.WindowInput += outside;
		Action tick = null;
		tick = () =>
		{
			try
			{
				if (!GodotObject.IsInstanceValid(ui.Bar) || !GodotObject.IsInstanceValid(ui.Button) || !GodotObject.IsInstanceValid(ui.Panel) || ui.Bar.IsQueuedForDeletion())
				{
					tree.ProcessFrame -= tick;
					root.WindowInput -= outside;
					return;
				}
				if (!ui.Bar.IsInsideTree()) { return; }
				bool keys = NControllerManager.Instance != null && NControllerManager.Instance.InputType != InputType.MouseAndKeyboard;
				if (ui.Keys != keys)
				{
					ui.Keys = keys;
					Control.FocusModeEnum mode = keys ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
					ui.Button.FocusMode = ui.Voices.Slider.FocusMode = ui.Effects.Slider.FocusMode = mode;
					if (ui.Quieter != null) { ui.Quieter.Area.FocusMode = mode; }
					ui.Music.Area.FocusMode = mode;
					if (ui.Scouter != null) { ui.Scouter.FocusMode = mode; }
					ui.Tongue.FocusMode = mode;
					if (ui.Faded != null) { ui.Faded.Area.FocusMode = mode; }
					if (ui.Aura != null) { ui.Aura.Slider.FocusMode = mode; }
				}
				if (!ui.Panel.Visible) { return; }
				if (ui.Bar.Position.Y < -10f || (keys && SteppedAway(ui))) { Show(ui, false); }
				else { Place(ui); }
			}
			catch (Exception ex)
			{
				tree.ProcessFrame -= tick;
				root.WindowInput -= outside;
				VegetaLog.Caught(ex, "VegetaSoundButton.Watch");
			}
		};
		tree.ProcessFrame += tick;
	}

	// the window hands every input over here before the game uses it, and nothing is taken away from it: the panel is gone at once and the same
	// click still plays the card or presses the button it was meant for. The panel's own button is left alone, it closes the panel itself.
	private static void CloseOnUseOutside(Ui ui, InputEvent input)
	{
		if (!GodotObject.IsInstanceValid(ui.Panel) || !GodotObject.IsInstanceValid(ui.Button) || !ui.Panel.IsVisibleInTree()) { return; }
		InputEventMouseButton click = input as InputEventMouseButton;
		if (click != null)
		{
			if (!click.Pressed) { return; }
			Vector2 at = ui.Panel.GetViewport().GetFinalTransform().AffineInverse() * click.Position;
			if (!Over(ui.Panel, at) && !Over(ui.Button, at)) { Show(ui, false); }
			return;
		}
		InputEventKey key = input as InputEventKey;
		if (key == null || !key.Pressed || key.Echo || ui.Keys == true) { return; }   // with the keyboard alone the keys move inside the panel
		switch (key.Keycode)
		{
			case Key.Shift: case Key.Ctrl: case Key.Alt: case Key.Meta: case Key.Print: case Key.F12:   // held with others, or for a screenshot
			case Key.Volumeup: case Key.Volumedown: case Key.Volumemute:
				return;
		}
		Show(ui, false);
	}

	private static bool Over(Control item, Vector2 at)
	{
		return new Rect2(Vector2.Zero, item.Size).HasPoint(item.GetGlobalTransformWithCanvas().AffineInverse() * at);
	}

	// controller, or the keyboard alone: something that is neither in the panel nor its button has been stepped to
	private static bool SteppedAway(Ui ui)
	{
		Control now = ui.Panel.GetViewport().GuiGetFocusOwner();
		return now != null && now != ui.Button && !ui.Panel.IsAncestorOf(now);
	}

	// ---- controller: the button is the last item of the top bar; pressing it opens the panel on the Voices slider, left / right change a
	// volume, pressing a slider mutes it, up from Voices goes back to the button

	public static void JoinNavigation(NTopBar bar)
	{
		Control panel = bar.GetNodeOrNull<Control>(PanelName), map = bar.GetNodeOrNull<Control>("%Map");
		Control button = map == null || map.GetParent() == null ? null : map.GetParent().GetNodeOrNull<Control>(ButtonName);
		if (panel == null || button == null || !button.IsInsideTree()) { return; }
		Control first = bar.GetNodeOrNull<Control>("%TopBarPortraitTip");
		if (first == null || !first.IsVisibleInTree() || Next(first) == null) { first = bar.GetNodeOrNull<Control>("%TopBarHp"); }
		if (first == null) { return; }
		// along the items to the last one: it points back to the first (v0.115.0), to itself or to nothing (before)
		Control last = first;
		bool ring = false;
		for (int i = 0; i < 60; i++)
		{
			Control next = Next(last);
			if (next == null || next == last || next == button) { break; }
			if (next == first) { ring = true; break; }
			last = next;
		}
		NodePath self = button.GetPath();
		last.FocusNeighborRight = self;
		if (ring) { first.FocusNeighborLeft = self; }
		button.FocusNeighborLeft = last.GetPath();
		button.FocusNeighborRight = ring ? first.GetPath() : self;
		button.FocusNeighborTop = self;
		button.FocusNeighborBottom = last.FocusNeighborBottom;

		Control voices = null, effects = null, aura = null;
		foreach (Node child in panel.GetChildren())
		{
			if (child is HSlider s) { if (voices == null) { voices = s; } else if (effects == null) { effects = s; } else { aura = s; } }
		}
		if (voices == null || effects == null) { return; }
		voices.FocusNeighborTop = self;
		voices.FocusNeighborBottom = effects.GetPath();
		effects.FocusNeighborTop = voices.GetPath();
		Control above = effects;
		if (aura != null) { effects.FocusNeighborBottom = aura.GetPath(); aura.FocusNeighborTop = effects.GetPath(); above = aura; }
		// up and down go through all of them in reading order; on a switch left and right go to the other one in its line (on the scouter's plate they change it)
		foreach (string node in new[] { QuieterName, MusicName, ScouterName, FadedName, TongueName })
		{
			Control choice = panel.GetNodeOrNull<Control>(node);
			if (choice == null) { continue; }
			above.FocusNeighborBottom = choice.GetPath();
			choice.FocusNeighborTop = above.GetPath();
			choice.FocusNeighborLeft = choice.FocusNeighborRight = choice.GetPath();
			bool pair = node == MusicName && above.Name == QuieterName || node == FadedName;
			if (pair) { choice.FocusNeighborLeft = above.GetPath(); }
			if (pair && node == MusicName) { above.FocusNeighborRight = choice.GetPath(); }
			above = choice;
		}
		above.FocusNeighborBottom = above.GetPath();
	}

	private static Control Next(Control item)
	{
		NodePath right = item.FocusNeighborRight;
		return right == null || right.IsEmpty ? null : item.GetNodeOrNull<Control>(right);
	}

	// ---- small things

	private static bool LeftClick(InputEvent input)
	{
		return input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true };
	}

	private static void Grow(Control item, float to)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(item) || !item.IsInsideTree()) { return; }
			VegetaTweenSlot.Start(item, "scale").TweenProperty(item, "scale", new Vector2(to, to), 0.1);
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaSoundButton.Grow");
		}
	}

	private static void Click(string sound)
	{
		try { SfxCmd.Play(sound); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSoundButton.Click"); }
	}

	// the two words, in the languages the mod is translated to (in the code: no text table and no new picture pack needed)
	private static string Word(VegetaSoundKind kind)
	{
		if (kind == VegetaSoundKind.Aura) { return Own(AuraWords); }
		bool voice = kind == VegetaSoundKind.Voices;
		string language = LocManager.Instance == null ? "" : LocManager.Instance.Language;
		if (language == "spa" || language == "esp") { return voice ? "Voces" : "Efectos"; }
		if (language == "rus") { return voice ? "Голоса" : "Эффекты"; }
		if (language == "jpn") { return voice ? "ボイス" : "効果音"; }
		if (language == "zhs") { return voice ? "语音" : "音效"; }
		return voice ? "Voices" : "Effects";
	}

	// English, Spanish, Russian, Japanese, Chinese
	private static readonly string[] ScouterWords = { "Scouter", "Rastreador", "Скаутер", "スカウター", "探测器" }, QuieterWords = { "Quieter Prince", "Príncipe más callado", "Принц потише", "静かめの王子", "安静些的王子" };
	private static readonly string[] FadedWords = { "Faded", "Atenuado", "Блёклый", "半透明", "半透明" };      // the scouter see-through
	private static readonly string[] FadedTips =
	{
		"The scouter stays see-through until you point at it. On a controller, push the right stick up to show it, down to fold it and left or right to change the view.",
		"El rastreador se ve semitransparente hasta que lo señalas. Con mando: joystick derecho hacia arriba para mostrarlo, hacia abajo para plegarlo e izquierda o derecha para cambiar la vista.",
		"Скаутер полупрозрачен, пока вы не наведёте на него курсор. На геймпаде правый стик: вверх — показать, вниз — сложить, влево и вправо — сменить вид.",
		"カーソルを合わせるまでスカウターは半透明になる。コントローラーでは右スティックの上で表示、下で折りたたみ、左右で表示を切り替える。",
		"探测器保持半透明，直到你将光标移到上面。使用手柄时：右摇杆向上显示，向下折叠，向左或向右切换视图。"
	};
	private static readonly string[] QuieterTips =
	{
		"Reduces how often Vegeta says his voice lines. Named moves, transformations and special lines always play. Also skips the talk with Dodoria.",
		"Reduce la frecuencia con la que Vegeta dice sus frases. Los ataques con nombre, las transformaciones y las frases especiales suenan siempre. También omite la conversación con Dodoria.",
		"Вегета реже произносит свои реплики. Именные приёмы, превращения и особые реплики звучат всегда. Разговор с Додорией тоже пропускается.",
		"ベジータのボイスの頻度を減らす。必殺技、変身、特別なセリフは常に再生される。ドドリアとの会話も省略される。",
		"降低贝吉塔说台词的频率。招牌招式、变身和特殊台词始终会播放。同时跳过与多多利亚的对话。"
	};
	private static readonly string[] AuraWords = { "Aura", "Aura", "Аура", "オーラ", "气场" };
	private static readonly string[] TongueWords = { "Voice language", "Idioma de las voces", "Язык озвучки", "ボイスの言語", "语音语言" };
	private static readonly string[] EnglishWords = { "English", "Inglés", "Английский", "英語", "英语" }, JapaneseWords = { "Japanese", "Japonés", "Японский", "日本語", "日语" };
	private static readonly string[] MusicWords = { "Boss music", "Música de jefe", "Музыка боссов", "ボス曲", "首领音乐" };

	private static string Own(string[] words)
	{
		string language = LocManager.Instance == null ? "" : LocManager.Instance.Language;
		return words[language == "spa" || language == "esp" ? 1 : language == "rus" ? 2 : language == "jpn" ? 3 : language == "zhs" ? 4 : 0];
	}
}
