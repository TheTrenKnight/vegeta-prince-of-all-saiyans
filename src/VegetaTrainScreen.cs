// VegetaTrainScreen: what the rest site action "Train" opens.
// What it shows, over the whole rest site:
// - the gravity room, the same painting, fit and red light as on the level screen (VegetaGravitySelect), with the run's gravity on
//   the machine's readout, and the room's hum at that level (not when the "Disable hum" box is ticked);
// - two picture tiles built like the rest site's own, Gravity Strength on the left and Gravity Dexterity on the right, each with its
//   name under it; the one under the mouse grows, gets a gold frame, and its line shows at the bottom.
// - Back, bottom left: closes the screen without using the rest site's action.
// Controller and keyboard: the two tiles and Back take focus the way the rest site's own buttons do.
// Only the player who clicked Train sees the screen; the answer travels to the other games as before (VegetaTrainRestSiteOption).
// Pictures: res://Vegeta/Images/RestSite/train_pushup_0..3.png, train_tile_strength.png, train_tile_dexterity.png.
// Words: settings_ui, VEGETAMOD-GRAVITY_ROOM.train*; the two names are the powers' own titles (powers table).

using System;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Gravity;

public static class VegetaTrainScreen
{
	private const string Table = "settings_ui", Key = "VEGETAMOD-GRAVITY_ROOM.";
	private const string Folder = "res://Vegeta/Images/RestSite/";
	private const string Painting = "res://Vegeta/Images/Charui/gravity_room_bg.png";
	private const int FrameCount = 4;
	private const float Grain = 0.875f;        // screen pixels per picture pixel at 1440p (the pictures are 864x708)
	private const float FigureLight = 0.4f;    // how much of the room's red light falls on him, as on the level screen
	private const string SoundStrength = "sfx/ui/train_strength.wav", SoundDexterity = "voice/gogeta_instant_transmission.wav";
	private const float SoundStrengthDb = -8f, SoundDexterityDb = -6f;

	// Back, in the style of the game's own back button: a dark red ribbon with an orange rim and clean edges, the word written on it
	// by the game in each language.
	private const string BackPicture = Folder + "train_back.png";
	private static readonly float[] BackWord = { 0.0f, 0.86f };
	private const bool BackOnRight = false;     // the ribbon comes in from the right edge of the screen instead of the left
	private const float BackInset = 0f;         // how far the ribbon stands in from that edge, in 1440p pixels

	private static string T(string key)
	{
		return new LocString(Table, Key + key).GetFormattedText();
	}

	private static string PowerName(string id)
	{
		return new LocString("powers", id + ".title").GetFormattedText();
	}

	private static string Frame(int i) { return Folder + "train_pushup_" + i + ".png"; }

	/// <summary>All of the screen's pictures are in the pack (otherwise the old question box is used).</summary>
	public static bool Ready()
	{
		for (int i = 0; i < FrameCount; i++)
		{
			if (!ResourceLoader.Exists(Frame(i))) { return false; }
		}
		return ResourceLoader.Exists(Painting) && ResourceLoader.Exists(Folder + "train_tile_strength.png") && ResourceLoader.Exists(Folder + "train_tile_dexterity.png")
			&& NRestSiteRoom.Instance != null && GodotObject.IsInstanceValid(NRestSiteRoom.Instance);
	}

