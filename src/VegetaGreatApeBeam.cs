using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
    // Great Ape Galick Gun: no separate pose art.
    public static class VegetaGreatApeBeam
    {
        // the open mouth on the 2048 Great Ape idle canvas (unflipped)
        public static readonly Vector2 Mouth = new Vector2(1480f, 235f);

        public static readonly Vector2 Palm = new Vector2(1480f, 1180f);

        private const string ThrowPose = "res://Vegeta/Images/Charui/vegeta_combat_model_great_ape_attack_pose.png";

        public static bool TryMouthOrigin(Sprite2D staticModel, Creature caster, out Vector2 origin)
        {
            origin = Vector2.Zero;
            if (staticModel == null || caster == null || caster.IsDead || !caster.HasPower<VegetaGreatApePower>())
            {
                return false;
            }
            float dir = staticModel.FlipH ? -1f : 1f;
            Vector2 at = VegetaMod.VegetaCode.Presentation.VegetaFrames.ShownPath(staticModel) == ThrowPose ? Palm : Mouth;
            origin = staticModel.ToGlobal(new Vector2((at.X - 1024f) * dir, at.Y - 1024f));
            return true;
        }
    }
}
