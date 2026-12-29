using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Events;

namespace VegetaMod.VegetaCode.Patches
{
    // Vegeta event pictures on wide screens: the game draws the portrait in a fixed 2560x1200 box (keep aspect, centred, x1.04), so
    // on ultrawide the Shenron picture's blurred padding shows at the sides and the 1920-wide pictures stop short of the edges.
    [HarmonyPatch(typeof(NEventLayout), "SetPortrait")]
    public static class VegetaEventPortraitPatch
    {
        private const string Prefix = "res://images/events/vegeta";
        private const string Shenron = "res://images/events/vegeta_shenron_dragon_ritual.png";
        private static readonly FieldInfo PortraitField = VegetaGameInternals.EventLayoutPortrait;
        // portrait instance id -> its original layout (anchors, offsets, scale, pivot, stretch, expand)
        private static readonly Dictionary<ulong, float[]> s_orig = new Dictionary<ulong, float[]>();
        private static readonly Dictionary<ulong, Vector2> s_content = new Dictionary<ulong, Vector2>();
        private static readonly HashSet<ulong> s_hooked = new HashSet<ulong>();
        private static readonly Dictionary<string, float> TextAt = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
        {
            { Prefix + "_elder_kai.png", 0.225f },
            { Prefix + "_memories_of_cruelty.png", 0.225f },
            { Prefix + "_badman.png", 0.465f },
            { Prefix + "mod-cell_games.png", 0.565f }
        };
        private static readonly Dictionary<ulong, float> s_text = new Dictionary<ulong, float>();

        public static void Postfix(NEventLayout __instance, Texture2D portrait)
        {
            try
            {
                TextureRect rect = (PortraitField != null) ? PortraitField.GetValue(__instance) as TextureRect : null;
                if (rect == null || portrait == null)
                {
                    return;
                }
                ulong id = rect.GetInstanceId();
                string path = portrait.ResourcePath ?? "";
                if (!path.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                {
                    Restore(rect);
                    return;
                }
                if (!s_orig.ContainsKey(id))
                {
                    s_orig[id] = new float[] { rect.AnchorLeft, rect.AnchorTop, rect.AnchorRight, rect.AnchorBottom, rect.OffsetLeft, rect.OffsetTop, rect.OffsetRight, rect.OffsetBottom, rect.Scale.X, rect.Scale.Y, rect.PivotOffset.X, rect.PivotOffset.Y, (float)(int)rect.StretchMode, (float)(int)rect.ExpandMode };
                }
                Texture2D tex = portrait;
                if (string.Equals(path, Shenron, StringComparison.OrdinalIgnoreCase) && portrait.GetWidth() == 2560 && portrait.GetHeight() == 1200)
                {
                    AtlasTexture crop = new AtlasTexture();
                    crop.Atlas = portrait;
                    crop.Region = new Rect2(320f, 60f, 1920f, 1080f);
                    tex = crop;
                }
                rect.Texture = tex;
                s_content[id] = new Vector2(tex.GetWidth(), tex.GetHeight());
                float column;
                if (TextAt.TryGetValue(path, out column)) { s_text[id] = column; }
                else if (s_text.Remove(id)) { PlaceText(rect.GetParent() as Control, null, 0f, 0f); }
                Control parent = rect.GetParent() as Control;
                if (parent != null && !s_hooked.Contains(id))
                {
                    s_hooked.Add(id);
                    parent.Resized += delegate { Fit(rect); };
                    rect.TreeExiting += delegate { Forget(id); };
                }
                Fit(rect);
                Callable.From(new Action(delegate { Fit(rect); })).CallDeferred();
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] event picture fit skipped: " + ex.Message);
            }
        }

        private static void Fit(TextureRect rect)
        {
            try
            {
                if (rect == null || !GodotObject.IsInstanceValid(rect) || !rect.IsInsideTree())
                {
                    return;
                }
                ulong id = rect.GetInstanceId();
                Vector2 content;
                if (!s_content.TryGetValue(id, out content) || content.X < 1f || content.Y < 1f)
                {
                    return;
                }
                Control parent = rect.GetParent() as Control;
                Vector2 view = rect.GetViewportRect().Size;
                if (parent == null || view.X < 1f || view.Y < 1f)
                {
                    return;
                }
                float s = Math.Max(view.X / content.X, view.Y / content.Y);
                Vector2 size = content * s;
                // the screen's top-left in the parent's coordinates (the layout sits 39 px above the screen)
                Vector2 origin = parent.GetGlobalTransformWithCanvas().AffineInverse() * Vector2.Zero;
                rect.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
                rect.StretchMode = TextureRect.StretchModeEnum.Scale;
                rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                rect.Scale = Vector2.One;
                rect.PivotOffset = Vector2.Zero;
                rect.Position = origin + (view - size) * 0.5f;
                rect.Size = size;
                float at;
                if (s_text.TryGetValue(id, out at)) { PlaceText(parent, at, rect.Position.X, size.X); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] event picture fit failed: " + ex.Message);
            }
        }

        // the column the game centres at 362 right of the middle, 800 wide; null = back to that
        private static void PlaceText(Control layout, float? at, float left, float width)
        {
            Control column = layout == null ? null : layout.GetNodeOrNull<Control>("VBoxContainer");
            if (column == null) { return; }
            float middle = 362f;
            if (at != null)
            {
                float half = layout.Size.X * 0.5f, room = half - 400f - 28f;
                middle = Mathf.Clamp(left + at.Value * width - half, -room, room);
            }
            column.OffsetLeft = middle - 400f;
            column.OffsetRight = middle + 400f;
            foreach (string name in new[] { "%Title", "%EventDescription" })      // a dark edge round the letters: these pictures are bright
            {
                Control words = layout.GetNodeOrNull<Control>(name);
                if (words == null) { continue; }
                if (at == null)
                {
                    words.RemoveThemeConstantOverride("outline_size");
                    words.RemoveThemeColorOverride("font_outline_color");
                    continue;
                }
                words.AddThemeConstantOverride("outline_size", 6);
                words.AddThemeColorOverride("font_outline_color", new Color(0.06f, 0.05f, 0.12f, 0.9f));
            }
        }

        private static void Restore(TextureRect rect)
        {
            ulong id = rect.GetInstanceId();
            if (s_text.Remove(id)) { PlaceText(rect.GetParent() as Control, null, 0f, 0f); }
            s_content.Remove(id);
            float[] o;
            if (!s_orig.TryGetValue(id, out o))
            {
                return;
            }
            s_orig.Remove(id);
            rect.AnchorLeft = o[0];
            rect.AnchorTop = o[1];
            rect.AnchorRight = o[2];
            rect.AnchorBottom = o[3];
            rect.OffsetLeft = o[4];
            rect.OffsetTop = o[5];
            rect.OffsetRight = o[6];
            rect.OffsetBottom = o[7];
            rect.Scale = new Vector2(o[8], o[9]);
            rect.PivotOffset = new Vector2(o[10], o[11]);
            rect.StretchMode = (TextureRect.StretchModeEnum)(int)o[12];
            rect.ExpandMode = (TextureRect.ExpandModeEnum)(int)o[13];
        }

        private static void Forget(ulong id)
        {
            s_orig.Remove(id);
            s_content.Remove(id);
            s_hooked.Remove(id);
            s_text.Remove(id);
        }
    }
}
