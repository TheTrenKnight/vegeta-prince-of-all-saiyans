using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Patches
{
    // Relic flash above his hair.
    // The game puts a relic's flash (NRelicFlashVfx) at the top of the creature's hitbox, which on Vegeta, Gogeta and Vegito is
    // about face height, so the Saiyan Scouter's icon landed on his head. After the game's own _Ready (position + rise / grow / fade
    // tweens, all unchanged) this moves the three icon copies up so the icon's visible bottom sits Gap units above the top of the
    // picture he shows right now - his StaticModel sprite's topmost visible row - so it follows each form (SSJ3 hair, the Great Ape,
    // the fusions). It only ever raises the icon, and only for Vegeta's creature; other characters' flashes are untouched. Visible
    // rows are cached per texture.
    [HarmonyPatch(typeof(NRelicFlashVfx), "_Ready")]
    public static class VegetaRelicFlashHeight
    {
        private const float Gap = 8f;

        private static readonly Dictionary<ulong, float> s_topRow = new Dictionary<ulong, float>();     // texture -> first visible row / height
        private static readonly Dictionary<ulong, float> s_bottomRow = new Dictionary<ulong, float>();  // icon -> last visible row / height

        public static void Postfix(NRelicFlashVfx __instance)
        {
            try
            {
                Creature target = VegetaGameInternals.Get<Creature>(VegetaGameInternals.RelicFlashTarget, __instance);
                RelicModel relic = VegetaGameInternals.Get<RelicModel>(VegetaGameInternals.RelicFlashRelic, __instance);
                if (target == null || relic == null || !VegetaFxKit.IsVegeta(target)) { return; }
                NCreature node = VegetaFxKit.NodeOf(target);
                Sprite2D model = VegetaFxKit.ModelOf(node);
                if (model == null || !GodotObject.IsInstanceValid(model) || model.Texture == null || model.Hframes * model.Vframes > 1) { return; }
                float top;
                if (!VisibleTop(model, out top)) { return; }
                TextureRect icon = __instance.GetNodeOrNull<TextureRect>(new NodePath("Image1"));
                if (icon == null) { return; }
                float bottom = IconBottom(relic.Icon);
                // the icon at full size (1.25) about its centre: its box runs from anchor - 112.5 to anchor + 12.5 (100 x 100,
                // bottom on the anchor); its visible bottom is that far down the box.
                float scaleY = Math.Abs(__instance.GetGlobalTransform().Scale.Y);
                if (scaleY < 0.0001f) { return; }
                float iconBottom = node.GetTopOfHitbox().Y + (-112.5f + 125f * bottom) * scaleY;
                float lift = iconBottom - (top - Gap);
                if (lift <= 0f) { return; }
                float dy = lift / scaleY;
                foreach (string name in new[] { "Image1", "Image2", "Image3" })
                {
                    TextureRect r = __instance.GetNodeOrNull<TextureRect>(new NodePath(name));
                    if (r != null) { r.Position = r.Position - new Vector2(0f, dy); }
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] relic flash height skipped: " + ex.Message);
            }
        }

        // global Y of the topmost visible row of the picture the sprite shows
        private static bool VisibleTop(Sprite2D model, out float y)
        {
            y = 0f;
            Texture2D tex = model.Texture;
            Rect2 src = model.RegionEnabled ? model.RegionRect : new Rect2(Vector2.Zero, tex.GetSize());
            ulong key = tex.GetInstanceId() ^ ((ulong)(uint)src.Position.GetHashCode() << 32) ^ (ulong)(uint)src.Size.GetHashCode();
            float frac;
            if (!s_topRow.TryGetValue(key, out frac))
            {
                Image img = tex.GetImage();
                if (img == null || img.IsEmpty()) { return false; }
                if (img.IsCompressed()) { img.Decompress(); }
                if (model.RegionEnabled) { img = img.GetRegion(new Rect2I((Vector2I)src.Position, (Vector2I)src.Size)); }
                Rect2I used = img.GetUsedRect();
                if (used.Size.Y <= 0 || img.GetHeight() <= 0) { return false; }
                frac = (float)used.Position.Y / img.GetHeight();
                s_topRow[key] = frac;
            }
            Rect2 rect = model.GetRect();
            Vector2 local = new Vector2(rect.GetCenter().X, rect.Position.Y + rect.Size.Y * frac);
            if (model.FlipV) { local.Y = rect.End.Y - rect.Size.Y * frac; }
            y = model.ToGlobal(local).Y;
            return true;
        }

        private static float IconBottom(Texture2D icon)
        {
            if (icon == null) { return 1f; }
            ulong key = icon.GetInstanceId();
            float frac;
            if (s_bottomRow.TryGetValue(key, out frac)) { return frac; }
            frac = 1f;
            AtlasTexture atlas = icon as AtlasTexture;
            if (atlas != null)
            {
                Image sheet = SheetOf(atlas.Atlas);
                Rect2I region = (Rect2I)atlas.Region;
                if (sheet != null && region.Size.Y > 0 && icon.GetHeight() > 0 && new Rect2I(Vector2I.Zero, sheet.GetSize()).Encloses(region))
                {
                    Rect2I used = sheet.GetRegion(region).GetUsedRect();
                    if (used.Size.Y > 0) { frac = (atlas.Margin.Position.Y + used.Position.Y + used.Size.Y) / icon.GetHeight(); }
                }
            }
            else
            {
                Image img = icon.GetImage();
                if (img != null && !img.IsEmpty())
                {
                    if (img.IsCompressed()) { img.Decompress(); }
                    Rect2I used = img.GetUsedRect();
                    if (used.Size.Y > 0 && img.GetHeight() > 0) { frac = (float)(used.Position.Y + used.Size.Y) / img.GetHeight(); }
                }
            }
            s_bottomRow[key] = frac;
            return frac;
        }

        private static readonly Dictionary<ulong, Image> s_sheets = new Dictionary<ulong, Image>();

        public static void ForgetSheets()
        {
            foreach (Image img in s_sheets.Values) { if (img != null) { img.Dispose(); } }
            s_sheets.Clear();
        }

        private static Image SheetOf(Texture2D sheet)
        {
            if (sheet == null) { return null; }
            ulong key = sheet.GetInstanceId();
            Image img;
            if (s_sheets.TryGetValue(key, out img)) { return img; }
            img = sheet.GetImage();
            if (img != null && !img.IsEmpty() && img.IsCompressed()) { img.Decompress(); }
            if (img != null && (img.IsEmpty() || img.IsCompressed())) { img = null; }
            s_sheets[key] = img;
            return img;
        }
    }
}
