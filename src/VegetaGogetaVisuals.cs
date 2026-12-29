using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
    // Gogeta's look: while Metamoran Fusion lasts, Vegeta's standing picture and every pose (attack, hurt, Galick Gun) is Gogeta's
    // one sprite.
    public static class VegetaGogetaVisuals
    {
        public const string GogetaPath = "res://Vegeta/Images/Charui/vegeta_combat_model_gogeta.png";
        private const string EvolvedPath = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved.png";
        private const string BluePath = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue.png";

        // Super Saiyan Gogeta's sprite while he has that form; both sprites carry the halo
        public const string SuperSaiyanPath = "res://Vegeta/Images/Charui/vegeta_combat_model_gogeta_super_saiyan.png";

        // Super Saiyan 4 Gogeta's and Gogeta Blue's sprites
        public const string SuperSaiyan4Path = "res://Vegeta/Images/Charui/vegeta_combat_model_gogeta_super_saiyan_4.png";
        public const string BlueGogetaPath = "res://Vegeta/Images/Charui/vegeta_combat_model_gogeta_blue.png";

        public const string VegitoPath = "res://Vegeta/Images/Charui/vegeta_combat_model_vegito.png";
        public const string VegitoSuperSaiyanPath = "res://Vegeta/Images/Charui/vegeta_combat_model_vegito_super_saiyan.png";
        public const string VegitoSuperSaiyan4Path = "res://Vegeta/Images/Charui/vegeta_combat_model_vegito_super_saiyan_4.png";
        public const string VegitoBluePath = "res://Vegeta/Images/Charui/vegeta_combat_model_vegito_blue.png";

        private static string Vegito(Creature c)
        {
            if (c.HasPower<VegetaSuperSaiyan4GogetaPower>() && ResourceLoader.Exists(VegitoSuperSaiyan4Path, "")) { return VegitoSuperSaiyan4Path; }
            if (c.HasPower<VegetaGogetaBluePower>() && ResourceLoader.Exists(VegitoBluePath, "")) { return VegitoBluePath; }
            if (c.HasPower<VegetaSuperSaiyanGogetaPower>() && ResourceLoader.Exists(VegitoSuperSaiyanPath, "")) { return VegitoSuperSaiyanPath; }
            return ResourceLoader.Exists(VegitoPath, "") ? VegitoPath : null;
        }

        private static string Gogeta(Creature c)
        {
            if (c == null || c.IsDead || !VegetaGogetaPower.IsFused(c) || !VegetaSpriteChooser.IsVegeta(c)) { return null; }
            if (VegetaGogetaPower.IsVegito(c)) { return Vegito(c); }
            if (c.HasPower<VegetaSuperSaiyan4GogetaPower>() && ResourceLoader.Exists(SuperSaiyan4Path, "")) { return SuperSaiyan4Path; }
            if (c.HasPower<VegetaGogetaBluePower>() && ResourceLoader.Exists(BlueGogetaPath, "")) { return BlueGogetaPath; }
            if (c.HasPower<VegetaSuperSaiyanGogetaPower>() && ResourceLoader.Exists(SuperSaiyanPath, "")) { return SuperSaiyanPath; }
            return ResourceLoader.Exists(GogetaPath, "") ? GogetaPath : null;
        }

        public static readonly string[] KameNames = { "charge", "fire" };   // Big Bang / Final Shine Kamehameha (SSJ4)
        public static readonly string[] ShineNames = { "spread" };          // Final Shine Kamehameha: both arms stretched out
        public static readonly string[] StardustNames = { "palm" };         // Stardust Breaker: the raised open hand
        private static readonly System.Collections.Generic.Dictionary<string, Texture2D> s_warm = new System.Collections.Generic.Dictionary<string, Texture2D>();
        private static readonly System.Collections.Generic.HashSet<string> s_warmSet = new System.Collections.Generic.HashSet<string>();
        private static readonly System.Collections.Generic.HashSet<string> s_warmPending = new System.Collections.Generic.HashSet<string>();
        private static string s_warmLook;

        public static void WarmMoves(Creature c)
        {
            try
            {
                if (c == null || c.IsDead || !VegetaGogetaPower.IsFused(c) || VegetaGogetaPower.IsVegito(c)) { return; }
                string g = Gogeta(c);
                if (g == null) { return; }
                string look = Prefix(g);
                if (look == s_warmLook) { return; }
                s_warmLook = look;
                s_warm.Clear();
                s_warmSet.Clear();
                string pre = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_" + look;
                AddSet(pre + "rv_", VegetaMod.VegetaCode.Cards.Token.VegetaGogetaRisingVortex.PoseNames);
                AddSet(pre + "keepup_", VegetaMod.VegetaCode.Cards.Token.VegetaGogetaKeepUp.PoseNames);
                AddSet(pre + "it_", VegetaMod.VegetaCode.Cards.Token.VegetaGogetaInstantTransmission.PoseNames);
                AddSet(pre + "me_", VegetaMod.VegetaCode.Cards.Token.VegetaGogetaMeteorExplosion.OwnPoseNames);
                AddSet(pre + "kame_", KameNames);
                AddSet(pre + "fsk_", ShineNames);
                AddSet(pre + "sb_", StardustNames);
                if (g == BlueGogetaPath) { foreach (string p in VegetaMod.VegetaCode.Cards.Token.VegetaGogetaLimitUltraKamehameha.PicturePaths()) { s_warmSet.Add(p); } }
                foreach (string path in s_warmSet)
                {
                    if (s_warmPending.Contains(path) || !ResourceLoader.Exists(path, "")) { continue; }
                    if (ResourceLoader.LoadThreadedRequest(path, "", false, ResourceLoader.CacheMode.Reuse) == Error.Ok) { s_warmPending.Add(path); }
                }
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null && s_warmPending.Count > 0) { WarmPoll(tree); }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGogetaVisuals"); }
        }

        private static void AddSet(string pre, string[] names)
        {
            foreach (string n in names) { s_warmSet.Add(pre + n + ".png"); }
        }

        // claims the finished loads (Godot keeps an unclaimed threaded load forever) and holds those of his current look
        private static void WarmPoll(SceneTree tree)
        {
            tree.CreateTimer(0.2, true, false, true).Timeout += delegate
            {
                try
                {
                    foreach (string path in new System.Collections.Generic.List<string>(s_warmPending))
                    {
                        ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(path);
                        if (status == ResourceLoader.ThreadLoadStatus.InProgress) { continue; }
                        s_warmPending.Remove(path);
                        if (status != ResourceLoader.ThreadLoadStatus.Loaded) { continue; }
                        Texture2D tex = ResourceLoader.LoadThreadedGet(path) as Texture2D;
                        if (tex != null && s_warmSet.Contains(path)) { s_warm[path] = tex; }
                    }
                    if (s_warmPending.Count > 0) { WarmPoll(tree); }
                }
                catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGogetaVisuals"); }
            };
        }

        // the game resets the fight (VegetaFightReset): his move pictures are let go; a load still in flight is claimed by WarmPoll and
        // dropped (no longer in s_warmSet)
        public static void ForgetFights() { s_warm.Clear(); s_warmSet.Clear(); s_warmLook = null; }

        public static string ModelPath(Creature creature)
        {
            string g = Gogeta(creature);
            if (g != null) { return g; }
            string ape = VegetaGreatApeVisuals.ModelPath(creature);
            if (ape != null) { return ape; }
            if (!VegetaSuperSaiyanBlueEvolvedPower.IsEvolved(creature) || !ResourceLoader.Exists(EvolvedPath, "")) { return null; }
            return EvolvedPath;
        }

        // his block: <standing>_block_pose.png (arms crossed) led in by <prefix>block_1_up / block_2_cross and out by
        // <prefix>block_4_guard (VegetaFrames.GogetaPunch).
        public const string BlockSuffix = "_block_pose";

        private static string Prefix(string standing)
        {
            if (standing == VegitoSuperSaiyan4Path) { return "vegito_ssj4_"; }
            if (standing == VegitoBluePath) { return "vegito_blue_"; }
            if (standing == VegitoSuperSaiyanPath) { return "vegito_ssj_"; }
            if (standing == VegitoPath) { return "vegito_"; }
            if (standing == SuperSaiyan4Path) { return "gogeta_ssj4_"; }
            if (standing == BlueGogetaPath) { return "gogeta_blue_"; }
            if (standing == SuperSaiyanPath) { return "gogeta_ssj_"; }
            return "gogeta_";
        }

        // the four block pictures for his current form (fists up, arms crossing, arms crossed, guard), or null (not fused / missing)
        public static Texture2D[] BlockFrames(Creature c)
        {
            string g = Gogeta(c);
            if (g == null) { return null; }
            string pre = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_" + Prefix(g);
            string[] paths = new string[4];
            paths[0] = pre + "block_1_up.png"; paths[1] = pre + "block_2_cross.png";
            paths[2] = g.Substring(0, g.Length - 4) + BlockSuffix + ".png"; paths[3] = pre + "block_4_guard.png";
            Texture2D[] tex = new Texture2D[4];
            for (int i = 0; i < 4; i++)
            {
                if (!ResourceLoader.Exists(paths[i], "")) { return null; }
                tex[i] = Frame(paths[i]);
            }
            return tex;
        }

        // his punch pictures for his current form: guard, wind-up, coil, the extended jab (his strike picture), recovery; or null.
        // Used by Punisher Drive's afterimages and Stardust Breaker's throw / crush.
        public static Texture2D[] PunchFrames(Creature c)
        {
            string g = Gogeta(c);
            if (g == null) { return null; }
            string pre = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_" + Prefix(g);
            string[] paths = new string[5];
            paths[0] = pre + "strike_1_guard.png"; paths[1] = pre + "strike_2_windup.png"; paths[2] = pre + "strike_3_coil.png";
            paths[3] = g.Substring(0, g.Length - 4) + "_attack_pose.png"; paths[4] = pre + "strike_5_recovery.png";
            Texture2D[] tex = new Texture2D[5];
            for (int i = 0; i < 5; i++)
            {
                if (!ResourceLoader.Exists(paths[i], "")) { return null; }
                tex[i] = Frame(paths[i]);
            }
            return tex;
        }

        // a move's own pictures for his current form: vegeta_combat_model_frame_<prefix><move>_<name>.png for each name, or null if
        // any is missing
        public static Texture2D[] MoveFrames(Creature c, string move, string[] names)
        {
            string g = Gogeta(c);
            if (g == null || names == null) { return null; }
            string pre = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_" + Prefix(g) + move + "_";
            Texture2D[] tex = new Texture2D[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = pre + names[i] + ".png";
                if (!ResourceLoader.Exists(path, "")) { return null; }
                tex[i] = Frame(path);
            }
            return tex;
        }

        // his real sprite takes the block pose for <hold> s (the frame system adds the lead-in / lead-out frames)
        public static void Block(Creature c, float hold)
        {
            try
            {
                string g = Gogeta(c);
                if (g == null) { return; }
                string pose = g.Substring(0, g.Length - 4) + BlockSuffix + ".png";
                if (!ResourceLoader.Exists(pose, "")) { return; }
                MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom room = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance;
                MegaCrit.Sts2.Core.Nodes.Combat.NCreature node = room == null ? null : room.GetCreatureNode(c);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                if (model == null) { return; }
                VegetaMod.VegetaCode.Presentation.VegetaHakaiVfx.SwapPose(c, model, pose, hold);
            }
            catch (System.Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta block pose skipped: " + ex.Message);
            }
        }

        // the preloader's copy when it has one, else a cached load as before

        private static Texture2D Frame(string path)
        {
            Texture2D tex = null;
            try
            {
                tex = VegetaMod.VegetaCode.Presentation.VegetaFrames.Cached(path);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGogetaVisuals"); tex = null; }
            return tex ?? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
        }

        public static string PosePath(Creature creature, string suffix)
        {
            string g = Gogeta(creature);
            // every Gogeta form's strike picture is its standing picture's name + "_attack_pose" hurt too: <standing>_hurt_pose.png
            if (g != null && (suffix == "_attack_pose" || suffix == "_hurt_pose" || suffix == BlockSuffix))
            {
                string pose = g.Substring(0, g.Length - 4) + suffix + ".png";
                if (ResourceLoader.Exists(pose, "")) { return pose; }
            }
            if (g != null) { return g; }
            string ape = VegetaGreatApeVisuals.PosePath(creature, suffix);
            if (ape != null) { return ape; }
            if (!VegetaSuperSaiyanBlueEvolvedPower.IsEvolved(creature)) { return null; }
            string evolved = EvolvedPath.Substring(0, EvolvedPath.Length - 4) + suffix + ".png";
            if (ResourceLoader.Exists(evolved, "")) { return evolved; }
            string blue = BluePath.Substring(0, BluePath.Length - 4) + suffix + ".png";
            return ResourceLoader.Exists(blue, "") ? blue : null;
        }
    }
}
