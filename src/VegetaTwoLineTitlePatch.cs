using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;

namespace VegetaMod.VegetaCode.Patches
{
    // "Does a machine like yourself ever experience fear?" is 52 characters. The game's title label (MegaLabel, a
    // 210x54 box, font 26 down to 8) fits a title as ONE line, so that name came out at about size 9; and with the
    // label's own word wrap its fitting prefers a bigger font that wraps into three lines. This hook, for that card
    // only, shows the name as two lines split at the space nearest the middle, at the largest size where both lines
    // fit the box. The card's Title itself stays a normal single line (tooltips, run history, text lists).
    // Card nodes are reused, so a label the hook changed is handed back to the game's own sizing as soon as it
    // shows any other card.
    [HarmonyPatch(typeof(NCard), "UpdateTitleLabel")]
    public static class VegetaTwoLineTitlePatch
    {
        private sealed class Marker { }
        private static readonly ConditionalWeakTable<MegaLabel, Marker> Changed = new ConditionalWeakTable<MegaLabel, Marker>();
        private static FieldInfo _lastSetSize;

        public static void Postfix(NCard __instance)
        {
            try
            {
                MegaLabel label = __instance.GetNodeOrNull<MegaLabel>("%TitleLabel");
                if (label == null)
                {
                    return;
                }
                CardModel model = __instance.Model;
                string shown = label.Text;
                Marker marker;
                bool wasChanged = Changed.TryGetValue(label, out marker);
                // only when the real name is on the label (not the "unknown card" / "locked" placeholders)
                bool wanted = model is VegetaExperienceFear && shown != null && shown == model.Title && shown.IndexOf(' ') > 0;
                if (!wanted)
                {
                    if (wasChanged)
                    {
                        Changed.Remove(label);
                        GiveBack(label, shown);
                    }
                    return;
                }
                string split = SplitInTwo(shown);
                Font font = label.GetThemeFont("font");
                if (font == null)
                {
                    return;
                }
                Vector2 box = label.Size;
                float spacing = label.GetThemeConstant("line_spacing");
                string[] lines = split.Split('\n');
                int size = Math.Min(label.MaxFontSize, 26);
                int min = Math.Max(label.MinFontSize, 8);
                while (size > min && !Fits(font, lines, size, spacing, box))
                {
                    size--;
                }
                label.AutoSizeEnabled = false;
                label.Text = split;
                label.AddThemeFontSizeOverride("font_size", size);
                if (!wasChanged)
                {
                    Changed.Add(label, new Marker());
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] two-line title skipped: " + ex.Message);
            }
        }

        private static bool Fits(Font font, string[] lines, int size, float spacing, Vector2 box)
        {
            float height = 0f;
            for (int i = 0; i < lines.Length; i++)
            {
                Vector2 s = font.GetStringSize(lines[i], HorizontalAlignment.Left, -1f, size);
                if (s.X > box.X)
                {
                    return false;
                }
                height += font.GetHeight(size);
            }
            height += spacing * (lines.Length - 1);
            return height <= box.Y;
        }

        // the space nearest the middle: "Does a machine like yourself" / "ever experience fear?"
        private static string SplitInTwo(string title)
        {
            int mid = title.Length / 2;
            int best = -1;
            for (int i = 0; i < title.Length; i++)
            {
                if (title[i] == ' ' && (best < 0 || Math.Abs(i - mid) < Math.Abs(best - mid)))
                {
                    best = i;
                }
            }
            return best < 0 ? title : title.Substring(0, best) + "\n" + title.Substring(best + 1);
        }

        // back to the game's own fitting: auto-size on, its cached size forgotten, and the text set again so it re-fits
        private static void GiveBack(MegaLabel label, string text)
        {
            label.AutoSizeEnabled = true;
            if (_lastSetSize == null)
            {
                _lastSetSize = VegetaGameInternals.MegaLabelLastSetSize;
            }
            if (_lastSetSize != null)
            {
                _lastSetSize.SetValue(label, 0);
            }
            label.Text = "";
            label.SetTextAutoSize(text ?? "");
        }
    }
}
