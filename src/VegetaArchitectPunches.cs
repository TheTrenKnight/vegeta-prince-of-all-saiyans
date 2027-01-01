using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Presentation
{
    // Looks only, no sound of ours. The game asks for "Attack" about 0.1 s before each hit lands; the damage and its timing are not
    // touched.
    [HarmonyPatch(typeof(CreatureCmd), "TriggerAnim")]
    internal static class VegetaArchitectPunches
    {
        private const float Near = 300f, Stay = 0.36f, Back = 0.24f;

        // the punch's own wind-up is him standing with his arms folded, which flickered between five quick punches: both fists back (the uppercut's crouch) instead. He is always himself in that
        // room (the game takes his forms off when a fight ends)
        private const string BasePunch = "res://Vegeta/Images/Charui/vegeta_combat_model_attack_pose.png";
        private static readonly string[] BaseLead = { "res://Vegeta/Images/Charui/vegeta_combat_model_frame_uppercut_1_crouch.png", "res://Vegeta/Images/Charui/vegeta_combat_model_frame_strike_3_lunge.png" };

        private sealed class Fight { public VegetaKiScene Scene; public Creature Me; public NCreature Node; public Sprite2D Model; public string Pose; public string[] Lead; public float Far, T, At, Step; public int Shown; public bool Left; }

        private static Fight s_now;

        public static void Prefix(Creature creature, string triggerName, float waitTime)
        {
            if (triggerName != "Attack" || creature == null || !creature.IsPlayer) { return; }
            try
            {
                if (creature.IsDead || !(creature.Player.Character is VegetaMod.VegetaCode.Characters.Vegeta) || !InEnding()) { return; }
                Punch(creature, waitTime);
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaArchitectPunches"); }   // the ending never waits for a picture
        }

        private static bool InEnding()
        {
            RunState run = VegetaRunAndUiHooks.CurrentRun();
            EventRoom room = run == null ? null : run.CurrentRoom as EventRoom;
            return room != null && room.CanonicalEvent is TheArchitect;
        }

        private static void Punch(Creature me, float wait)
        {
            Fight f = s_now;
            if (f != null && f.Me == me && !f.Left && f.Scene != null && f.Scene.Alive) { f.At = f.T; f.Shown = -1; return; }   // the next hit: he is there already
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me), foe = null;
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
            if (model == null || model.Texture == null || room.CombatVfxContainer == null) { return; }
            foreach (NCreature n in room.CreatureNodes) { if (n != null && n.Entity != null && n.Entity.Side == CombatSide.Enemy) { foe = n; break; } }
            if (foe == null) { return; }
            f = new Fight();
            f.Me = me; f.Node = node; f.Model = model; f.Shown = -1; f.Step = Mathf.Max(0.05f, wait);
            f.Pose = VegetaFormVisuals.ResolveAttackPosePath(me);
            f.Lead = f.Pose == BasePunch ? BaseLead : VegetaFrames.LeadIn(f.Pose);
            float unit = VegetaKiScene.Unit(model), side = model.FlipH ? -1f : 1f;
            f.Far = side * Mathf.Max(0f, (foe.VfxSpawnPosition.X - model.ToGlobal(model.GetRect().GetCenter()).X) * side / unit - Near);
            s_now = f;
            f.Scene = VegetaKiScene.Run(room.CombatVfxContainer, model, unit, 6f, false, delegate (VegetaKiScene s, float t) { Frame(f, s, t, side); });
            if (f.Scene == null) { s_now = null; return; }
            f.Scene.After = delegate { if (s_now == f) { s_now = null; } };
        }

        private static void Frame(Fight f, VegetaKiScene s, float t, float side)
        {
            f.T = t;
            float u = t - f.At, leave = f.At + f.Step + Stay;
            if (t >= leave + Back) { s.Stop(); return; }
            if (t >= leave)
            {
                if (!f.Left) { f.Left = true; VegetaPoseHold.Release(f.Model); }   // his arm comes back, and so does he
                s.Move(f.Node, new Vector2(f.Far * (1f - VegetaKiPen.Soft(VegetaKiPen.Win(t, leave, leave + Back))), 0f));
                return;
            }
            // his fist goes back, comes forward and is out just before the hit lands
            int n = f.Lead == null ? 0 : f.Lead.Length, show = n == 0 || u >= f.Step * 0.9f ? n : u >= f.Step * 0.65f ? n - 1 : Mathf.Min(n - 1, (int)(u / (f.Step * 0.65f) * (n - 1)));
            if (show != f.Shown) { f.Shown = show; VegetaPoseHold.Cut(f.Model, show < n ? f.Lead[show] : f.Pose, f.Step + Stay + 0.1f); }
            float pull = VegetaKiPen.Win(u, 0f, f.Step * 0.3f) * (1f - VegetaKiPen.Win(u, f.Step * 0.6f, f.Step * 0.95f));
            float x = f.Far * VegetaKiPen.Out(VegetaKiPen.Win(t, 0f, f.Step)) - (t > f.Step ? side * 34f * pull : 0f);
            s.Move(f.Node, new Vector2(x, 0f));
        }
    }
}