	/// <summary>Opens the screen. Answers 0 (Gravity Strength), 1 (Gravity Dexterity) or nothing (Back, or the rest site went away).</summary>
	public static Task<int?> Ask(int rank, bool dexterityOpen)
	{
		TaskCompletionSource<int?> done = new TaskCompletionSource<int?>();
		try
		{
			Control room = NRestSiteRoom.Instance;
			Texture2D painting = ResourceLoader.Load<Texture2D>(Painting);
			Texture2D[] frames = new Texture2D[FrameCount];
			for (int i = 0; i < FrameCount; i++) { frames[i] = ResourceLoader.Load<Texture2D>(Frame(i)); }
			Font font = FindFont(room);

			Control layer = new Control { Name = "VegetaTrainScreen", MouseFilter = Control.MouseFilterEnum.Stop, ClipContents = true };
			layer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			ColorRect black = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
			black.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			layer.AddChild(black);

			// the room, in two pieces as on the level screen: everything above FloorCut as it is, the floor strip stretched to the bottom
			float cut = (float)Math.Round(VegetaGravitySelect.FloorCut * painting.GetHeight());
			TextureRect upper = Piece(painting, new Rect2(0f, 0f, painting.GetWidth(), cut + 2f));
			TextureRect floor = Piece(painting, new Rect2(0f, cut, painting.GetWidth(), painting.GetHeight() - cut));
			Color light = VegetaGravitySelect.RedLight(rank);
			upper.Modulate = light;
			floor.Modulate = light;
			layer.AddChild(floor);
			layer.AddChild(upper);

			Label readout = Words(VegetaGravity.Multiplier(rank) + "G", font, Colors.White);
			readout.VerticalAlignment = VerticalAlignment.Center;
			layer.AddChild(readout);
			TextureRect mark = VegetaGravitySelect.SignMark();
			layer.AddChild(mark);

			TextureRect vegeta = new TextureRect
			{
				Texture = frames[0],
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.Scale,
				TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
				MouseFilter = Control.MouseFilterEnum.Ignore,
				Modulate = Colors.White.Lerp(light, FigureLight)
			};
			layer.AddChild(vegeta);

			Label title = Words(T("trainTitle"), font, new Color(1f, 0.965f, 0.886f));
			layer.AddChild(title);

			// the hovered tile's line, bottom middle
			Panel linePanel = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
			linePanel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0.07f, 0.03f, 0.055f, 0.78f), CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10, CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10 });
			Label line = Words("", font, new Color(1f, 0.965f, 0.886f));
			line.VerticalAlignment = VerticalAlignment.Center;
			line.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			linePanel.AddChild(line);
			layer.AddChild(linePanel);

			bool picked = false;
			Tile strength = new Tile(layer, font, Folder + "train_tile_strength.png", PowerName("VEGETAMOD-VEGETA_GRAVITY_STRENGTH_POWER"), null);
			Tile dexterity = new Tile(layer, font, Folder + "train_tile_dexterity.png", PowerName("VEGETAMOD-VEGETA_GRAVITY_DEXTERITY_POWER"), dexterityOpen ? null : T("trainDexterityDone"));

			BaseButton back;
			Label backWord = null;
			if (ResourceLoader.Exists(BackPicture))
			{
				TextureButton ribbon = new TextureButton
				{
					TextureNormal = ResourceLoader.Load<Texture2D>(BackPicture),
					IgnoreTextureSize = true,
					StretchMode = TextureButton.StretchModeEnum.Scale,
					FocusMode = Control.FocusModeEnum.None,
					MouseDefaultCursorShape = Control.CursorShape.PointingHand
				};
				backWord = Words(T("trainBack"), font, new Color(1f, 0.933f, 0.804f));
				backWord.VerticalAlignment = VerticalAlignment.Center;
				backWord.AddThemeColorOverride("font_outline_color", new Color(0.29f, 0.08f, 0.05f));
				ribbon.AddChild(backWord);
				ribbon.MouseEntered += () => ribbon.Modulate = new Color(1.2f, 1.2f, 1.2f);     // lights up under the mouse
				ribbon.MouseExited += () => ribbon.Modulate = ribbon.HasFocus() ? new Color(1.2f, 1.2f, 1.2f) : Colors.White;
				ribbon.FocusEntered += () => ribbon.Modulate = new Color(1.2f, 1.2f, 1.2f);     // and when a controller has it
				ribbon.FocusExited += () => ribbon.Modulate = Colors.White;
				back = ribbon;
			}
			else
			{
				Button plain = new Button { Text = T("trainBack"), FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
				if (font != null) { plain.AddThemeFontOverride("font", font); }
				plain.AddThemeColorOverride("font_color", new Color(1f, 0.965f, 0.886f));
				plain.AddThemeColorOverride("font_hover_color", Colors.White);
				plain.AddThemeColorOverride("font_pressed_color", Colors.White);
				plain.AddThemeStyleboxOverride("normal", Ribbon(new Color(0.59f, 0.12f, 0.13f), new Color(0.24f, 0.03f, 0.05f)));
				plain.AddThemeStyleboxOverride("hover", Ribbon(new Color(0.72f, 0.16f, 0.17f), new Color(0.94f, 0.78f, 0.32f)));
				plain.AddThemeStyleboxOverride("pressed", Ribbon(new Color(0.50f, 0.09f, 0.10f), new Color(0.94f, 0.78f, 0.32f)));
				back = plain;
			}
			back.FocusMode = Control.FocusModeEnum.All;
			back.GuiInput += e => { if (e.IsActionPressed("ui_select") && !picked) { back.AcceptEvent(); Answer(null); } };
			layer.AddChild(back);

			// the room's hum at the run's level
			AudioStreamPlayer hum = new AudioStreamPlayer { Name = "Hum", Bus = VegetaMod.VegetaCode.Helpers.VegetaSoundVolume.BusFor(null) };
			if (rank > 0 && !VegetaModConfig.GravityHumOff)
			{
				hum.Stream = VegetaGravitySelect.HumLoop();
				hum.PitchScale = VegetaGravitySelect.HumPitch(rank);
				hum.VolumeDb = VegetaGravitySelect.HumVolumeDb(rank);
				hum.Autoplay = hum.Stream != null;
			}
			layer.AddChild(hum);

			// the push-up: frames 0 1 2 3 round and round; a rest at the top and a shorter one at the bottom. Heavier gravity, slower.
			int frame = 0;
			bool fast = false;
			double Wait()
			{
				if (fast) { return 0.055; }
				double step = 0.10 + 0.01 * Math.Max(1, rank);
				return frame == 0 ? step * 2.2 : frame == 2 ? step * 1.7 : step;
			}
			Timer timer = new Timer { OneShot = true };
			timer.Timeout += () =>
			{
				frame = (frame + 1) % FrameCount;
				vegeta.Texture = frames[frame];
				timer.Start(Wait());
			};
			layer.AddChild(timer);

			void Place()
			{
				Vector2 size = layer.Size, picture = painting.GetSize();
				if (size.X < 1f || size.Y < 1f) { return; }
				float width = size.X, height = size.Y, unit = Math.Max(0.4f, height / 1440f);
				// the room: as VegetaGravitySelect.Layout places it
				float bleed = height * 0.02f;
				float scale = Math.Max((width + 2f * bleed) / picture.X, (height + 2f * bleed) / picture.Y);
				Vector2 origin = new Vector2(width / 2f, height / 2f) - picture * scale / 2f;
				origin.Y -= VegetaGravitySelect.RoomRaise * height;
				float seam = origin.Y + cut * scale;
				Put(upper, origin.X, origin.Y, picture.X * scale, (cut + 2f) * scale);
				Put(floor, origin.X, seam, picture.X * scale, Math.Max((picture.Y - cut) * scale, height + bleed - seam));
				float[] r = VegetaGravitySelect.Readout;
				float x0 = origin.X + r[0] * picture.X * scale, y0 = origin.Y + r[1] * picture.Y * scale;
				float x1 = origin.X + r[2] * picture.X * scale, y1 = origin.Y + r[3] * picture.Y * scale;
				VegetaGravitySelect.PlaceSign(readout, mark, x0, y0, x1 - x0, y1 - y0);

				// Vegeta: his frames at Grain screen pixels per picture pixel, feet on the floor a little below the middle
				Vector2 sprite = frames[0].GetSize() * Grain * unit;
				Put(vegeta, width / 2f - sprite.X / 2f + 20f * unit, height * 0.889f - sprite.Y, sprite.X, sprite.Y);

				// below the game's top bar, which is drawn over this screen
				Put(title, 0f, height * 0.092f, width, 70f * unit);
				title.AddThemeFontSizeOverride("font_size", Math.Max(12, (int)(56f * unit)));
				title.AddThemeConstantOverride("outline_size", Math.Max(2, (int)(12f * unit)));

				Vector2 tile = new Vector2(472f, 312f) * unit;
				strength.Place(new Vector2(width * 0.192f, height * 0.458f), tile, unit);
				dexterity.Place(new Vector2(width * 0.808f, height * 0.458f), tile, unit);

				float lineWide = Math.Min(width * 0.6f, 1720f * unit);
				Put(linePanel, width / 2f - lineWide / 2f, height * 0.906f, lineWide, 108f * unit);
				line.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(40f * unit)));
				line.AddThemeConstantOverride("outline_size", Math.Max(2, (int)(8f * unit)));

				if (backWord != null)
				{
					Vector2 ribbonSize = new Vector2(264f, 141f) * unit;
					Put(back, BackOnRight ? width - ribbonSize.X - BackInset * unit : BackInset * unit, height * 0.78f, ribbonSize.X, ribbonSize.Y);
					Put(backWord, BackWord[0] * ribbonSize.X, 0f, (BackWord[1] - BackWord[0]) * ribbonSize.X, ribbonSize.Y);
					backWord.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(54f * unit)));
					backWord.AddThemeConstantOverride("outline_size", Math.Max(2, (int)(12f * unit)));
				}
				else
				{
					Put(back, -8f * unit, height * 0.78f, 232f * unit, 124f * unit);
					back.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(40f * unit)));
				}
			}

			void Answer(int? value)
			{
				if (done.Task.IsCompleted) { return; }
				if (GodotObject.IsInstanceValid(layer)) { layer.QueueFree(); }
				done.TrySetResult(value);
			}
			// should the rest site go away under the screen (the run ends, the game closes), the wait ends too
			layer.TreeExiting += () => done.TrySetResult(null);

			void Pick(int value)
			{
				if (picked || done.Task.IsCompleted) { return; }
				picked = true;
				strength.Lock(); dexterity.Lock();
				back.Disabled = true;
				linePanel.Visible = false;
				fast = true;                                   // a few fast push-ups
				AudioStream click = VegetaBasics.LoadSound(value == 0 ? SoundStrength : SoundDexterity);
				if (click != null) { VegetaBasics.PlayOnce(click, value == 0 ? SoundStrengthDb : SoundDexterityDb); }
				float unit = Math.Max(0.4f, layer.Size.Y / 1440f);
				Label gain = Words(T(value == 0 ? "trainStrength" : "trainDexterity"), font, value == 0 ? new Color(1f, 0.52f, 0.46f) : new Color(0.55f, 0.94f, 0.60f));
				gain.AddThemeFontSizeOverride("font_size", Math.Max(12, (int)(64f * unit)));
				gain.AddThemeConstantOverride("outline_size", Math.Max(2, (int)(14f * unit)));
				layer.AddChild(gain);
				Put(gain, 0f, vegeta.Position.Y - 60f * unit, layer.Size.X, 90f * unit);
				Tween rise = gain.CreateTween();
				rise.TweenProperty(gain, "position:y", gain.Position.Y - 110f * unit, 1.0).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				rise.Parallel().TweenProperty(gain, "modulate:a", 0f, 0.35).SetDelay(0.65);
				layer.GetTree().CreateTimer(1.0).Timeout += () => Answer(value);
			}

			strength.Hovered = on => { if (picked) { return; } linePanel.Visible = on; if (on) { line.Text = T("trainStrengthLine"); } };
			strength.Pressed = () => Pick(0);
			if (dexterityOpen)
			{
				dexterity.Hovered = on => { if (picked) { return; } linePanel.Visible = on; if (on) { line.Text = T("trainDexterityLine"); } };
				dexterity.Pressed = () => Pick(1);
			}
			else { dexterity.Grey(); }
			back.Pressed += () => { if (!picked) { Answer(null); } };

			// controller / keyboard: is one in use right now? (the rest site button that was pressed holds the focus then)
			bool focusedBefore = room.GetViewport() != null && room.GetViewport().GuiGetFocusOwner() != null;
			layer.Resized += Place;
			room.AddChild(layer);   // last child: over the rest site
			Place();
			timer.Start(Wait());
			strength.Button.FocusNeighborLeft = strength.Button.FocusNeighborBottom = back.GetPath();
			strength.Button.FocusNeighborTop = strength.Button.GetPath();
			strength.Button.FocusNeighborRight = dexterityOpen ? dexterity.Button.GetPath() : strength.Button.GetPath();
			dexterity.Button.FocusNeighborLeft = strength.Button.GetPath();
			dexterity.Button.FocusNeighborRight = dexterity.Button.FocusNeighborTop = dexterity.Button.GetPath();
			dexterity.Button.FocusNeighborBottom = back.GetPath();
			back.FocusNeighborRight = back.FocusNeighborTop = strength.Button.GetPath();
			back.FocusNeighborLeft = back.FocusNeighborBottom = back.GetPath();
			if (focusedBefore && strength.Button.FocusMode == Control.FocusModeEnum.All) { strength.Button.GrabFocus(); }
			// each frame while the screen is up: a direction press with nothing of the screen focused gives the focus to Gravity
			// Strength (the player took up a controller or the keyboard after opening it with the mouse); the game's back button closes
			SceneTree tree = layer.GetTree();
			Action tick = null;
			tick = () =>
			{
				try
				{
					if (!GodotObject.IsInstanceValid(layer) || !layer.IsInsideTree()) { tree.ProcessFrame -= tick; return; }
					if (picked) { return; }
					// only while the rest site is the screen in front: with the pause menu (or any other screen) over it the game
					// switches focus off for everything underneath, and a back press belongs to that other screen.
					if (!ActiveScreenContext.Instance.IsCurrent(NRestSiteRoom.Instance)) { return; }
					if (Pressed("mega_back") || (Pressed("ui_cancel") && !Pressed("mega_pause_and_back"))) { Answer(null); return; }
					Control owner = layer.GetViewport().GuiGetFocusOwner();
					if ((owner == null || !layer.IsAncestorOf(owner)) && (Pressed("ui_left") || Pressed("ui_right") || Pressed("ui_up") || Pressed("ui_down")))
					{
						strength.Button.GrabFocus();
					}
					// the select button, however the game hands it on (as an event to the focused control: the buttons' own handlers
					// take it; or only as a pressed action: taken here).
					else if (owner != null && Pressed("ui_select"))
					{
						if (owner == strength.Button) { Pick(0); }
						else if (owner == dexterity.Button && dexterityOpen) { Pick(1); }
						else if (owner == back) { Answer(null); }
					}
				}
				catch (Exception ex)
				{
					tree.ProcessFrame -= tick;
					VegetaLog.Caught(ex, "VegetaTrainScreen.Tick");
				}
			};
			tree.ProcessFrame += tick;
			GD.Print("[Vegeta] Gravity Room: the Train screen is open (rank " + rank + ", Dexterity " + (dexterityOpen ? "open" : "used this act") + ", hum " + (hum.Autoplay ? "on" : "off") + ").");
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaTrainScreen.Ask");
			done.TrySetResult(null);
		}
		return done.Task;
	}

	// ---- one picture tile with its name under it
	private sealed class Tile
	{
		private readonly TextureButton _button;
		private readonly Panel _frame;
		private readonly Label _name, _note;
		private bool _locked;
		public Control Button => _button;
		public Action<bool> Hovered;
		public Action Pressed;

		public Tile(Control layer, Font font, string picture, string name, string note)
		{
			_frame = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
			_frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0.94f, 0.78f, 0.32f), CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6 });
			layer.AddChild(_frame);
			_button = new TextureButton
			{
				TextureNormal = ResourceLoader.Load<Texture2D>(picture),
				IgnoreTextureSize = true,
				StretchMode = TextureButton.StretchModeEnum.Scale,
				FocusMode = Control.FocusModeEnum.None,
				MouseDefaultCursorShape = Control.CursorShape.PointingHand
			};
			_button.MouseEntered += () => Hover(true);
			_button.MouseExited += () => Hover(_button.HasFocus());
			// a controller or the keyboard: focus looks and reads like the mouse over it; the game's select button presses it
			_button.FocusMode = Control.FocusModeEnum.All;
			_button.FocusEntered += () => Hover(true);
			_button.FocusExited += () => Hover(false);
			_button.GuiInput += e => { if (e.IsActionPressed("ui_select") && !_locked && Pressed != null) { _button.AcceptEvent(); Pressed(); } };
			_button.Pressed += () => { if (!_locked && Pressed != null) { Pressed(); } };
			layer.AddChild(_button);
			_name = Words(name, font, new Color(0.94f, 0.78f, 0.32f));
			layer.AddChild(_name);
			_note = Words(note ?? "", font, new Color(0.93f, 0.60f, 0.52f));
			_note.Visible = note != null;
			layer.AddChild(_note);
		}

		private void Hover(bool on)
		{
			if (_locked) { return; }
			_frame.Visible = on;
			float to = on ? 1.08f : 1f;
			VegetaTweenSlot.Start(_button, "scale").TweenProperty(_button, "scale", new Vector2(to, to), 0.08);
			VegetaTweenSlot.Start(_frame, "scale").TweenProperty(_frame, "scale", new Vector2(to, to), 0.08);
			if (Hovered != null) { Hovered(on); }
		}

		public void Lock()
		{
			_locked = true;
			_button.MouseFilter = Control.MouseFilterEnum.Ignore;
			_button.FocusMode = Control.FocusModeEnum.None;
		}

		/// <summary>Trained already in this act: shown, greyed, not clickable.</summary>
		public void Grey()
		{
			Lock();
			_button.MouseDefaultCursorShape = Control.CursorShape.Arrow;
			_button.Modulate = new Color(0.50f, 0.50f, 0.50f, 0.50f);
			_name.AddThemeColorOverride("font_color", new Color(0.66f, 0.63f, 0.60f));
		}

		public void Place(Vector2 middle, Vector2 size, float unit)
		{
			Put(_button, middle.X - size.X / 2f, middle.Y - size.Y / 2f, size.X, size.Y);
			_button.PivotOffset = size / 2f;
			float edge = 10f * unit;
			Put(_frame, middle.X - size.X / 2f - edge, middle.Y - size.Y / 2f - edge, size.X + 2f * edge, size.Y + 2f * edge);
			_frame.PivotOffset = _frame.Size / 2f;
			Put(_name, middle.X - size.X, middle.Y + size.Y / 2f + 26f * unit, size.X * 2f, 64f * unit);
			_name.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(48f * unit)));
			_name.AddThemeConstantOverride("outline_size", Math.Max(2, (int)(10f * unit)));
			Put(_note, middle.X - size.X, middle.Y + size.Y / 2f + 92f * unit, size.X * 2f, 48f * unit);
			_note.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(34f * unit)));
			_note.AddThemeConstantOverride("outline_size", Math.Max(2, (int)(8f * unit)));
		}
	}

	// ---- small helpers
	private static TextureRect Piece(Texture2D painting, Rect2 region)
	{
		return new TextureRect
		{
			Texture = new AtlasTexture { Atlas = painting, Region = region },
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
	}

	private static Label Words(string text, Font font, Color colour)
	{
		Label label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
		if (font != null) { label.AddThemeFontOverride("font", font); }
		label.AddThemeColorOverride("font_color", colour);
		label.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.04f, 0.05f));
		label.AddThemeConstantOverride("outline_size", 6);
		return label;
	}

	private static StyleBoxFlat Ribbon(Color fill, Color edge)
	{
		StyleBoxFlat box = new StyleBoxFlat { BgColor = fill, BorderColor = edge, CornerRadiusTopRight = 18, CornerRadiusBottomRight = 18 };
		box.SetBorderWidthAll(3);
		return box;
	}

	/// <summary>An input action of the game was pressed in this frame (false for a name this game version does not have).</summary>
	private static bool Pressed(string action)
	{
		return InputMap.HasAction(action) && Input.IsActionJustPressed(action);
	}

	private static void Put(Control node, float x, float y, float w, float h)
	{
		node.Position = new Vector2(x, y);
		node.Size = new Vector2(w, h);
	}

	private static Font FindFont(Node root)
	{
		try
		{
			System.Collections.Generic.Queue<Node> queue = new System.Collections.Generic.Queue<Node>();
			queue.Enqueue(root);
			int seen = 0;
			while (queue.Count > 0 && seen++ < 600)
			{
				Node node = queue.Dequeue();
				if (node is Label label && label.HasThemeFontOverride("font")) { return label.GetThemeFont("font"); }
				if (node is RichTextLabel rich && rich.HasThemeFontOverride("normal_font")) { return rich.GetThemeFont("normal_font"); }
				foreach (Node child in node.GetChildren()) { queue.Enqueue(child); }
			}
			queue.Clear();
			queue.Enqueue(root);
			seen = 0;
			while (queue.Count > 0 && seen++ < 600)      // none with its own lettering set: whatever its theme gives a label
			{
				Node node = queue.Dequeue();
				if (node is Label label) { return label.GetThemeFont("font"); }
				foreach (Node child in node.GetChildren()) { queue.Enqueue(child); }
			}
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaTrainScreen.FindFont");
		}
		return null;
	}
}
