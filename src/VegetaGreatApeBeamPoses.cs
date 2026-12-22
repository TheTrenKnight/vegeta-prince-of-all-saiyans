using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Great Ape Final Flash / God Final Flash: no human poses in Great Ape.
    public static class VegetaGreatApeBeamPoses
    {
        // the open mouth on the 2048 Great Ape idle canvas (unflipped)
        private static readonly Vector2 Mouth = new Vector2(1385f, 255f);

        private static bool IsApe(Sprite2D model)
        {
            Creature c = CreatureOf(model);
            return c != null && !c.IsDead && c.HasPower<VegetaGreatApePower>() && ResourceLoader.Exists(VegetaGreatApeVisuals.IdlePath, "");
        }

        public static string RaisePoseFor(Sprite2D model)
        {
            return IsApe(model) ? VegetaGreatApeVisuals.IdlePath : VegetaSsj4ShineBeams.RaisePoseFor(model);
        }

        public static string ThrowPoseFor(Sprite2D model)
        {
            return IsApe(model) ? VegetaGreatApeVisuals.IdlePath : VegetaSsj4ShineBeams.ThrowPoseFor(model);
        }

        public static Vector2 ChargeBack(Sprite2D model)
        {
            return IsApe(model) ? Mouth : VegetaSsj4ShineBeams.ChargeBack(model);
        }

        public static Vector2 ChargeFront(Sprite2D model)
        {
            return IsApe(model) ? Mouth : VegetaSsj4ShineBeams.ChargeFront(model);
        }

        public static Vector2 Fire(Sprite2D model)
        {
            return IsApe(model) ? Mouth : VegetaSsj4ShineBeams.Fire(model);
        }

        private static Creature CreatureOf(Node node)
        {
            while (node != null)
            {
                NCreature nc = node as NCreature;
                if (nc != null)
                {
                    return nc.Entity;
                }
                node = node.GetParent();
            }
            return null;
        }
    }
}
