using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // the drop-down of the settings; the names are the ends of the text keys (settings_ui: VEGETAMOD-FORM_BAR.<name>)
    public enum VegetaFormBarPlace { AboveHead, TopRight, Hidden }

    public enum VegetaFormBarView { Auto, Ego, Supremacy, Blutz, Pride, All }

    [HarmonyPatch(typeof(NCombatRoom), "_Ready")]
    public static class VegetaFormBarPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCombatRoom __instance)
        {
            try { VegetaFormBar.Attach(__instance); }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaFormBar.Attach"); }
        }
    }

    public sealed class VegetaFormBar
    {
        internal enum Kind { Ego, Destroyer, Supremacy, Blutz, Pride }

        private const string Dir = "res://Vegeta/Images/Vfx/Bar/", Orb = "res://Vegeta/Images/Vfx/Orbs/card_ki.tres";
        internal const float Wide = 376f, K = Wide / 660f;
        private const float High = 170f * K;                      // in the game's 1080-high screen units
        private const float TopBar = 81f, Spot = 142f, OverHair = 8f, RightGap = 10f, RightTop = 178f;

        // where the hair starts in each standing picture, as a part of its height
        private static readonly Dictionary<string, float> HairTop = new Dictionary<string, float>
        {
            { "", 0.0068f }, { "_majin", 0.0215f }, { "_great_ape", 0.0166f }, { "_super_vegeta", 0.0225f }, { "_super_saiyan_1", 0.0215f },
            { "_super_saiyan_2", 0.0205f }, { "_super_saiyan_3", 0.0137f }, { "_super_saiyan_4", 0.0488f }, { "_super_saiyan_god", 0.0537f },
            { "_super_saiyan_blue", 0.0537f }, { "_super_saiyan_blue_evolved", 0.1074f }, { "_ultra_ego", 0.0215f }, { "_ultra_ego_destroyer", 0.0596f }
        };

        private static readonly Kind[] Rows = { Kind.Ego, Kind.Supremacy, Kind.Blutz, Kind.Pride };      // the lines of the glass with all four

        // one glass: a single meter with its name and numbers, or all four
        private sealed class Face
        {
            public Control Root;
            public TextureRect Under, Orb;
            public Label Cost, Ki;
            public VegetaBarMeter[] Meters;
            public Kind[] Shows;                                        // the meter of each line
            public Label[] Names, Counts;                               // Counts: all four only, the single one has its own digits
            public readonly List<TextureRect> Digits = new List<TextureRect>();
            public Color Tint;
            public Node2D Light;
            public bool Four, Lit;
            public int Written = -1;
            public Kind Look;                                           // all four: whose colour the glass has
            public float Alpha;
        }

        // what the strip has to say
        private sealed class Message
        {
            public Kind Kind;
            public string[] Lines;
            public float Waited;
        }

        private static VegetaFormBar s_bar;

        private readonly NCombatRoom _room;
        private readonly Control _root;
        private readonly Dictionary<int, Face> _faces = new Dictionary<int, Face>();      // by kind; All = 99
        private const int All = 99;
        private readonly VegetaBarLight _light = new VegetaBarLight();
        private Kind _coming;                                              // its power is gone, its card is on the way: full until then
        private ulong _comingUntil;
        private readonly HashSet<Kind> _ready = new HashSet<Kind>();      // forms that are there and not played yet
        private readonly Dictionary<Kind, int> _had = new Dictionary<Kind, int>();      // each meter at the last look
        private static readonly Kind[] AllKinds = { Kind.Ego, Kind.Destroyer, Kind.Supremacy, Kind.Blutz, Kind.Pride };
        private Creature _me;
        private NCreature _node;
        private Kind _kind = Kind.Ego;
        private bool _wanted, _stood, _corner, _toCorner;      // _corner: where it is shown now, _toCorner: where it belongs
        private int _shown = -1, _cost;
        private float _nextLook, _seen, _head, _headNow = float.NaN, _aside, _asideNow = float.NaN;
        private float _solid = 1f, _folded = -1f, _peek, _shine = 3f;
        private bool _pointed, _pressed;
        private const float HoldToScan = 0.4f;
        private float _held = -1f;                                        // how long the right stick has been up; -1: it is not, or it has scanned
        private Control _list;                                            // the open list of views, else null
        private int _over = -1;
        private double _time;

        private readonly Control _strip;
        private readonly TextureRect _stripBack;
        private readonly Label[] _stripWords = new Label[4];              // three soft lights and the words themselves
        private readonly ColorRect _stripMark;
        private readonly Queue<Message> _messages = new Queue<Message>();
        private Message _message;
        private float _messageTime;
        private readonly TextureRect _ear;
        private readonly VegetaScanPanel _scan;                           // the red button on the ear piece's arm
        private readonly Control _viewButton, _foldButton;
        private readonly TextureRect _viewPicture, _foldPicture;
        private Kind _buttonsLook = (Kind)(-1);

        public static void Attach(NCombatRoom room)
        {
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (room == null || room.SceneContainer == null || tree == null) { return; }
            VegetaFormBar bar = new VegetaFormBar(room);
            Action tick = null;
            tick = () =>
            {
                bool gone = true;
                try { gone = !bar.Step(); }
                catch (Exception ex) { VegetaLog.Caught(ex, "VegetaFormBar.Step"); }
                if (!gone) { return; }
                tree.ProcessFrame -= tick;
                if (s_bar == bar) { s_bar = null; }
                if (GodotObject.IsInstanceValid(bar._root)) { bar._root.Visible = false; }
            };
            tree.ProcessFrame += tick;
        }

        private VegetaFormBar(NCombatRoom room)
        {
            _room = room;
            _root = new Control { Name = "VegetaFormBar", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, Size = new Vector2(Wide, High), Modulate = new Color(1f, 1f, 1f, 0f) };
            // over the fighters, under the fight's effects, the cards and every other screen
            Control scene = room.SceneContainer;
            _root.ZIndex = scene.ZIndex;
            Node parent = scene.GetParent();
            parent.AddChild(_root);
            parent.MoveChild(_root, scene.GetIndex() + 1);

            _strip = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, Size = new Vector2(Wide, 60f * K) };
            _stripBack = Picture(null);
            _stripBack.Size = new Vector2(Wide, 60f * K);
            _strip.AddChild(_stripBack);
            int[] soft = { 15, 9, 4, 0 };
            for (int i = 0; i < 4; i++)
            {
                _stripWords[i] = Words(null, 15, HorizontalAlignment.Left);
                _stripWords[i].VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
                if (soft[i] > 0) { _stripWords[i].AddThemeConstantOverride("outline_size", soft[i]); }
                _strip.AddChild(_stripWords[i]);
            }
            _stripMark = new ColorRect { Color = Colors.White, MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(3.5f, 19f) * K };
            _strip.AddChild(_stripMark);
            _root.AddChild(_strip);
            _ear = Picture(null);
            _ear.Size = new Vector2(170f, 170f) * K;
            _ear.Visible = false;
            _root.AddChild(_ear);
            _scan = new VegetaScanPanel(_root, _ear, K, () => { if (_wanted && _seen >= 0.5f && VegetaRescan.Start(_me)) { Click("event:/sfx/ui/clicks/ui_click"); return true; } return false; }, () => Click("event:/sfx/ui/clicks/ui_hover"));
            _viewButton = Push(new Rect2(33f, 115f, 60f, 55f), out _viewPicture, () => { if (_list == null) { OpenList(); } else { CloseList(); } });
            _foldButton = Push(new Rect2(-12f, 49f, 50f, 70f), out _foldPicture, Fold);
            s_bar = this;
        }

        internal static bool Crosshair(out Vector2 at)
        {
            at = Vector2.Zero;
            VegetaFormBar bar = s_bar;
            if (bar == null || !GodotObject.IsInstanceValid(bar._root) || !bar._root.IsVisibleInTree() || !bar._wanted || bar._seen < 0.5f) { return false; }
            at = bar._root.GetGlobalTransform() * ((bar._folded > 0.5f ? new Vector2(85f, 85f) : new Vector2(204f, 84f)) * K);
            return true;
        }

        // a small button on the ear piece; it takes the mouse only while the scouter is there
        private Control Push(Rect2 at, out TextureRect picture, Action pressed)
        {
            Control button = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None, Position = at.Position * K, Size = at.Size * K };
            TextureRect face = Picture(null);
            face.Size = button.Size;
            face.PivotOffset = button.Size * 0.5f;
            button.AddChild(face);
            button.MouseEntered += () => { face.Scale = new Vector2(1.12f, 1.12f); face.SelfModulate = new Color(1.15f, 1.15f, 1.15f); Click("event:/sfx/ui/clicks/ui_hover"); };
            button.MouseExited += () => { face.Scale = Vector2.One; face.SelfModulate = Colors.White; };
            button.GuiInput += input =>
            {
                InputEventMouseButton click = input as InputEventMouseButton;
                if (click == null || click.ButtonIndex != MouseButton.Left || !click.Pressed) { return; }
                button.AcceptEvent();
                try { pressed(); }
                catch (Exception ex) { VegetaLog.Caught(ex, "VegetaFormBar.Push"); }
            };
            _root.AddChild(button);
            picture = face;
            return button;
        }

        private static void Click(string sound)
        {
            try { SfxCmd.Play(sound); }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaFormBar.Click"); }
        }

        // ---- the two buttons, and the right stick for a controller

        private void Turn(int step)
        {
            Click("event:/sfx/ui/clicks/ui_click");
            VegetaFormBarView was = VegetaModConfig.FormBarView, now = Next(was, step);
            if (was == VegetaFormBarView.Auto && now == ViewOf(_kind)) { now = Next(now, step); }
            VegetaModConfig.FormBarView = now;
            _nextLook = 0f;
            Save();
        }

        // ---- the list under the view button

        private const float ListWide = 330f, Line = 34f, Pad = 8f;
        private static readonly string[] AutoWords = { "AUTOMATIC", "AUTOM\u00c1TICO", "\u0410\u0412\u0422\u041e", "\u81ea\u52d5", "\u81ea\u52a8" };
        private static readonly string[] AllWords = { "ALL FOUR", "LOS CUATRO", "\u0412\u0421\u0415 \u0427\u0415\u0422\u042b\u0420\u0415", "4\u3064\u3059\u3079\u3066", "\u5168\u90e8\u56db\u4e2a" };

        private void OpenList()
        {
            Click("event:/sfx/ui/clicks/ui_click");
            Control list = new Control { MouseFilter = Control.MouseFilterEnum.Stop, FocusMode = Control.FocusModeEnum.None, Position = new Vector2(47f, 172f) * K, Size = new Vector2(ListWide, 6f * Line + 2f * Pad) * K };
            Kind first = _me != null && (_me.HasPower<VegetaUltraEgoPower>() || _me.HasPower<VegetaUltraEgoDestroyerPower>()) ? Kind.Destroyer : Kind.Ego;
            Label[] names = new Label[6];
            int size = Mathf.RoundToInt(21f * K);
            for (int i = 0; i < 6; i++)
            {
                string text = i == 0 ? Own(AutoWords) : i == 5 ? Own(AllWords) : NameOf(i == 1 ? first : Rows[i - 1]);
                names[i] = Words(text, size, HorizontalAlignment.Left);
                names[i].Size = new Vector2((ListWide - 90f) * K, 30f);
                names[i].Position = new Vector2(50f * K, (Pad + (i + 0.5f) * Line) * K - 15f);
                Font font = names[i].GetThemeFont("font");
                while (font != null && size > 6 && font.GetStringSize(text, HorizontalAlignment.Left, -1f, size).X > (ListWide - 92f) * K) { size--; }
                list.AddChild(names[i]);
            }
            foreach (Label name in names) { name.AddThemeFontSizeOverride("font_size", size); }
            StyleBoxFlat frame = Box(new Color(0.047f, 0.031f, 0.078f), 10f), edge = Box(new Color(0.77f, 0.785f, 0.84f), 8f), dark = Box(new Color(0.086f, 0.063f, 0.133f), 6.5f), chosen = Box(Colors.White, 5f);
            list.Draw += () =>
            {
                Rect2 all = new Rect2(Vector2.Zero, list.Size);
                list.DrawStyleBox(frame, all);
                list.DrawStyleBox(edge, all.Grow(-2f * K));
                list.DrawStyleBox(dark, all.Grow(-4.6f * K));
                int now = (int)VegetaModConfig.FormBarView;
                for (int i = 0; i < 6; i++)
                {
                    float y = Pad + i * Line;
                    Color light = i == 0 || i == 5 ? Color.Color8(150, 150, 170) : LightOf(i == 1 ? first : Rows[i - 1]);
                    if (i == _over)
                    {
                        chosen.BgColor = new Color(light.R, light.G, light.B, 0.5f);
                        list.DrawStyleBox(chosen, new Rect2(new Vector2(7f, y + 1f) * K, new Vector2(ListWide - 14f, Line - 2f) * K));
                    }
                    Vector2 lamp = new Vector2(28f, y + 17f) * K;
                    Color rim = new Color(0.047f, 0.031f, 0.078f);
                    if (i == 5)
                    {
                        for (int q = 0; q < 4; q++)
                        {
                            Rect2 tile = new Rect2(lamp + new Vector2(q % 2 * 11f - 10f, q / 2 * 11f - 10f) * K, new Vector2(9f, 9f) * K);
                            list.DrawRect(tile.Grow(K), rim);
                            list.DrawRect(tile, LightOf(Rows[q]));
                        }
                    }
                    else
                    {
                        list.DrawCircle(lamp, 9.6f * K, rim, true, -1f, true);
                        list.DrawCircle(lamp, 8f * K, light, true, -1f, true);
                        list.DrawCircle(lamp + new Vector2(-2.5f, -3f) * K, 2.8f * K, light.Lerp(Colors.White, 0.5f), true, -1f, true);
                    }
                    if (i == now) { list.DrawPolyline(new[] { new Vector2(ListWide - 36f, y + 17f) * K, new Vector2(ListWide - 29f, y + 24f) * K, new Vector2(ListWide - 17f, y + 9f) * K }, i == 0 || i == 5 ? Colors.White : TintOf(i == 1 ? first : Rows[i - 1]), 3.4f * K, true); }
                    names[i].SelfModulate = i == now || i == _over ? Colors.White : new Color(0.79f, 0.79f, 0.85f);
                }
            };
            list.GuiInput += input =>
            {
                InputEventMouseButton click = input as InputEventMouseButton;
                if (click == null) { return; }
                list.AcceptEvent();
                if (click.ButtonIndex != MouseButton.Left || !click.Pressed) { return; }
                int row = RowAt(list);
                if (row >= 0) { Pick((VegetaFormBarView)row); }
            };
            _over = -1;
            _pressed = true;
            _list = list;
            _root.AddChild(list);
        }

        private static StyleBoxFlat Box(Color colour, float round)
        {
            StyleBoxFlat box = new StyleBoxFlat { BgColor = colour, AntiAliasing = true };
            box.SetCornerRadiusAll(Mathf.RoundToInt(round * K));
            return box;
        }

        private static int RowAt(Control list)
        {
            Vector2 at = list.GetLocalMousePosition();
            if (at.X < 0f || at.X > list.Size.X) { return -1; }
            int row = Mathf.FloorToInt((at.Y / K - Pad) / Line);
            return row >= 0 && row < 6 ? row : -1;
        }

        private void Pick(VegetaFormBarView view)
        {
            Click("event:/sfx/ui/clicks/ui_click");
            VegetaModConfig.FormBarView = view;
            _nextLook = 0f;
            Save();
            CloseList();
        }

        private void CloseList()
        {
            if (_list != null && GodotObject.IsInstanceValid(_list)) { _list.Visible = false; _list.QueueFree(); }
            _list = null;
        }

        // each frame while it is open: the line under the mouse, and a click anywhere else closes it without being swallowed
        private void List()
        {
            if (_list == null) { return; }
            if (!GodotObject.IsInstanceValid(_list)) { _list = null; return; }
            int over = RowAt(_list);
            if (over != _over)
            {
                if (over >= 0) { Click("event:/sfx/ui/clicks/ui_hover"); }
                _over = over;
                _list.QueueRedraw();
            }
            bool pressed = Input.IsMouseButtonPressed(MouseButton.Left) || Input.IsMouseButtonPressed(MouseButton.Right), fresh = pressed && !_pressed;
            _pressed = pressed;
            Vector2 at = _root.GetLocalMousePosition();
            bool inside = new Rect2(_list.Position, _list.Size).HasPoint(at) || new Rect2(_viewButton.Position, _viewButton.Size).HasPoint(at);
            bool stick = NControllerManager.Instance != null && NControllerManager.Instance.InputType == InputType.Controller;
            if ((fresh && !inside) || stick || !ActiveScreenContext.Instance.IsCurrent(_room)) { CloseList(); }
        }

        internal static VegetaFormBarView Next(VegetaFormBarView now, int step) { return (VegetaFormBarView)((((int)now + step) % 6 + 6) % 6); }

        private static VegetaFormBarView ViewOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Supremacy: return VegetaFormBarView.Supremacy;
                case Kind.Blutz: return VegetaFormBarView.Blutz;
                case Kind.Pride: return VegetaFormBarView.Pride;
                default: return VegetaFormBarView.Ego;
            }
        }

        private void Fold()
        {
            CloseList();
            Click("event:/sfx/ui/clicks/ui_click");
            VegetaModConfig.FormBarFolded = !VegetaModConfig.FormBarFolded;
            _peek = 0f;
            Save();
        }

        private static void Save()
        {
            VegetaModConfig config = BaseLib.Config.ModConfigRegistry.Get<VegetaModConfig>();
            if (config != null) { config.SaveDebounced(500); }
        }

        // The game's own actions for the right stick; nothing in a fight uses them, and they follow the player's own button
        // settings.
        // Held up it scans the enemies, as a press on the red button does.
        private void Stick(float dt)
        {
            if (NControllerManager.Instance == null || NControllerManager.Instance.InputType != InputType.Controller || !ActiveScreenContext.Instance.IsCurrent(_room)) { _held = -1f; return; }
            if (_held >= 0f)
            {
                _held = Input.IsActionPressed("ui_alt_up") ? _held + dt : -1f;
                if (_held >= HoldToScan) { _held = -1f; _peek = 5f; _scan.Press(); }
            }
            if (Pressed("ui_alt_up")) { _peek = 5f; _held = 0f; }
            else if (Pressed("ui_alt_down")) { Fold(); if (!VegetaModConfig.FormBarFolded) { _peek = 5f; } }
            else if (Pressed("ui_alt_right")) { _peek = 5f; Turn(1); }
            else if (Pressed("ui_alt_left")) { _peek = 5f; Turn(-1); }
        }

        private static bool Pressed(string action) { return InputMap.HasAction(action) && Input.IsActionJustPressed(action); }

        // ---- a form is there, or mastered (called by VegetaFormMeters after the form's card has come)

        public static void Coming(Creature who, string meter)
        {
            try
            {
                if (s_bar == null || who == null || who != s_bar._me) { return; }
                s_bar._coming = (Kind)Enum.Parse(typeof(Kind), meter);
                s_bar._comingUntil = Time.GetTicksMsec() + 3000uL;
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaFormBar.Coming"); }
        }

        public static void Reached(Creature who, int mastered, int available, string meter)
        {
            try { if (s_bar != null && who != null && who == s_bar._me) { s_bar.Hear((Kind)Enum.Parse(typeof(Kind), meter), mastered, available); } }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaFormBar.Reached"); }
        }

        // the steps are those of the meter: Supremacy 1 to 3 = Super Saiyan, 2, 3; Pride 1 to 3 = God, Blue, Blue Evolved; the others have one. 0 = none.
        private void Hear(Kind kind, int mastered, int available)
        {
            if (_me.HasPower<VegetaGogetaPower>() || _me.HasPower<VegetaVegitoPower>()) { return; }
            if (kind == _coming) { _comingUntil = 0uL; }
            if (available > 0) { _ready.Add(kind); }
            List<string> lines = new List<string> { Own(LimitWords) };
            if (mastered > 0) { lines.Add(string.Format(Own(MasteredWords), FormName(kind, mastered)).ToUpperInvariant()); }
            if (available > 0) { lines.Add(string.Format(Own(AvailableWords), FormName(kind, available)).ToUpperInvariant()); }
            if (lines.Count > 1) { _messages.Enqueue(new Message { Kind = kind, Lines = lines.ToArray() }); }
        }

        private static string FormName(Kind kind, int step)
        {
            switch (kind)
            {
                case Kind.Supremacy:
                    string first = Title("SUPER_SAIYAN");      // stages 2 and 3 are the same power, so the number is put behind its name
                    return step < 2 ? first : first + (first.Length > 0 && first[first.Length - 1] > 0x2E80 ? "" : " ") + step;
                case Kind.Blutz: return Title("SUPER_SAIYAN4");
                case Kind.Pride: return Title(step == 1 ? "SUPER_SAIYAN_GOD" : step == 2 ? "SUPER_SAIYAN_BLUE" : "SUPER_SAIYAN_BLUE_EVOLVED");
                case Kind.Destroyer: return Title("DESTROYER");
                default: return Title("ULTRA_EGO");
            }
        }

        private static string Title(string power) { return new LocString("powers", "VEGETAMOD-VEGETA_" + power + "_POWER.title").GetFormattedText(); }

        // English, Spanish, Russian, Japanese, Chinese
        private static readonly string[] LimitWords = { "LIMIT BROKEN", "L\u00cdMITE ROTO", "\u041f\u0420\u0415\u0414\u0415\u041b \u0421\u041b\u041e\u041c\u041b\u0415\u041d", "\u9650\u754c\u7a81\u7834", "\u7a81\u7834\u6781\u9650" };
        private static readonly string[] AvailableWords = { "{0} AVAILABLE", "{0} DISPONIBLE", "{0}: \u0414\u041e\u0421\u0422\u0423\u041f\u041d\u041e", "{0} \u5909\u8eab\u53ef\u80fd", "{0} \u53ef\u7528" };
        private static readonly string[] MasteredWords = { "{0} MASTERED", "{0} DOMINADO", "{0}: \u041e\u0421\u0412\u041e\u0415\u041d\u041e", "{0} \u30de\u30b9\u30bf\u30ea\u30fc", "{0} \u7cbe\u901a" };
        private static readonly string[] KiWords = { "Ki", "Ki", "\u041a\u0438", "\u6c17", "\u6c14" };

        internal static string Own(string[] words)
        {
            string language = LocManager.Instance == null ? "" : LocManager.Instance.Language;
            return words[language == "spa" || language == "esp" ? 1 : language == "rus" ? 2 : language == "jpn" ? 3 : language == "zhs" ? 4 : 0];
        }

        // ---- what it shows

        // the count and the full value of a resource
        private int Count(Creature c, Kind kind)
        {
            // Ego, Blutz and the Destroyer are used up the moment they fill and can't build again until the card is played: full until then, not a dead 0
            if (_ready.Contains(kind) && kind != Kind.Supremacy && kind != Kind.Pride) { return Full(kind); }
            if (kind == _coming && Time.GetTicksMsec() < _comingUntil) { return Full(kind); }
            switch (kind)
            {
                case Kind.Supremacy: return Math.Min(Full(kind), VegetaSupremacy.Stacks(c));      // it can go on past the last step, the scale can't used up by Artificial Mutation and can't build in Super Saiyan 4: full, like the Destroyer's below
                case Kind.Blutz: return c.HasPower<VegetaSuperSaiyan4Power>() ? Full(kind) : VegetaWaveChoice.Stacks(c);
                case Kind.Pride: return Math.Min(Full(kind), VegetaGodPride.Stacks(c));
                // the meter is used up when he becomes the Destroyer and can't fill again until that is over: full, not a dead 0
                case Kind.Destroyer: return c.HasPower<VegetaUltraEgoDestroyerPower>() ? Full(kind) : Amount(c.GetPower<VegetaDestroyerPower>());
                default: return Amount(c.GetPower<VegetaEgoPower>());
            }
        }

        private static int Amount(PowerModel power) { return power == null ? 0 : Math.Max(0, power.Amount); }

        internal static int Full(Kind kind)
        {
            switch (kind)
            {
                case Kind.Supremacy: return VegetaSupremacy.NeededFor(3) + 1;      // 5 and 8: there the last form is mastered
                case Kind.Blutz: return VegetaFormMeters.BlutzNeeded;
                case Kind.Pride: return VegetaGodPride.NeededFor(3) + 1;
                case Kind.Destroyer: return 25;
                default: return 100;
            }
        }

        // the form he is in decides; in none of them the resource that is fullest, the one already shown when two are level; nothing at all = Ego
        private Kind Choose(Creature c, Kind shown)
        {
            if (c.HasPower<VegetaUltraEgoDestroyerPower>() || c.HasPower<VegetaUltraEgoPower>()) { return Kind.Destroyer; }
            if (c.HasPower<VegetaSuperSaiyan4Power>()) { return Kind.Blutz; }
            if (VegetaGodPride.Stage(c) > 0) { return Kind.Pride; }
            if (c.HasPower<VegetaSuperSaiyanPower>() || c.HasPower<VegetaSuperVegetaPower>()) { return Kind.Supremacy; }
            return Fullest(Count(c, Kind.Ego), Count(c, Kind.Supremacy), Count(c, Kind.Blutz), Count(c, Kind.Pride), shown);
        }

        internal static Kind Fullest(int ego, int supremacy, int blutz, int pride, Kind shown)
        {
            Kind[] kinds = { Kind.Ego, Kind.Supremacy, Kind.Blutz, Kind.Pride };
            int[] counts = { ego, supremacy, blutz, pride };
            Kind best = Kind.Ego;
            float most = 0f;
            for (int i = 0; i < kinds.Length; i++)
            {
                float part = Math.Min(1f, counts[i] / (float)Full(kinds[i]));
                if (part > most || (part == most && part > 0f && kinds[i] == shown)) { most = part; best = kinds[i]; }
            }
            return best;
        }

        // the Ki his form takes at the start of each of his turns, Mastery counted; 0 = it takes none.
        private static int KiCost(Creature c)
        {
            int cost = VegetaGodPride.UpkeepCost(c, VegetaGodPride.Stage(c));
            VegetaSuperSaiyanPower ssj = c.GetPower<VegetaSuperSaiyanPower>();
            if (ssj != null) { cost += VegetaSupremacy.Upkeep(c, ssj._tier); }
            if (c.HasPower<VegetaSuperSaiyan4Power>()) { cost++; }
            if (c.HasPower<VegetaSuperVegetaPower>()) { cost++; }
            return cost;
        }

        // ---- each frame; false when the fight's screen is gone

        private bool Step()
        {
            if (!GodotObject.IsInstanceValid(_room) || !GodotObject.IsInstanceValid(_root) || _room.IsQueuedForDeletion()) { return false; }
            if (!_root.IsInsideTree()) { return true; }
            float dt = Math.Min(0.1f, (float)_root.GetProcessDeltaTime());
            _time += dt;
            _nextLook -= dt;
            if (_nextLook <= 0f) { _nextLook = 0.1f; Look(); }

            if (_seen <= 0f && _corner != _toCorner) { _corner = _toCorner; _headNow = _asideNow = float.NaN; }     // it changes places unseen
            _seen = Mathf.MoveToward(_seen, _wanted && _corner == _toCorner ? 1f : 0f, dt * 4f);
            _root.Visible = _seen > 0f;
            foreach (Message late in _messages) { late.Waited += dt; }
            while (_messages.Count > 0 && _messages.Peek().Waited > 12f) { _messages.Dequeue(); }      // old news after a long speech or fusion
            if (!_wanted) { CloseList(); }
            if (!_root.Visible) { _message = null; return true; }
            if (_wanted) { Stick(dt); } else { _held = -1f; }
            if (GodotObject.IsInstanceValid(_node)) { Place(dt); }

            if (_message == null && _messages.Count > 0 && _seen >= 1f) { _message = _messages.Dequeue(); _messageTime = 0f; Print(); }
            _peek = Math.Max(0f, _peek - dt);
            List();
            bool folded = VegetaModConfig.FormBarFolded && _peek <= 0f && _message == null;
            if (_folded < 0f) { _folded = folded ? 1f : 0f; }
            _folded = Mathf.MoveToward(_folded, folded ? 1f : 0f, dt * 5f);
            _pointed = Pointed();
            bool solid = !VegetaModConfig.FormBarFaded || _pointed || _peek > 0f || _message != null || _list != null || _scan.Lit;
            _solid = Mathf.MoveToward(_solid, solid ? 1f : 0.32f, dt * 4f);
            _root.Modulate = new Color(1f, 1f, 1f, _seen * _solid);

            foreach (KeyValuePair<int, Face> pair in _faces)
            {
                Face face = pair.Value;
                bool shown = pair.Key == _shown;
                face.Alpha = Mathf.MoveToward(face.Alpha, shown ? 1f : 0f, dt * 5f);
                face.Root.Visible = face.Alpha > 0f && _folded < 1f;
                face.Light.Visible = shown;
                if (!face.Root.Visible) { continue; }
                face.Root.Modulate = new Color(1f, 1f, 1f, face.Alpha * (1f - _folded));
                if (shown) { Fill(face, dt); ShowCost(face, _cost); }
            }
            Buttons();
            _scan.Step(dt, _wanted, _solid, _list == null);
            Shining(dt);
            Speak(dt);
            return true;
        }

        // the mouse is on it; a card that is dragged across it doesn't wake it
        private bool Pointed()
        {
            if (NControllerManager.Instance != null && NControllerManager.Instance.InputType == InputType.Controller) { return false; }
            Vector2 size = new Vector2(_folded >= 1f ? 160f * K : Wide, High);
            if (!new Rect2(-12f * K, 0f, size.X + 12f * K, size.Y).HasPoint(_root.GetLocalMousePosition())) { return false; }      // the arrow stands out 12 to the left
            return _pointed || !Input.IsMouseButtonPressed(MouseButton.Left);
        }

        private void Buttons()
        {
            if (_buttonsLook != _kind)
            {
                _buttonsLook = _kind;
                string colour = Colour(_kind);
                _viewPicture.Texture = Load("bar_" + colour + "_view");
                _foldPicture.Texture = Load("bar_" + colour + "_fold");
                _ear.Texture = Load("bar_" + _kind.ToString().ToLowerInvariant() + "_ear");
            }
            _ear.Visible = _folded > 0f;
            _foldPicture.FlipH = _folded > 0.5f;      // the arrow points to the ear piece to fold it, away from it to open it
            _viewButton.Visible = _folded < 1f;
            _viewButton.Modulate = new Color(1f, 1f, 1f, 1f - _folded);
            _foldButton.MouseFilter = _wanted ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
            _viewButton.MouseFilter = _wanted && _folded < 0.5f ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
        }

        // Ego and the Destroyer share their purple
        private static string Colour(Kind kind) { return kind == Kind.Destroyer ? "ego" : kind.ToString().ToLowerInvariant(); }

        // the light on the shown glass: a sweep every eight seconds, and what plays on its meters
        private void Shining(float dt)
        {
            _shine -= dt;
            Face face;
            if (!_faces.TryGetValue(_shown, out face) || !face.Root.Visible) { return; }
            bool any = _shine <= 0f;
            foreach (VegetaBarMeter meter in face.Meters) { any |= meter.Playing; }
            if (!any && !face.Lit) { return; }
            face.Lit = any;
            _light.Clear();
            if (_shine <= 0f && !_light.Shine(-_shine, face.Four)) { _shine = 8f; }
            foreach (VegetaBarMeter meter in face.Meters) { if (meter.Playing) { meter.Paint(_light, _time); } }
            face.Light.QueueRedraw();
        }

        // ---- the strip under the glass

        private const float SlideFrom = 0.08f, Slide = 0.2f, FirstLetter = 0.35f, Letter = 0.045f, Rest = 0.85f;

        private void Print()
        {
            Color tint = TintOf(_message.Kind), light = LightOf(_message.Kind);
            _stripBack.Texture = Load("bar_" + Colour(_message.Kind) + "_strip");
            float[] clear = { 0.10f, 0.16f, 0.26f };
            for (int i = 0; i < 3; i++)
            {
                _stripWords[i].AddThemeColorOverride("font_color", new Color(light.R, light.G, light.B, 0f));
                _stripWords[i].AddThemeColorOverride("font_outline_color", new Color(light.R, light.G, light.B, clear[i]));
            }
            _stripWords[3].AddThemeColorOverride("font_color", tint);
        }

        private void Speak(float dt)
        {
            if (_message == null) { if (_strip.Visible) { _strip.Visible = false; } return; }
            _messageTime += dt;
            float at = FirstLetter, end = FirstLetter, began = FirstLetter;
            string words = "";
            foreach (string line in _message.Lines)
            {
                if (_messageTime >= at) { words = line; began = at; }
                at += line.Length * Letter + Rest;
                end = at;
            }
            float still = end + 0.3f;
            float open = Mathf.Clamp((_messageTime - SlideFrom) / Slide, 0f, 1f) * (1f - Mathf.Clamp((_messageTime - still) / Slide, 0f, 1f));
            if (_messageTime > still + Slide) { _message = null; _strip.Visible = false; return; }
            _strip.Visible = open > 0f;
            _strip.Modulate = new Color(1f, 1f, 1f, Math.Min(1f, open * 1.6f));
            _strip.Position = new Vector2(0f, 122f - 34f * (1f - open) + (_shown == All ? 23f : 0f)) * K;

            Label label = _stripWords[3];
            int letters = _messageTime < FirstLetter || _messageTime > still ? 0 : Math.Min(words.Length, (int)((_messageTime - began) / Letter) + 1);
            Font font = label.GetThemeFont("font");
            if (label.Text != words)
            {
                int size = Mathf.RoundToInt(27f * K);
                while (font != null && size > 7 && font.GetStringSize(words, HorizontalAlignment.Left, -1f, size).X > 392f * K) { size--; }
                float wide = font == null ? 0f : font.GetStringSize(words, HorizontalAlignment.Left, -1f, size).X;
                foreach (Label one in _stripWords)
                {
                    one.Text = words;
                    one.AddThemeFontSizeOverride("font_size", size);
                    one.Position = new Vector2(400f * K - wide * 0.5f, 33.5f * K - 15f);
                    one.Size = new Vector2(wide + 12f, 30f);
                }
            }
            bool full = letters >= words.Length, beat = (int)(_messageTime / 0.14f) % 2 == 0;
            for (int i = 0; i < 4; i++)
            {
                _stripWords[i].VisibleCharacters = letters;
                if (i < 3) { _stripWords[i].SelfModulate = new Color(1f, 1f, 1f, full && beat ? 1.7f : 1f); }
            }
            _stripMark.Visible = letters > 0 && (!full || beat);
            if (_stripMark.Visible && font != null)
            {
                float x = font.GetStringSize(words.Substring(0, letters), HorizontalAlignment.Left, -1f, label.GetThemeFontSize("font_size")).X;
                _stripMark.Position = new Vector2(label.Position.X + x + 3f * K, 24f * K);
            }
        }

        // ten times a second: is there something to show, and what
        private void Look()
        {
            VegetaFormBarPlace place = VegetaModConfig.FormBar;
            if (_me == null || !GodotObject.IsInstanceValid(_node)) { FindMe(); }
            bool fight = _room.Mode == CombatRoomMode.ActiveCombat && CombatManager.Instance != null && CombatManager.Instance.IsInProgress;
            _wanted = place != VegetaFormBarPlace.Hidden && fight && _me != null && GodotObject.IsInstanceValid(_node) && !_me.IsDead
                && !_me.HasPower<VegetaGogetaPower>() && !_me.HasPower<VegetaVegitoPower>()      // fused he has none of the four
                && !VegetaFusionDance.Playing(_me) && !VegetaVegitoFusion.Playing(_me);
            if (_me != null) { _ready.RemoveWhere(k => !VegetaFormMeters.StillThere(_me, k.ToString())); }
            if (!_wanted) { return; }
            if (!_stood)                                                        // not before he has landed
            {
                Sprite2D model = VegetaFxKit.ModelOf(_node);
                if (model != null && !model.Visible) { _wanted = false; return; }
                _stood = true;
            }
            _cost = KiCost(_me);
            Kind kind = Choose(_me, _kind), first = _me.HasPower<VegetaUltraEgoPower>() || _me.HasPower<VegetaUltraEgoDestroyerPower>() ? Kind.Destroyer : Kind.Ego;
            VegetaFormBarView view = VegetaModConfig.FormBarView;
            switch (view)
            {
                case VegetaFormBarView.Ego: kind = first; break;
                case VegetaFormBarView.Supremacy: kind = Kind.Supremacy; break;
                case VegetaFormBarView.Blutz: kind = Kind.Blutz; break;
                case VegetaFormBarView.Pride: kind = Kind.Pride; break;
            }
            int shown = view == VegetaFormBarView.All ? All : (int)kind;
            Face face;
            if (!_faces.TryGetValue(shown, out face))
            {
                face = shown == All ? BuildAll(kind) : Build(kind);
                if (face == null) { _wanted = false; return; }
                _faces[shown] = face;
                if (_seen <= 0f) { face.Alpha = 1f; }
            }
            if (face.Four) { Dress(face, kind, first); }
            if (shown != _shown)      // it comes onto the glass with what it had a moment ago: a meter that has just risen bursts here too
            {
                for (int i = 0; i < face.Meters.Length; i++) { int had; face.Meters[i].Set(_had.TryGetValue(face.Shows[i], out had) ? Math.Min(had, Count(_me, face.Shows[i])) : Count(_me, face.Shows[i])); }
                face.Written = -1;
            }
            _shown = shown;
            _kind = kind;
            foreach (Kind k in AllKinds) { _had[k] = Count(_me, k); }
            float top;
            string file = VegetaSpriteChooser.IdleSprite(_me) ?? "";
            const string start = "vegeta_combat_model";
            int at = file.LastIndexOf(start, StringComparison.Ordinal);
            string form = at < 0 || !file.EndsWith(".png", StringComparison.Ordinal) ? "" : file.Substring(at + start.Length, file.Length - at - start.Length - 4);
            if (!HairTop.TryGetValue(form, out top)) { top = 0f; }
            // his standing picture is 2048 x 0.176 high around (0, -180) of his spot; the Great Ape is 1.5 times as big
            _head = (-180f + (top - 0.5f) * 2048f * 0.176f) * (_node.Visuals == null ? 1f : _node.Visuals.DefaultScale);
            _toCorner = place == VegetaFormBarPlace.TopRight || !Beside(out _aside);
            if (Spoken(new Rect2(_toCorner ? Corner() : Above(_head, _aside), new Vector2(Wide, High)))) { _wanted = false; }
        }

        // how far forward it has to go so that it covers nobody; false = there is no room above him
        private bool Beside(out float aside)
        {
            Vector2 middle = Above(_head, 0f);
            Rect2 bar = new Rect2(middle, new Vector2(Wide, High));
            List<Rect2> friends = new List<Rect2>(), foes = new List<Rect2>();
            foreach (NCreature node in _room.CreatureNodes)
            {
                if (node == null || node == _node || !GodotObject.IsInstanceValid(node) || !node.IsVisibleInTree() || node.Entity == null) { continue; }
                (node.Entity.Side == _me.Side ? friends : foes).Add(Taken(node));
            }
            aside = Past(bar, friends, foes);
            return !float.IsNaN(aside);
        }

        internal static float Past(Rect2 bar, List<Rect2> friends, List<Rect2> foes)
        {
            Rect2 at = bar;
            for (int tries = 0; tries <= friends.Count; tries++)
            {
                float to = at.Position.X;
                foreach (Rect2 one in friends) { if (at.Intersects(one)) { to = Math.Max(to, one.End.X + 1f); } }
                if (to == at.Position.X) { break; }
                at.Position = new Vector2(to, at.Position.Y);
            }
            float aside = at.Position.X - bar.Position.X;
            if (aside > Wide * 0.75f) { return float.NaN; }
            foreach (Rect2 one in foes) { if (at.Intersects(one)) { return float.NaN; } }
            return aside;
        }

        private static Rect2 Taken(NCreature node)
        {
            Rect2 all = OnScreen(node.Hitbox);
            Control row = node.IntentContainer;
            if (GodotObject.IsInstanceValid(row))
            {
                Vector2 one = new Vector2(68f, 68f);      // the room of one icon is kept free also while none is shown
                all = all.Merge((row.GetGlobalTransform() * new Rect2(row.Size * 0.5f - one * 0.5f, one)).Grow(24f));
                foreach (Node child in row.GetChildren())
                {
                    Control icon = child as Control;
                    if (icon != null && icon.Visible && !icon.IsQueuedForDeletion()) { all = all.Merge(OnScreen(icon).Grow(24f)); }
                }
            }
            return all.Grow(8f);
        }

        private static Rect2 OnScreen(Control item) { return item.GetGlobalTransform() * new Rect2(Vector2.Zero, item.Size); }

        // a speech or thought bubble, anybody's, where the bar is
        private bool Spoken(Rect2 bar) { return Spoken(_room.CombatVfxContainer, bar) || Spoken(_room.BackCombatVfxContainer, bar); }

        private static bool Spoken(Node place, Rect2 bar)
        {
            if (!GodotObject.IsInstanceValid(place)) { return false; }
            foreach (Node child in place.GetChildren())
            {
                if (!(child is NSpeechBubbleVfx) && !(child is NThoughtBubbleVfx)) { continue; }
                Control words = child.IsQueuedForDeletion() ? null : child.GetNodeOrNull<Control>("%Text");
                if (words != null && OnScreen(words).Grow(28f).Intersects(bar)) { return true; }      // the bubble reaches past its words
            }
            return false;
        }

        private Vector2 Corner() { return new Vector2(_root.GetViewportRect().Size.X - RightGap - Wide, RightTop); }

        private Vector2 Above(float head, float aside)
        {
            Vector2 hair = _node.GetGlobalTransform() * new Vector2(0f, head);
            float right = _root.GetViewportRect().Size.X - Wide - 4f;
            float x = Mathf.Clamp(hair.X - Wide * 0.5f + aside, 11f, Math.Max(11f, right));      // the arrow stands out 7 to the left
            return new Vector2(x, Math.Max(TopBar, Math.Min(UnderRelics(x), hair.Y - OverHair - High)));
        }

        // the relics fill a second line in a long run
        private static float UnderRelics(float x)
        {
            float down = Spot;
            Control relics = NRun.Instance == null || NRun.Instance.GlobalUi == null ? null : NRun.Instance.GlobalUi.RelicInventory;
            if (relics == null || !GodotObject.IsInstanceValid(relics) || !relics.IsVisibleInTree()) { return down; }
            foreach (Node child in relics.GetChildren())
            {
                Control one = child as Control;
                if (one == null || !one.Visible) { continue; }
                Rect2 at = OnScreen(one);
                if (at.Position.X < x + Wide && at.End.X > x && at.Position.Y > TopBar && at.Position.Y < 260f) { down = Math.Max(down, at.Position.Y + 62f); }
            }
            return down;
        }

        private void FindMe()
        {
            _me = null; _node = null;
            foreach (NCreature node in _room.CreatureNodes)
            {
                Creature c = node == null ? null : node.Entity;
                if (c == null || c.Player == null || !LocalContext.IsMe(c.Player) || !VegetaFxKit.IsVegeta(c)) { continue; }
                _me = c; _node = node;
                return;
            }
        }

        // his spot, not his picture: it stays where it is while he strikes and dodges
        private void Place(float dt)
        {
            Transform2D up = ((CanvasItem)_root.GetParent()).GetGlobalTransform().AffineInverse();
            Vector2 at;
            if (_corner) { at = Corner(); }
            else
            {
                float step = 1f - Mathf.Exp(-8f * dt);
                _headNow = float.IsNaN(_headNow) ? _head : Mathf.Lerp(_headNow, _head, step);
                _asideNow = float.IsNaN(_asideNow) ? _aside : float.IsNaN(_aside) ? _asideNow : Mathf.Lerp(_asideNow, _aside, step);
                at = Above(_headNow, _asideNow);
            }
            _root.Position = up * at;
            _root.Scale = up.Scale;
        }

        // ---- drawing

        private void Fill(Face face, float dt)
        {
            for (int i = 0; i < face.Meters.Length; i++)
            {
                VegetaBarMeter meter = face.Meters[i];
                int count = Count(_me, face.Shows[i]);
                bool changed = count != meter.Count || face.Written < 0;
                meter.Step(count, _ready.Contains(face.Shows[i]), dt);
                if (changed && face.Four) { face.Counts[i].Text = count + "/" + meter.Full; }
            }
            if (face.Four) { face.Written = 0; return; }
            int now = face.Meters[0].Count;
            if (face.Written == now) { return; }
            face.Written = now;
            string has = now.ToString(), full = face.Meters[0].Full.ToString();
            int used = 0;
            float x0 = 608f - full.Length * 16f * 0.84f, begin = x0 - 24f - has.Length * 24f * 0.84f;
            Write(face, ref used, x0, 49f, full, 16f, face.Tint);
            Write(face, ref used, x0 - 20f, 42f, "/", 24f, face.Tint);
            Write(face, ref used, begin, 42f, has, 24f, Colors.White);
            for (int i = used; i < face.Digits.Count; i++) { face.Digits[i].Visible = false; }
            FitName(face, (begin - 10f - 256f) * K);
        }

        // the Ki orb of the cards in the scouter's cross-hairs, with what is lost each turn
        private static void ShowCost(Face face, int cost)
        {
            face.Orb.Visible = face.Cost.Visible = face.Ki.Visible = cost > 0;
            string text = "-" + cost;
            if (cost > 0 && face.Cost.Text != text) { face.Cost.Text = text; }
        }

        private static void Write(Face face, ref int used, float x, float y, string text, float high, Color tint)
        {
            float q = high / 24f;
            foreach (char ch in text)
            {
                if (used >= face.Digits.Count) { TextureRect more = Picture(null); face.Root.AddChild(more); face.Digits.Add(more); }
                TextureRect r = face.Digits[used++];
                r.Texture = Load("digit_" + (ch == '/' ? "slash" : ch.ToString()));
                r.Position = new Vector2(x - 3f * q, y - 3f * q) * K;
                r.Size = new Vector2(24f, 30f) * q * K;
                r.SelfModulate = tint;
                r.Visible = true;
                x += high * 0.84f;
            }
        }

        private static void FitName(Face face, float room)
        {
            Font font = face.Names[0].GetThemeFont("font");
            int size = Mathf.RoundToInt(23f * K);
            while (font != null && size > 7 && font.GetStringSize(face.Names[0].Text, HorizontalAlignment.Left, -1f, size).X > room) { size--; }
            face.Names[0].AddThemeFontSizeOverride("font_size", size);
            face.Names[0].Position = new Vector2(256f, 52f) * K - new Vector2(0f, 15f);
            face.Names[0].Size = new Vector2(room, 30f);
        }

        private static Color TintOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Supremacy: return Color.Color8(255, 236, 120);
                case Kind.Blutz: return Color.Color8(255, 140, 110);
                case Kind.Pride: return Color.Color8(150, 232, 255);
                case Kind.Destroyer: return Color.Color8(178, 96, 228);
                default: return Color.Color8(232, 164, 255);
            }
        }

        // the colour of its light
        private static Color LightOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Supremacy: return Color.Color8(255, 186, 20);
                case Kind.Blutz: return Color.Color8(232, 34, 40);
                case Kind.Pride: return Color.Color8(30, 150, 255);
                case Kind.Destroyer: return Color.Color8(130, 40, 205);
                default: return Color.Color8(168, 52, 240);
            }
        }

        private static string NameOf(Kind kind)
        {
            return Title(kind == Kind.Supremacy ? "SAIYAN_SUPREMACY" : kind == Kind.Blutz ? "BLUTZ_WAVE_ENERGY" : kind == Kind.Pride ? "SAIYAN_PRIDE" : kind == Kind.Destroyer ? "DESTROYER" : "EGO").ToUpperInvariant();
        }

        private Face Build(Kind kind)
        {
            string key = kind.ToString().ToLowerInvariant();
            Texture2D back = Load("bar_" + key + "_back"), blocks = Load("bar_" + key + "_blocks");
            if (back == null || blocks == null) { return null; }
            Face face = Start(back, 1);
            face.Tint = TintOf(kind);
            face.Shows[0] = kind;
            face.Meters[0] = new VegetaBarMeter { Left = 256f, Wide = 350f, Top = 74f, Bottom = 102f, Slant = 10f, Size = 1f, Full = Full(kind), Light = LightOf(kind), Blocks = Blocks(face, blocks) };
            face.Names[0] = Words(NameOf(kind), Mathf.RoundToInt(23f * K), HorizontalAlignment.Left);
            face.Names[0].ClipText = true;
            face.Root.AddChild(face.Names[0]);
            return Finish(face, 84f);
        }

        // all four in one glass
        private Face BuildAll(Kind kind)
        {
            Face face = Start(null, 4);
            face.Four = true;
            face.Look = (Kind)(-1);
            face.Counts = new Label[4];
            for (int i = 0; i < 4; i++)
            {
                float y = 20f + i * 34f;
                face.Meters[i] = new VegetaBarMeter { Left = 438f, Wide = 128f, Top = y + 34f * 0.24f, Bottom = y + 34f * 0.76f, Slant = 5f, Size = 0.5f, Across = 140f, Blocks = Blocks(face, null) };
                face.Meters[i].Shift = new Vector2(2f - 438f, 1f - face.Meters[i].Top);
                face.Names[i] = Words("", 10, HorizontalAlignment.Left);
                face.Names[i].Position = new Vector2(258f, y + 17f) * K - new Vector2(0f, 15f);
                face.Names[i].Size = new Vector2(176f * K, 30f);
                face.Root.AddChild(face.Names[i]);
                face.Counts[i] = Words("", Mathf.RoundToInt(19f * K), HorizontalAlignment.Right);
                face.Counts[i].Position = new Vector2(568f, y + 17f) * K - new Vector2(0f, 15f);
                face.Counts[i].Size = new Vector2(60f * K, 30f);
                face.Root.AddChild(face.Counts[i]);
            }
            return Finish(face, 85f);
        }

        // its colour follows the active meter, and its first line is the Destroyer's while he is in Ultra Ego or the Destroyer
        private void Dress(Face face, Kind kind, Kind first)
        {
            if (face.Look == kind && face.Shows[0] == first) { return; }
            bool names = face.Look == (Kind)(-1) || face.Shows[0] != first;
            face.Look = kind;
            face.Under.Texture = Load("bar_four_" + kind.ToString().ToLowerInvariant() + "_back");
            int size = Mathf.RoundToInt(17f * K);
            for (int i = 0; i < 4; i++)
            {
                Kind row = i == 0 ? first : Rows[i];
                if (names)
                {
                    bool other = face.Shows[i] != row || face.Meters[i].Blocks.Texture == null;
                    face.Shows[i] = row;
                    face.Names[i].Text = NameOf(row);
                    face.Counts[i].AddThemeColorOverride("font_color", TintOf(row));
                    face.Meters[i].Light = LightOf(row);
                    face.Meters[i].Full = Full(row);
                    face.Meters[i].Blocks.Texture = Load("bar_four_" + row.ToString().ToLowerInvariant() + "_row");
                    if (other) { face.Meters[i].Set(Count(_me, row)); face.Written = -1; }
                    Font font = face.Names[i].GetThemeFont("font");
                    while (font != null && size > 6 && font.GetStringSize(face.Names[i].Text, HorizontalAlignment.Left, -1f, size).X > 172f * K) { size--; }
                }
                face.Names[i].AddThemeColorOverride("font_color", row == kind ? Colors.White : Color.Color8(206, 206, 220));
            }
            if (names) { foreach (Label name in face.Names) { name.AddThemeFontSizeOverride("font_size", size); } }
        }

        private static Face Start(Texture2D back, int lines)
        {
            Face face = new Face { Meters = new VegetaBarMeter[lines], Shows = new Kind[lines], Names = new Label[lines] };
            face.Root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, Size = new Vector2(Wide, High) };
            face.Under = Picture(back);
            face.Under.Size = new Vector2(Wide, High);
            face.Root.AddChild(face.Under);
            return face;
        }

        private static Polygon2D Blocks(Face face, Texture2D texture)
        {
            Polygon2D blocks = new Polygon2D { Texture = texture, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, Visible = false };
            face.Root.AddChild(blocks);
            return blocks;
        }

        // the orb with what is lost each turn, the word under the number, and the light over it all
        private Face Finish(Face face, float middle)
        {
            const float orb = 58f * (1f + 80f / 256f);      // the light round the ball reaches past its edge
            face.Orb = Picture(ResourceLoader.Exists(Orb, "") ? ResourceLoader.Load<Texture2D>(Orb, null, ResourceLoader.CacheMode.Reuse) : null);
            face.Orb.Size = new Vector2(orb, orb) * K;
            face.Orb.Position = new Vector2(204f - orb * 0.5f, middle - orb * 0.5f) * K;
            face.Orb.Visible = false;
            face.Root.AddChild(face.Orb);
            face.Cost = InOrb(face, 29f, middle - 9f);
            face.Ki = InOrb(face, 21f, middle + 15f);
            face.Ki.Text = Own(KiWords);
            face.Light = new Node2D { Material = VegetaFxKit.Additive() };
            face.Light.Draw += () => _light.Draw(face.Light);
            face.Root.AddChild(face.Light);
            _root.AddChild(face.Root);
            _root.MoveChild(face.Root, _scan.Look.GetIndex());      // over the strip and the folded ear piece, under the buttons
            return face;
        }

        private static Label InOrb(Face face, float size, float y)
        {
            Label label = Words("", Mathf.RoundToInt(size * K), HorizontalAlignment.Center);
            label.AddThemeColorOverride("font_outline_color", Color.Color8(24, 14, 40));
            label.AddThemeConstantOverride("outline_size", 5);
            label.Size = new Vector2(60f, 30f);
            label.Position = new Vector2(203f, y) * K - new Vector2(30f, 15f);
            label.Visible = false;
            face.Root.AddChild(label);
            return label;
        }

        // white words in the game's own font for the language, as on the sound button
        internal static Label Words(string text, int size, HorizontalAlignment side)
        {
            Label label = new Label { Text = text ?? "", MouseFilter = Control.MouseFilterEnum.Ignore, HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Center };
            Label look = NRun.Instance == null || NRun.Instance.GlobalUi == null || NRun.Instance.GlobalUi.TopBar == null ? null : NRun.Instance.GlobalUi.TopBar.GetNodeOrNull<Label>("%TimerLabel");
            Font font = look == null ? null : look.GetThemeFont("font");
            if (font != null) { label.AddThemeFontOverride("font", font); }
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", Colors.White);
            return label;
        }

        private static TextureRect Picture(Texture2D texture)
        {
            return new TextureRect
            {
                Texture = texture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
        }

        private static Texture2D Load(string name)
        {
            string path = Dir + name + ".png";
            return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
        }
    }
}
