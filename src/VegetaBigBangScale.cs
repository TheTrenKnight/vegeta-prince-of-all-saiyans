using System;
using Godot;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Big Bang Attack 1.6x.
    public static class VegetaBigBangScale
    {
        public const float BigBangSize = 1.6f;
        private static readonly StringName MetaKey = new StringName("vegeta_big_bang_size");

        public static float BigBangScale(float value, Color? tint)
        {
            return tint.HasValue ? value : value * BigBangSize;
        }

        public static void TagHolder(Node2D holder, Color? tint)
        {
            if (holder != null)
            {
                Variant size = tint.HasValue ? 1f : BigBangSize;
                holder.SetMeta(MetaKey, size);
            }
        }

        public static float BurstScale(float value, Node2D holder)
        {
            try
            {
                if (holder != null && GodotObject.IsInstanceValid(holder) && holder.HasMeta(MetaKey))
                {
                    return value * holder.GetMeta(MetaKey).AsSingle();
                }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaBigBangScale");
            }
            return value;
        }
    }
}
