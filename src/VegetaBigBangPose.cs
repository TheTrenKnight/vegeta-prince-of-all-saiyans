using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    // The Great Ape, whose Attack pose is an open hand, keeps that pose.
    public static class VegetaBigBangPose
    {
        public const float Hold = 0.5f;   // until the ball has reached the enemy
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_combat_model", Attack = "_attack_pose.png", End = "_big_bang_pose.png";

        // in front of the open palm, where the ball leaves (2048 canvas)
        internal static readonly Dictionary<string, Vector2> Palms = new Dictionary<string, Vector2>(StringComparer.Ordinal)
        {
            { Dir + End, new Vector2(1955f, 1120f) },
            { Dir + "_majin" + End, new Vector2(1785f, 855f) },
            { Dir + "_super_saiyan_1" + End, new Vector2(1785f, 855f) },
            { Dir + "_super_saiyan_2" + End, new Vector2(1785f, 855f) },
            { Dir + "_ultra_ego" + End, new Vector2(1785f, 855f) },
            { Dir + "_super_vegeta" + End, new Vector2(1984f, 1045f) },
            { Dir + "_super_saiyan_3" + End, new Vector2(1541f, 670f) },
            { Dir + "_super_saiyan_4" + End, new Vector2(1918f, 825f) },
            { Dir + "_super_saiyan_god" + End, new Vector2(1546f, 725f) },
            { Dir + "_super_saiyan_blue" + End, new Vector2(1560f, 1010f) },
            { Dir + "_super_saiyan_blue_evolved" + End, new Vector2(1490f, 970f) },
            { Dir + "_ultra_ego_destroyer" + End, new Vector2(1968f, 835f) }
        };

        public static string For(Creature me)
        {
            string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
            if (string.IsNullOrEmpty(attack) || !attack.EndsWith(Attack, StringComparison.Ordinal)) { return attack; }
            string own = attack.Substring(0, attack.Length - Attack.Length) + End;
            return Palms.ContainsKey(own) && ResourceLoader.Exists(own, "") ? own : attack;
        }
    }
}
