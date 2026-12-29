// VegetaGravitySelect: the Capsule Corp Gravity Training Room on Vegeta's character select screen.
// Vegeta's select background scene (Vegeta/Scenes/CharSelect/VegetaCharSelectBg.tscn) holds two pictures, "Room" and "Vegeta". While
// the game shows that scene, this:
// - shows, in a layer of its own on top of the screen ("VegetaGravityUi", the last child of the screen, as the Kakarot mod 8.2.0
//   does for its panel, so the buttons are on top and take clicks):
// - a rocker plate on the console right of the readout (up half raises, down half lowers; it clicks but stays put at the ends).
// - a dark box with what the level does (numbers from VegetaGravity, wording from the settings_ui text table),
// - red light: the room and Vegeta are tinted redder the higher the level.
// The level is the VegetaModConfig.GravityRoom setting (saved at once); a new run reads it (VegetaGravityNewRunPatch).
// Sounds: the arrows play gravity_raise / gravity_lower; above Normal the hum loops, louder and higher the higher the level (the
// page's own curve).
// The readout's place is given as fractions of the room painting, so the number stays on the machine at any screen shape.

using System;
using System.Collections.Generic;
using System.Reflection;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Gravity;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaGravitySelect
{
	private const string BgName = "VegetaCharSelectBg";
	private const string UiName = "VegetaGravityUi";
	private const string Table = "settings_ui";
	private const string Key = "VEGETAMOD-GRAVITY_ROOM.";

	// the readout screen on the room painting, as fractions of the painting's width and height (left, top, right, bottom)
	public static readonly float[] Readout = { 0.6139f, 0.2976f, 0.6790f, 0.3641f };

	// The level control: one rocker plate on the console, in the free strip between the readout's frame and the keypad.
	public static readonly float[] Rocker = { 0.68134f, 0.29464f, 0.69260f, 0.36806f };
	private static readonly float[] ArrowUp = { 0.68624f, 0.31357f }, ArrowDown = { 0.68770f, 0.34913f };
	private const float ArrowWide = 0.00595f;
	internal const string RockerPicture = "res://Vegeta/Images/Charui/gravity_rocker.png", ArrowPicture = "res://Vegeta/Images/Charui/gravity_arrow.png";

	// where Vegeta stands, in screen heights: his picture is this tall, starts this far below the top (so his boots end just above the
	// row of character buttons), and its middle is this far right of the middle of the screen (between the info panel and the readout)
	private const float FigureHeight = 0.77f, FigureTop = 0.06f, FigureRight = 0.02f;
	// Standing on the floor.
	// His boots ended level with the machine's purple base, above the red floor in front of it, which lay behind the character
	// buttons.
	// The ROOM moves up by RoomRaise of the screen height so that floor is under his boots (he keeps his picture and size; FigureTop
	// went 0.07 -> 0.06 to match the mock-up). The painting is drawn in two pieces: everything above FloorCut of its height as it
	// is, and the strip of floor below it stretched down to the bottom of the screen. A soft shadow lies under each boot.
	internal const float RoomRaise = 0.10f, FloorCut = 0.88f;   // also used by the Train screen (VegetaTrainScreen), which shows the same room each boot in his picture: from x, to x (of the width), sole (of the height)
	private static readonly float[] BootLeft = { 0.0964f, 0.2777f, 0.9850f }, BootRight = { 0.7094f, 0.8734f, 0.9748f };

	// sounds, under res://Vegeta/Audio/ (the samples are levelled to -1 dBFS, so these set how loud they play)
	private const string SoundFolder = "sfx/ui/";
	private const float ClickDb = -9f;
	private const float HumDb = -2f;

	private static Control s_screen;   // the character select screen, or the Blitz one

	public static void LobbyChanged(StartRunLobby lobby)
	{
		try
		{
			if (s_screen != null && GodotObject.IsInstanceValid(s_screen) && LobbyOf(s_screen) == lobby) { Attach(s_screen); }
			// co-op: the host picking or leaving Vegeta decides whether the lobby has a gravity level at all
			VegetaGravityCoop.Broadcast(lobby);
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravitySelect.LobbyChanged");
		}
	}

	/// <summary>Shows the current state again (a joined player's game calls it when the host's level arrives).</summary>
	public static void Redraw()
	{
		if (s_screen != null && GodotObject.IsInstanceValid(s_screen)) { Attach(s_screen); }
	}

	/// <summary>Stops the hum and the theme (a run is being set up: the select screen is on its way out).</summary>
	public static void Silence()
	{
		VegetaSelectMusic.RunStarts();
		try
		{
			if (s_screen == null || !GodotObject.IsInstanceValid(s_screen)) { return; }
			AudioStreamPlayer hum = s_screen.GetNodeOrNull<AudioStreamPlayer>(UiName + "/Hum");
			if (hum != null && hum.Playing) { hum.Stop(); }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravitySelect.Silence");
		}
	}

	private static StartRunLobby Lobby => s_screen != null && GodotObject.IsInstanceValid(s_screen) ? LobbyOf(s_screen) : null;

	private static StartRunLobby LobbyOf(Control screen)
	{
		NCharacterSelectScreen normal = screen as NCharacterSelectScreen;
		if (normal != null) { return normal.Lobby; }
		PropertyInfo lobby = screen == null ? null : AccessTools.Property(screen.GetType(), "Lobby");
		return lobby == null ? null : lobby.GetValue(screen) as StartRunLobby;
	}

	// who sees what on Vegeta's select screen: 0 = nothing, 1 = the level, read only (a joined co-op player: it is the host's to
	// set), 2 = the level with its arrows (singleplayer, or the co-op host)
	private static int Mode(StartRunLobby lobby)
	{
		if (lobby == null || !(lobby.LocalPlayer.character is VegetaMod.VegetaCode.Characters.Vegeta)) { return 0; }
		return lobby.NetService.Type == NetGameType.Client ? 1 : 2;
	}

	// the level on show: the saved setting in singleplayer and for the host, the host's level for a joined player
	private static int ShownRank(int mode)
	{
		return mode > 0 ? VegetaGravityCoop.LobbyRank(Lobby) : 0;
	}

	private const string RandomNote = "noteGuestRandom";

	private static string NoteKey(int mode)
	{
		StartRunLobby lobby = Lobby;
		if (lobby == null || lobby.NetService.Type == NetGameType.Singleplayer) { return "note"; }
		if (mode == 2) { return "noteHost"; }
		// the host is still on Random: the level shown is Normal, the note says what it becomes if they roll Vegeta
		return VegetaGravityCoop.UndecidedHostRank(lobby) > 0 && LocString.Exists(Table, Key + RandomNote) ? RandomNote : "noteGuest";
	}

	public static void Attach(Control screen)
	{
		try
		{
			s_screen = screen;
			AttachNow(screen, animate: false);
			// the game may put the new background in a frame later than this call: look once more then
			Callable.From(() => { try { if (GodotObject.IsInstanceValid(screen)) { AttachNow(screen, animate: false); } } catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGravitySelect.Attach (deferred)"); } }).CallDeferred();
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravitySelect.Attach");
		}
	}

	private static void AttachNow(Control screen, bool animate)
	{
		if (screen is MegaCrit.Sts2.Core.Nodes.Screens.CustomRun.NCustomRunScreen)
		{
			int who = Mode(LobbyOf(screen)), level = ShownRank(who);
			VegetaGravityCustomBox.Show(screen, who, level, who == 0 ? "" : RulesText(level, NoteKey(who), keys: false));
			return;
		}
		Control bg = FindBackground(screen);
		Control ui = screen.GetNodeOrNull<Control>(UiName);
		if (bg == null)
		{
			// another character's background is up: nothing of the gravity room shows or sounds
			if (ui != null) { ui.Visible = false; SetHum(ui, 0); VegetaSelectMusic.Show(ui, false); }
			screen.GetNodeOrNull<CanvasItem>(FigureName)?.Hide();
			return;
		}
		Figure(screen, bg);
		if (!bg.HasMeta("vegeta_gravity_seen"))
		{
			bg.SetMeta("vegeta_gravity_seen", true);
			bg.Resized += () => Relayout(screen);
		}
		ui ??= Build(screen);
		int mode = Mode(LobbyOf(screen));
		if (ui != null) { ui.Visible = mode > 0; }
		Refresh(screen, bg, ui, mode, animate);
	}

	// Vegeta's figure in front of the game's info box.
	private const string FigureName = "VegetaGravityFigure";
	private const float FigureLight = 0.4f;   // how much of the room's red light falls on Vegeta (1 = all of it, 0 = none)

	private static void Figure(Control screen, Control bg)
	{
		TextureRect inRoom = bg.GetNodeOrNull<TextureRect>("Vegeta");
		Control info = screen.GetNodeOrNull<Control>("InfoPanel");
		if (inRoom == null || inRoom.Texture == null || info == null) { return; }
		TextureRect figure = screen.GetNodeOrNull<TextureRect>(FigureName);
		if (figure == null)
		{
			figure = new TextureRect
			{
				Name = FigureName,
				MouseFilter = Control.MouseFilterEnum.Ignore,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
			};
			screen.AddChild(figure);
			screen.MoveChild(figure, info.GetIndex() + 1);
		}
		figure.Texture = inRoom.Texture;
		figure.Visible = true;
		inRoom.Visible = false;
	}

	private static void Relayout(Control screen)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(screen)) { return; }
			Control bg = FindBackground(screen);
			if (bg != null) { Layout(screen, bg, screen.GetNodeOrNull<Control>(UiName)); }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravitySelect.Layout");
		}
	}

	// Vegeta's background among the backgrounds on show. The game names the one it adds "<CHARACTER ID>_bg", so the name does not tell:
	// it is known by its scene file, or by holding the two pictures.
	private static Control FindBackground(Control screen)
	{
		Control holder = screen.GetNodeOrNull<Control>("AnimatedBg");
		if (holder == null) { return null; }
		Control found = null;
		foreach (Node child in holder.GetChildren())
		{
			if (child is Control c && !c.IsQueuedForDeletion() && IsGravityRoom(c)) { found = c; }   // the newest live one
		}
		return found;
	}

	private static bool IsGravityRoom(Control c)
	{
		string file = c.SceneFilePath;
		if (!string.IsNullOrEmpty(file) && file.Contains(BgName)) { return true; }
		return c.GetNodeOrNull<TextureRect>("Room") != null && c.GetNodeOrNull<TextureRect>("Vegeta") != null;
	}

	private static int Rank => VegetaGravity.Clamp((int)VegetaModConfig.GravityRoom);

	// ---- building the controls (once per select screen)
	private static Control Build(Control screen)
	{
		if (screen.HasMeta("vegeta_gravity_unavailable")) { return null; }
		Control ascension = screen.GetNodeOrNull<Control>("%AscensionPanel");
		RichTextLabel look = ascension?.GetNodeOrNull<RichTextLabel>("HBoxContainer/AscensionDescription/Description");
		Texture2D plate = ResourceLoader.Exists(RockerPicture) ? ResourceLoader.Load<Texture2D>(RockerPicture) : null;
		Texture2D arrow = ResourceLoader.Exists(ArrowPicture) ? ResourceLoader.Load<Texture2D>(ArrowPicture) : null;
		if (look == null || plate == null || arrow == null)
		{
			screen.SetMeta("vegeta_gravity_unavailable", true);
			GD.Print("[Vegeta] Gravity Room: the select screen's text style or the level control's pictures were not found; the picker is off.");
			return null;
		}
		Font normal = look.GetThemeFont("normal_font"), bold = look.GetThemeFont("bold_font");

		Control ui = new Control { Name = UiName, MouseFilter = Control.MouseFilterEnum.Ignore };
		ui.SetAnchorsPreset(Control.LayoutPreset.FullRect);

		Label readout = new Label
		{
			Name = "Readout",
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			ClipText = false
		};
		readout.AddThemeFontOverride("font", bold);
		readout.AddThemeColorOverride("font_color", Colors.White);
		ui.AddChild(readout);
		ui.AddChild(SignMark());

		// the rocker plate: painted like the console and lit by the room like it (Refresh); its two arrows are lit like the readout
		ui.AddChild(new TextureRect
		{
			Name = "Rocker",
			Texture = plate,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale
		});
		ui.AddChild(RockerHalf("Raise", arrow, 1));
		ui.AddChild(RockerHalf("Lower", arrow, -1));

		PanelContainer box = new PanelContainer { Name = "Rules", MouseFilter = Control.MouseFilterEnum.Ignore };
		StyleBoxFlat style = new StyleBoxFlat
		{
			BgColor = new Color(0.086f, 0.055f, 0.157f, 0.86f),
			BorderColor = new Color(0.24f, 0.17f, 0.38f, 1f)
		};
		style.SetBorderWidthAll(2);
		style.SetCornerRadiusAll(14);
		style.ContentMarginLeft = 22f; style.ContentMarginRight = 22f; style.ContentMarginTop = 14f; style.ContentMarginBottom = 16f;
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
		text.AddThemeFontOverride("normal_font", normal);
		text.AddThemeFontOverride("bold_font", bold);
		box.AddChild(text);
		ui.AddChild(box);

		// the hum: one looping player that lives and dies with the select screen
		AudioStreamPlayer hum = new AudioStreamPlayer { Name = "Hum", Bus = VegetaMod.VegetaCode.Helpers.VegetaSoundVolume.BusFor(null) };
		hum.Stream = HumLoop();
		if (hum.Stream != null) { GD.Print("[Vegeta] Gravity Room: hum sound loaded, " + hum.Stream.GetLength().ToString("0.00") + " s."); }
		else { GD.Print("[Vegeta] Gravity Room: the hum sound did NOT load (" + SoundFolder + "gravity_hum.wav)."); }
		ui.AddChild(hum);

		AddBox(ui, normal, "HumOff", "HumKey", T("humOff"), VegetaModConfig.GravityHumOff, off =>
		{
			VegetaModConfig.GravityHumOff = off;
			SetHum(ui, ui.Visible ? ShownRank(Mode(Lobby)) : 0);
		});
		AddBox(ui, normal, "MusicOff", "MusicKey", T("musicOff"), VegetaModConfig.SelectMusicOff, off =>
		{
			VegetaModConfig.SelectMusicOff = off;
			VegetaSelectMusic.Show(ui, ui.IsVisibleInTree() && Mode(Lobby) > 0);
		});

		screen.AddChild(ui);   // last child: on top of the screen's own panels
		// A window resized while this screen is up: the room behind is brought to the new size a moment after this screen is, so the
		// first layout places the number and the rocker by the room's old place.
		screen.Resized += () =>
		{
			Relayout(screen);
			SceneTree tree = screen.GetTree();
			if (tree != null) { tree.CreateTimer(0.1).Timeout += () => { if (GodotObject.IsInstanceValid(screen) && screen.IsInsideTree()) { Relayout(screen); } }; }
		};
		// Controller and keyboard: the rocker takes the mouse only, so up / down on the D-pad, the right stick or the arrow keys
		// step the level too, whenever the rocker is there to be used (Vegeta shown, and this player is the one who sets the level).
		SceneTree frames = screen.GetTree();
		if (frames != null)
		{
			Action tick = null;
			tick = () =>
			{
				try
				{
					if (!GodotObject.IsInstanceValid(screen) || !GodotObject.IsInstanceValid(ui) || !ui.IsInsideTree()) { frames.ProcessFrame -= tick; return; }
					UpdateBoxKey(ui, "HumOff", "HumKey", HumToggleAction);
					UpdateBoxKey(ui, "MusicOff", "MusicKey", MusicToggleAction);
					if (!ui.IsVisibleInTree()) { return; }
					// only while this screen is the one in front: with a pop-up ("Are you sure?", a disconnect box), a card or relic
					// close-up or the feedback form over it, its buttons belong to that and must not change anything behind it
					if (!MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext.ActiveScreenContext.Instance.IsCurrent((MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext.IScreenContext)screen)) { return; }
					// X / Square ticks "Disable hum"; also for a joined co-op player, who has the box but no rocker
					CheckBox humOff = ui.GetNodeOrNull<CheckBox>("HumOff");
					if (humOff != null && humOff.IsVisibleInTree() && Pressed(HumToggleAction)) { humOff.ButtonPressed = !humOff.ButtonPressed; }
					CheckBox musicOff = ui.GetNodeOrNull<CheckBox>("MusicOff");
					if (musicOff != null && musicOff.IsVisibleInTree() && ControllerInUse && Pressed(MusicToggleAction)) { musicOff.ButtonPressed = !musicOff.ButtonPressed; }
					Control rocker = ui.GetNodeOrNull<Control>("Rocker");
					if (rocker == null || !rocker.IsVisibleInTree()) { return; }
					int step = Pressed("ui_up") || Pressed("ui_alt_up") ? 1 : Pressed("ui_down") || Pressed("ui_alt_down") ? -1 : 0;
					if (step != 0) { Step(step); }
				}
				catch (Exception ex)
				{
					frames.ProcessFrame -= tick;
					VegetaLog.Caught(ex, "VegetaGravitySelect.Keys");
				}
			};
			frames.ProcessFrame += tick;
		}
		// the screen is hidden without being closed (another menu over it): no hum while it is out of sight
		screen.VisibilityChanged += () =>
		{
			try
			{
				if (!GodotObject.IsInstanceValid(screen) || !GodotObject.IsInstanceValid(ui)) { return; }
				if (screen.IsVisibleInTree()) { AttachNow(screen, animate: false); }
				else { SetHum(ui, 0); VegetaSelectMusic.Show(ui, false); }
			}
			catch (Exception ex)
			{
				VegetaLog.Caught(ex, "VegetaGravitySelect.VisibilityChanged");
			}
		};
		GD.Print("[Vegeta] Gravity Room: the picker is on the select screen.");
		return ui;
	}

	// a box at the top right of the screen, with the picture of the controller button that ticks it, shown left of it while a controller is
	// in use (UpdateBoxKey)
	private static void AddBox(Control ui, Font font, string name, string keyName, string text, bool ticked, Action<bool> set)
	{
		CheckBox box = new CheckBox { Name = name, Text = text, ButtonPressed = ticked, FocusMode = Control.FocusModeEnum.None };
		box.AddThemeFontOverride("font", font);
		box.AddThemeColorOverride("font_color", new Color(0.93f, 0.92f, 0.95f));
		box.AddThemeColorOverride("font_hover_color", Colors.White);
		box.AddThemeColorOverride("font_pressed_color", new Color(0.94f, 0.77f, 0.31f));
		box.AddThemeColorOverride("font_hover_pressed_color", new Color(0.94f, 0.77f, 0.31f));
		// a dark edge round the letters: the box sits on the room's pale wall
		box.AddThemeColorOverride("font_outline_color", new Color(0.10f, 0.06f, 0.16f));
		box.AddThemeConstantOverride("outline_size", 6);
		box.Toggled += off =>
		{
			try
			{
				if (GodotObject.IsInstanceValid(ui)) { set(off); }
				ModConfigRegistry.Get<VegetaModConfig>()?.Save();
			}
			catch (Exception ex)
			{
				VegetaLog.Caught(ex, "VegetaGravitySelect." + name);
			}
		};
		ui.AddChild(box);
		ui.AddChild(new TextureRect
		{
			Name = keyName,
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
		});
	}

	// One half of the rocker: the part that takes the click (a little larger than the half it covers, set in Layout) with its lit arrow
	// on it. The arrow grows a little under the mouse and dips when pressed, so it reads as something to press.
	internal static Control RockerHalf(string name, Texture2D arrow, int step)
	{
		Control key = new Control
		{
			Name = name,
			MouseFilter = Control.MouseFilterEnum.Stop,
			MouseDefaultCursorShape = Control.CursorShape.PointingHand,
			FocusMode = Control.FocusModeEnum.None
		};
		TextureRect picture = new TextureRect
		{
			Name = "Arrow",
			Texture = arrow,
			FlipV = step < 0,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale
		};
		key.AddChild(picture);
		key.MouseEntered += () => Pulse(picture, 1.18f, 0.08);
		key.MouseExited += () => Pulse(picture, 1f, 0.10);
		key.GuiInput += input =>
		{
			if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
			{
				Pulse(picture, 0.84f, 0.04, 1.18f, 0.12);
				Step(step);
			}
		};
		return key;
	}

	private const float SignLeft = 0.25f, SignRight = 0.945f, SignText = 0.76f;
	private static readonly Rect2 MarkBox = new Rect2(0.066f, 0.255f, 0.108f, 0.335f);   // of the readout's box
	private static ImageTexture s_mark;

	internal static TextureRect SignMark()
	{
		return new TextureRect
		{
			Name = "Mark",
			Texture = MarkPicture(),
			MouseFilter = Control.MouseFilterEnum.Ignore,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
		};
	}

	internal static void PlaceSign(Label readout, Control mark, float x, float y, float w, float h)
	{
		float room = (SignRight - SignLeft) * w;
		int size = Math.Max(10, (int)(h * SignText));
		Font font = readout.GetThemeFont("font");
		float wide = font == null ? 0f : font.GetStringSize(readout.Text, HorizontalAlignment.Left, -1f, size).X;
		if (wide > room) { size = Math.Max(8, (int)(size * room / wide)); }
		readout.HorizontalAlignment = HorizontalAlignment.Right;
		readout.AddThemeFontSizeOverride("font_size", size);   // before Size: a label never gets narrower than its text
		readout.Position = new Vector2(x + SignLeft * w, y);
		readout.Size = new Vector2(room, h);
		mark.Position = new Vector2(x + MarkBox.Position.X * w, y + MarkBox.Position.Y * h);
		mark.Size = new Vector2(MarkBox.Size.X * w, MarkBox.Size.Y * h);
	}

	// the triangle, drawn once: its left side leans like the sign's own edge
	private static ImageTexture MarkPicture()
	{
		if (s_mark != null && GodotObject.IsInstanceValid(s_mark)) { return s_mark; }
		const int wide = 96, tall = 130;
		Vector2[] p = { new Vector2(0.259f * wide, 1f), new Vector2(wide - 1f, 0.603f * tall), new Vector2(1f, tall - 1f) };   // clockwise on screen
		Image image = Image.CreateEmpty(wide, tall, false, Image.Format.Rgba8);
		for (int y = 0; y < tall; y++)
		{
			for (int x = 0; x < wide; x++)
			{
				Vector2 at = new Vector2(x + 0.5f, y + 0.5f);
				float inside = 99f;
				for (int i = 0; i < 3; i++)
				{
					Vector2 a = p[i], side = (p[(i + 1) % 3] - a).Normalized();
					inside = Math.Min(inside, side.Cross(at - a));   // > 0: on the inner side of this edge
				}
				image.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp(inside + 0.5f, 0f, 1f)));
			}
		}
		image.GenerateMipmaps();
		s_mark = ImageTexture.CreateFromImage(image);
		return s_mark;
	}

	private static void Pulse(Control item, float to, double seconds, float then = -1f, double thenSeconds = 0)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(item) || !item.IsInsideTree()) { return; }
			Tween tween = VegetaTweenSlot.Start(item, "scale");
			tween.TweenProperty(item, "scale", new Vector2(to, to), seconds);
			if (then > 0f) { tween.TweenProperty(item, "scale", new Vector2(then, then), thenSeconds); }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravitySelect.Pulse");
		}
	}

	internal static void Step(int step)
	{
		try
		{
			Control screen = s_screen;
			if (screen == null || !GodotObject.IsInstanceValid(screen)) { return; }
			if (Mode(LobbyOf(screen)) != 2) { return; }
			AudioStream click = VegetaBasics.LoadSound(SoundFolder + (step > 0 ? "gravity_raise.wav" : "gravity_lower.wav"));
			if (click != null) { VegetaBasics.PlayOnce(click, ClickDb); }
			int next = VegetaGravity.Clamp(Rank + step);
			if (next == Rank) { return; }
			VegetaModConfig.GravityRoom = (VegetaGravityLevel)next;
			ModConfigRegistry.Get<VegetaModConfig>()?.Save();
			VegetaGravityCoop.Broadcast(LobbyOf(screen));   // co-op host: every player's screen follows
			AttachNow(screen, animate: true);
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravitySelect.Step");
		}
	}

	// ---- showing the current level (ui is null when the controls could not be built: the pictures are still placed and lit)
	private static void Refresh(Control screen, Control bg, Control ui, int mode, bool animate)
	{
		int rank = ShownRank(mode);
		if (ui != null && mode > 0)
		{
			ui.GetNode<Label>("Readout").Text = VegetaGravity.Multiplier(rank) + "G";
			// the rocker shows for whoever sets the level; both arrows stay fully lit at the ends too
			ui.GetNode<Control>("Rocker").Visible = ui.GetNode<Control>("Lower").Visible = ui.GetNode<Control>("Raise").Visible = mode == 2;
			ui.GetNode<RichTextLabel>("Rules/Text").Text = RulesText(rank, NoteKey(mode), keys: mode == 2);
		}
		Layout(screen, bg, ui);
		if (ui != null)
		{
			SetHum(ui, screen.IsVisibleInTree() ? rank : 0);
			VegetaSelectMusic.Show(ui, screen.IsVisibleInTree() && mode > 0);
		}
		// The room takes the full red light.
		Color roomLight = RedLight(rank), figureLight = Colors.White.Lerp(roomLight, FigureLight);
		CanvasItem roomItem = bg.GetNodeOrNull<CanvasItem>("Room"), floorItem = bg.GetNodeOrNull<CanvasItem>("Floor");
		CanvasItem rockerItem = ui?.GetNodeOrNull<CanvasItem>("Rocker");   // part of the machine: it takes the room's light (its arrows do not)
		foreach (CanvasItem item in new[] { roomItem, floorItem, rockerItem, bg.GetNodeOrNull<CanvasItem>("Vegeta"), screen.GetNodeOrNull<CanvasItem>(FigureName) })
		{
			if (item == null) { continue; }
			Color light = item == roomItem || item == floorItem || item == rockerItem ? roomLight : figureLight;
			if (animate) { VegetaTweenSlot.Start(item, "modulate").TweenProperty(item, "modulate", light, 0.25); }
			else { item.Modulate = light; }
		}
	}

	// the hum plays above Normal unless the box is ticked; level 1-15 sets how loud and how high (the sound page's curve: rate 0.9 + 0.03
	// per rank; loudness: see the line that sets it below; the full level sits at HumDb)
	private static void SetHum(Control ui, int rank)
	{
		AudioStreamPlayer hum = ui.GetNodeOrNull<AudioStreamPlayer>("Hum");
		if (hum == null || hum.Stream == null) { return; }
		if (rank <= 0 || VegetaModConfig.GravityHumOff)
		{
			if (hum.Playing) { hum.Stop(); }
			if (s_humWanted) { GD.Print("[Vegeta] Gravity Room: hum off (rank " + rank + ", box ticked " + VegetaModConfig.GravityHumOff + ")."); }
			s_humWanted = false;
			return;
		}
		hum.PitchScale = HumPitch(rank);
		// Loudness: 10x starts where 100x used to be (0.77 of the full level) and every level adds a quarter of a decibel, so 100x
		// is as loud as 1000x used to be and 1000x ends 3.5 dB above 10x.
		hum.VolumeDb = HumVolumeDb(rank);
		if (!hum.Playing)
		{
			int bus = AudioServer.GetBusIndex(hum.Bus);
			GD.Print("[Vegeta] Gravity Room: hum starts at rank " + rank + " (" + hum.VolumeDb.ToString("0.0") + " dB, rate " + hum.PitchScale.ToString("0.00")
				+ "; in tree " + hum.IsInsideTree() + "; bus " + hum.Bus + " #" + bus + (bus >= 0 ? " at " + AudioServer.GetBusVolumeDb(bus).ToString("0.0") + " dB, muted " + AudioServer.IsBusMute(bus) : "")
				+ (s_humWanted ? "; IT HAD STOPPED BY ITSELF" : "") + ").");
			hum.Play();
		}
		s_humWanted = true;
	}

	private static bool s_humWanted;

	// the hum's rate, loudness and looping sound for a level; the Train screen plays the same hum at the run's level
	internal static float HumPitch(int rank) { return 0.9f + 0.03f * rank; }

	internal static float HumVolumeDb(int rank) { return HumDb + Mathf.LinearToDb(0.77f) + 0.25f * (rank - 1); }

	internal static AudioStream HumLoop()
	{
		AudioStream sound = VegetaBasics.LoadSound(SoundFolder + "gravity_hum.wav");
		if (sound is AudioStreamOggVorbis ogg)
		{
			AudioStreamOggVorbis round = (AudioStreamOggVorbis)ogg.Duplicate();
			round.Loop = true;
			return round;
		}
		if (!(sound is AudioStreamWav loop)) { return null; }
		AudioStreamWav looped = (AudioStreamWav)loop.Duplicate();
		looped.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
		looped.LoopBegin = 0;
		looped.LoopEnd = (int)Math.Round(looped.GetLength() * looped.MixRate);
		return looped;
	}

	// <summary>The gravity room's red light for a rank, as a tint.
	public static Color RedLight(int rank)
	{
		float t = rank <= 10 ? 0.0494f * rank : 0.494f + 0.1012f * (rank - 10);
		return new Color(1f + (0.74f - 1f) * t, 1f + (0.13f - 1f) * t, 1f + (0.15f - 1f) * t);
	}

	internal static string T(string key)
	{
		return new LocString(Table, Key + key).GetFormattedText();
	}

	private static string T(string key, string name, int value)
	{
		LocString text = new LocString(Table, Key + key);
		text.Add(name, (decimal)value);
		return text.GetFormattedText();
	}

	// noteKey: "note" in singleplayer, "noteHost" for the co-op host, "noteGuest" for a joined player (who cannot change the level)
	/// <summary>An input action of the game was pressed in this frame (false for a name this game version does not have).</summary>
	internal static bool Pressed(string action)
	{
		return InputMap.HasAction(action) && Input.IsActionJustPressed(action);
	}

	// the game's action for the controller's X / Square button; nothing on the character select screen uses it
	private const string HumToggleAction = "mega_top_panel";

	// the same for "Disable music": the button that opens the draw pile in a fight, free on this screen.
	private const string MusicToggleAction = "mega_view_draw_pile";

	private static bool ControllerInUse => NControllerManager.Instance != null && NControllerManager.Instance.InputType == InputType.Controller;

	// the button picture left of a box: only while a controller is in use, in the picture set of the controller in use
	private static void UpdateBoxKey(Control ui, string boxName, string keyName, string action)
	{
		TextureRect key = ui.GetNodeOrNull<TextureRect>(keyName);
		CheckBox box = ui.GetNodeOrNull<CheckBox>(boxName);
		if (key == null || box == null) { return; }
		Texture2D picture = ControllerInUse && NInputManager.Instance != null ? NInputManager.Instance.GetHotkeyIcon(action) : null;
		if (picture != null && key.Texture != picture) { key.Texture = picture; }
		bool show = picture != null && box.Visible;
		if (key.Visible != show) { key.Visible = show; }
		if (show)
		{
			float side = box.Size.Y;
			key.Size = new Vector2(side, side);
			key.Position = new Vector2(box.Position.X - side - side * 0.25f, box.Position.Y);
		}
	}

	private static string RulesText(int rank, string noteKey, bool keys)
	{
		string level = rank == 0 ? T("normalName") : VegetaGravity.Multiplier(rank) + "x";
		List<string> lines = new List<string> { "[gold][b]" + T("title") + "[/b][/gold]  ·  [b]" + level + "[/b]" };
		if (rank == 0) { lines.Add(T("normal")); }
		else { lines.AddRange(RuleLines(rank)); }
		if (rank > 0 || noteKey != "note") { lines.Add("[color=#948c78]" + (noteKey == RandomNote ? T(noteKey, "Gravity", VegetaGravity.Multiplier(VegetaGravityCoop.UndecidedHostRank(Lobby))) : T(noteKey)) + "[/color]"); }
		// for whoever sets the level: how to change it without the mouse (the rocker itself needs no words)
		if (keys && LocString.Exists(Table, Key + "keys")) { lines.Add("[color=#948c78]" + T("keys") + "[/color]"); }
		// the box is a plain text box, which does not know the game's own [gold] tag: the tag becomes the plain colour tag here.
		return string.Join("\n", lines).Replace("[gold]", "[color=#efc851]").Replace("[/gold]", "[/color]");
	}

	public static HoverTip ScouterTip(int rank)
	{
		LocString title = new LocString(Table, Key + "scouterTitle");
		title.Add("Gravity", (decimal)VegetaGravity.Multiplier(rank));
		return new HoverTip(title, string.Join("\n", RuleLines(rank)), (Texture2D)null);
	}

	/// <summary>What a gravity level above Normal does, one line each (numbers from VegetaGravity, wording from the text table).</summary>
	public static List<string> RuleLines(int rank)
	{
		List<string> lines = new List<string>();
		LocString enemy = new LocString(Table, Key + "enemy");
		enemy.Add("Hp", (decimal)VegetaGravity.EnemyHpPercent(rank));
		enemy.Add("Damage", (decimal)VegetaGravity.EnemyDamagePercent(rank));
		lines.Add(enemy.GetFormattedText());
		int str = VegetaGravity.StrengthLoss(rank), dex = VegetaGravity.DexterityLoss(rank);
		if (str > 0 && dex > 0)
		{
			LocString both = new LocString(Table, Key + "strengthDexterity");
			both.Add("Strength", (decimal)str);
			both.Add("Dexterity", (decimal)dex);
			lines.Add(both.GetFormattedText());
		}
		else if (str > 0) { lines.Add(T("strength", "Strength", str)); }
		if (VegetaGravity.AlwaysVulnerable(rank)) { lines.Add(T("weakVulnerable")); }
		else if (VegetaGravity.AlwaysWeak(rank)) { lines.Add(T("weak")); }
		lines.Add(T("gold", "Gold", VegetaGravity.GoldPercent(rank)));
		if (VegetaGravity.Train(rank)) { lines.Add(T("train")); }
		if (VegetaGravity.MaxHpPerWin(rank)) { lines.Add(T("maxHp")); }
		if (VegetaGravity.StartingKi(rank) > 0) { lines.Add(T("ki", "Ki", VegetaGravity.StartingKi(rank))); }
		if (VegetaGravity.Meditate(rank)) { lines.Add(T("meditate")); }
		if (VegetaGravity.HealAfterFight(rank)) { lines.Add(T("highClass")); }
		if (VegetaGravity.SurviveKillingBlow(rank)) { lines.Add(T("strongest")); }
		return lines;
	}

	// ---- placing everything for the visible screen
	// All places are worked out on the select screen itself (its own size is the visible screen). The two pictures live in the game's
	// background holder, which is larger than a wide screen, so their places are carried over into the background's own measure.
	private static void Layout(Control screen, Control bg, Control ui)
	{
		TextureRect room = bg.GetNodeOrNull<TextureRect>("Room"), vegeta = bg.GetNodeOrNull<TextureRect>("Vegeta");
		TextureRect front = screen.GetNodeOrNull<TextureRect>(FigureName);
		bool inFront = front != null && front.Visible;   // the screen's own figure, in front of the info box (see Figure)
		if (inFront) { vegeta = front; }
		if (room == null || room.Texture == null) { return; }
		Texture2D painting = room.Texture is AtlasTexture upper ? upper.Atlas : room.Texture;   // the whole painting (the Room node shows its upper piece)
		if (painting == null) { return; }
		Vector2 size = screen.Size, picture = painting.GetSize();
		if (size.X < 1f || size.Y < 1f || picture.X < 1f || picture.Y < 1f) { return; }
		float width = size.X, height = size.Y, middle = width / 2f;

		// the room: sized to fill the screen and a little more on every side, keeping its shape, then raised so the floor in front
		// of the machine is under Vegeta's boots (see RoomRaise)
		float bleed = height * 0.02f;
		Rect2 roomPlace = new Rect2(-bleed, -bleed, width + 2f * bleed, height + 2f * bleed);
		float scale = Math.Max(roomPlace.Size.X / picture.X, roomPlace.Size.Y / picture.Y);
		Vector2 origin = roomPlace.GetCenter() - picture * scale / 2f;
		origin.Y -= RoomRaise * height;
		float cut = (float)Math.Round(FloorCut * picture.Y), seam = origin.Y + cut * scale;
		TextureRect floor = RoomPieces(bg, room, painting, cut);
		Put(screen, bg, floor, new Rect2(origin.X, seam, picture.X * scale, Math.Max((picture.Y - cut) * scale, height + bleed - seam)));
		Put(screen, bg, room, new Rect2(origin.X, origin.Y, picture.X * scale, (cut + 2f) * scale));

		// the machine's readout on the screen
		float x0 = origin.X + Readout[0] * picture.X * scale, y0 = origin.Y + Readout[1] * picture.Y * scale;
		float x1 = origin.X + Readout[2] * picture.X * scale, y1 = origin.Y + Readout[3] * picture.Y * scale;
		float w = x1 - x0, h = y1 - y0;
		// The size of the "lower" arrow that stood left of the readout until the rocker replaced it.
		float arrow = Math.Max(36f, h * 0.9f), gap = h * 0.12f;

		// The Ascension panel and its arrows sit in the middle of the bottom row, out to about 0.34 of the height each side. A screen is
		// "narrow" (16:9 and below) when the rules box at its usual place would reach into that: see the rules box further down.
		float boxRight = width - 0.18f * height;
		float boxWidth = Math.Max(0.36f * height, Math.Min(0.653f * height, boxRight - (middle + 0.21f * height)));
		bool narrow = boxRight - boxWidth < middle + 0.34f * height;

		// Vegeta: his whole figure, head to boots.
		if (vegeta != null && vegeta.Texture != null)
		{
			Vector2 figure = vegeta.Texture.GetSize();
			if (figure.X >= 1f && figure.Y >= 1f)
			{
				float tall = FigureHeight * height, wide = tall * figure.X / figure.Y;
				float left = middle + FigureRight * height - wide / 2f;
				float over = left + wide - (x0 - gap - arrow - 0.012f * height);
				if (narrow && over > 0f) { left -= Math.Min(over, 0.08f * height); }
				vegeta.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
				Rect2 place = new Rect2(left, FigureTop * height, wide, tall);
				if (inFront)
				{
					vegeta.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
					vegeta.Position = place.Position;
					vegeta.Size = place.Size;
				}
				else { Put(screen, bg, vegeta, place); }
				GroundShadows(screen, bg, room, place, height);
			}
		}
		if (ui == null) { return; }

		// the number on the readout
		Label readout = ui.GetNode<Label>("Readout");
		PlaceSign(readout, ui.GetNode<Control>("Mark"), x0, y0, w, h);

		// the rocker plate on the console beside the readout, and the two halves that take the clicks. Each half reaches a little past
		// the plate (4 px at 1440 high) so it is easy to hit; only the plate and the arrows are seen.
		float rx0 = origin.X + Rocker[0] * picture.X * scale, ry0 = origin.Y + Rocker[1] * picture.Y * scale;
		float rx1 = origin.X + Rocker[2] * picture.X * scale, ry1 = origin.Y + Rocker[3] * picture.Y * scale;
		Control rocker = ui.GetNode<Control>("Rocker");
		rocker.Position = new Vector2(rx0, ry0);
		rocker.Size = new Vector2(rx1 - rx0, ry1 - ry0);
		float reach = 4f * height / 1440f, half = (ry1 - ry0) / 2f;
		float arrowWide = ArrowWide * picture.X * scale;
		foreach (bool up in new[] { true, false })
		{
			Control key = ui.GetNode<Control>(up ? "Raise" : "Lower");
			key.Position = new Vector2(rx0 - reach, up ? ry0 - reach : ry0 + half);
			key.Size = new Vector2(rx1 - rx0 + 2f * reach, half + reach);
			TextureRect picked = key.GetNode<TextureRect>("Arrow");
			float[] at = up ? ArrowUp : ArrowDown;
			Vector2 arrowSize = new Vector2(arrowWide, picked.Texture == null ? arrowWide : arrowWide * picked.Texture.GetHeight() / picked.Texture.GetWidth());
			Vector2 centre = new Vector2(origin.X + at[0] * picture.X * scale, origin.Y + at[1] * picture.Y * scale);
			picked.Size = arrowSize;
			picked.Position = centre - arrowSize / 2f - key.Position;
			picked.PivotOffset = arrowSize / 2f;
		}

		// rules box: right side of the screen, clear of Vegeta's legs on the left and of the Embark button on the right, growing upward
		// from just above the row of character buttons
		PanelContainer box = ui.GetNode<PanelContainer>("Rules");
		RichTextLabel text = box.GetNode<RichTextLabel>("Text");
		float unit = height / 1440f;
		int fontSize = Math.Max(12, (int)(30f * unit));
		float boxBottom = height * 0.825f;
		// On a wide screen the box is clear of the Ascension panel.
		float boxTopLimit = 0f;
		if (narrow)
		{
			float boxLeft = middle + 0.21f * height;
			boxRight = width - 0.03f * height;
			boxWidth = Math.Max(0.36f * height, boxRight - boxLeft);
			boxBottom = height * 0.665f;
			boxTopLimit = y1 + 0.012f * height;
		}
		Vector2 boxSize;
		while (true)
		{
			text.AddThemeFontSizeOverride("normal_font_size", fontSize);
			text.AddThemeFontSizeOverride("bold_font_size", fontSize);
			text.CustomMinimumSize = new Vector2(boxWidth - 44f, 0f);
			text.Size = new Vector2(boxWidth - 44f, 0f);   // the wrap width now, not a frame later: the height read below depends on it
			box.ResetSize();
			boxSize = box.GetCombinedMinimumSize();
			if (!narrow || fontSize <= 11 || boxBottom - boxSize.Y >= boxTopLimit) { break; }
			fontSize--;
		}
		box.Size = new Vector2(boxWidth, boxSize.Y);
		box.Position = new Vector2(boxRight - boxWidth, boxBottom - boxSize.Y);

		// "Disable hum" and, under it, "Disable music": top right of the screen, under the game's version text, their ticks in one line
		CheckBox humOff = ui.GetNode<CheckBox>("HumOff"), musicOff = ui.GetNode<CheckBox>("MusicOff");
		foreach (CheckBox tick in new[] { humOff, musicOff })
		{
			tick.AddThemeFontSizeOverride("font_size", Math.Max(12, (int)(28f * unit)));
			tick.ResetSize();
		}
		Vector2 hum = humOff.GetCombinedMinimumSize(), music = musicOff.GetCombinedMinimumSize();
		humOff.Position = new Vector2(width - Math.Max(hum.X, music.X) - 60f * unit, 110f * unit);
		musicOff.Position = humOff.Position + new Vector2(0f, hum.Y);
	}

	// The painting as two pieces of the same picture: the Room node shows everything above the cut (two rows more, so no gap can show at
	// the join), a "Floor" node under it shows the strip below the cut. Made once per background; the picture file is not changed.
	private static TextureRect RoomPieces(Control bg, TextureRect room, Texture2D painting, float cut)
	{
		if (room.Texture is not AtlasTexture)
		{
			room.Texture = new AtlasTexture { Atlas = painting, Region = new Rect2(0f, 0f, painting.GetWidth(), cut + 2f), FilterClip = true };
		}
		room.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		room.StretchMode = TextureRect.StretchModeEnum.Scale;
		TextureRect floor = bg.GetNodeOrNull<TextureRect>("Floor");
		if (floor == null)
		{
			floor = new TextureRect
			{
				Name = "Floor",
				MouseFilter = Control.MouseFilterEnum.Ignore,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.Scale,
				Texture = new AtlasTexture { Atlas = painting, Region = new Rect2(0f, cut, painting.GetWidth(), painting.GetHeight() - cut), FilterClip = true }
			};
			bg.AddChild(floor);
			bg.MoveChild(floor, room.GetIndex());   // drawn before the upper piece
		}
		return floor;
	}

	// A soft dark patch on the floor under each boot: drawn over the room and under Vegeta, never on his picture.
	private static void GroundShadows(Control screen, Control bg, TextureRect room, Rect2 figure, float height)
	{
		int n = 0;
		foreach (float[] boot in new[] { BootLeft, BootRight })
		{
			string name = n++ == 0 ? "ShadowLeft" : "ShadowRight";
			TextureRect shadow = bg.GetNodeOrNull<TextureRect>(name);
			if (shadow == null)
			{
				Gradient fade = new Gradient
				{
					Offsets = new[] { 0f, 0.35f, 0.7f, 1f },
					Colors = new[] { new Color(0.047f, 0.02f, 0.07f, 0.80f), new Color(0.047f, 0.02f, 0.07f, 0.60f), new Color(0.047f, 0.02f, 0.07f, 0.20f), new Color(0.047f, 0.02f, 0.07f, 0f) }
				};
				shadow = new TextureRect
				{
					Name = name,
					MouseFilter = Control.MouseFilterEnum.Ignore,
					ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
					StretchMode = TextureRect.StretchModeEnum.Scale,
					Texture = new GradientTexture2D { Gradient = fade, Width = 128, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f) }
				};
				bg.AddChild(shadow);
				bg.MoveChild(shadow, room.GetIndex() + 1);   // over the room, under the figure inside the background
			}
			float sole = figure.Position.Y + boot[2] * figure.Size.Y;
			float from = figure.Position.X + (boot[0] - 0.06f) * figure.Size.X, to = figure.Position.X + (boot[1] + 0.08f) * figure.Size.X;
			Put(screen, bg, shadow, new Rect2(from, sole - 0.030f * height, to - from, 0.066f * height));
		}
	}

	// gives a picture of the background the place worked out on the screen
	private static void Put(Control screen, Control bg, Control node, Rect2 place)
	{
		Transform2D toBg = bg.GetGlobalTransform().AffineInverse() * screen.GetGlobalTransform();
		Vector2 from = toBg * place.Position, to = toBg * place.End;
		node.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
		node.Position = from;
		node.Size = to - from;
	}
}
