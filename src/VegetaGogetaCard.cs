using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Token
{
    // Gogeta's own cards.
    // Every card of Gogeta's library derives from this: Token rarity (never in rewards or shops), never made by random card
    // generation, and VegetaGogetaPower knows them by this type - they exist only while Metamoran Fusion lasts and are removed from
    // the fight when it breaks. Vegeta's own cards never mix with them.
    public abstract class VegetaGogetaCard : VegetaCard
    {
        public override bool CanBeGeneratedInCombat { get { return false; } }

        // his real sprite hidden while a copy of it does a move.
        // HideSprite starts a safety timer: if the move never calls ShowSprite (SafetyNet s), the sprite is shown again. A finished
        // move clears the timer's claim, so it never touches a sprite something else (the fusion dance / defusion) is holding
        // hidden.
        private const float SafetyNet = 10f;
        private const string HiddenMeta = "vegeta_gogeta_move_hidden";
        private static long s_hideToken;

        private const string CancelledMeta = "vegeta_gogeta_move_cancelled";
        private static readonly Dictionary<ulong, List<Node2D>> s_parts = new Dictionary<ulong, List<Node2D>>();

        protected static void HideSprite(Sprite2D model)
        {
            HideSprite(model, null);
        }

        protected static void HideSprite(Sprite2D model, List<Node2D> parts)
        {
            if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
            if (model.HasMeta(CancelledMeta)) { model.RemoveMeta(CancelledMeta); }
            if (parts != null) { s_parts[model.GetInstanceId()] = parts; }
            long token = ++s_hideToken;
            model.SetMeta(HiddenMeta, token);
            model.Modulate = new Color(model.Modulate.R, model.Modulate.G, model.Modulate.B, 0f);
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null) { return; }
            tree.CreateTimer(SafetyNet, true, false, false).Timeout += delegate
            {
                if (!GodotObject.IsInstanceValid(model) || !model.HasMeta(HiddenMeta) || (long)model.GetMeta(HiddenMeta) != token) { return; }
                model.RemoveMeta(HiddenMeta);
                Unlit(model);
                model.Modulate = new Color(model.Modulate.R, model.Modulate.G, model.Modulate.B, 1f);
                GD.PrintErr("[Vegeta] a Gogeta move never showed his sprite again; shown by the safety net");
            };
        }

        // a move that kept his ki aura lit round its copy of him is over (Final Shine Kamehameha)
        private static void Unlit(Sprite2D model)
        {
            if (model.HasMeta(VegetaMod.VegetaCode.Powers.VegetaFusedAura.KeepMeta)) { model.RemoveMeta(VegetaMod.VegetaCode.Powers.VegetaFusedAura.KeepMeta); }
        }

        protected static void ShowSprite(Sprite2D model)
        {
            if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
            s_parts.Remove(model.GetInstanceId());
            Unlit(model);
            if (model.HasMeta(HiddenMeta)) { model.RemoveMeta(HiddenMeta); }
            if (MoveCancelled(model)) { model.RemoveMeta(CancelledMeta); return; }   // the defusion holds his sprite now
            model.Modulate = new Color(model.Modulate.R, model.Modulate.G, model.Modulate.B, 1f);
        }

        // true once the fusion broke during the running move (Punisher Drive checks it before fading him back in)
        protected static bool MoveCancelled(Sprite2D model)
        {
            return model != null && GodotObject.IsInstanceValid(model) && model.HasMeta(CancelledMeta);
        }

        // the fusion is breaking (VegetaGogetaPower.Break): a move still running on his sprite stops here. Only when one is running (its
        // parts registered, his sprite hidden by a move, or faded out by Punisher Drive), so no mark is left for a later fusion.
        public static void CancelMoves(Creature me)
        {
            try
            {
                MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom room = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance;
                MegaCrit.Sts2.Core.Nodes.Combat.NCreature node = room == null || me == null ? null : room.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
                ulong id = model.GetInstanceId();
                List<Node2D> parts;
                bool running = s_parts.TryGetValue(id, out parts) || model.HasMeta(HiddenMeta) || model.Modulate.A < 0.99f;
                if (parts != null) { foreach (Node2D n in parts) { if (GodotObject.IsInstanceValid(n)) { n.QueueFree(); } } }
                s_parts.Remove(id);
                Unlit(model);
                if (!running) { return; }
                if (model.HasMeta(HiddenMeta)) { model.RemoveMeta(HiddenMeta); }   // its safety net leaves the sprite alone
                model.SetMeta(CancelledMeta, true);
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGogetaCard"); }
        }

        protected static AttackCommand AtOnce(AttackCommand attack) { return attack.WithAttackerAnim("Attack", 0f); }

        protected int HitsNow(CardPlay play, int hits)
        {
            try
            {
                if (CombatState == null) { return hits; }
                return Math.Max(1, (int)MegaCrit.Sts2.Core.Hooks.Hook.ModifyAttackHitCount(CombatState, BaseLib.Utils.CommonActions.CardAttack(this, play, hits, null, null, null), hits));
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGogetaCard"); return hits; }
        }

        protected static float Since(ulong start) { return (Time.GetTicksMsec() - start) / 1000f; }

        // the game resets the fight (VegetaFightReset): the old fight's sprites are let go
        public static void ForgetFights() { s_parts.Clear(); }

        public override bool CanBeGeneratedByModifiers { get { return false; } }

        protected VegetaGogetaCard(int cost, CardType type, TargetType target)
            : base(cost, type, CardRarity.Token, target)
        {
        }

        protected VegetaGogetaCard(int cost, CardType type, CardRarity rarity, TargetType target)
            : base(cost, type, rarity, target)
        {
        }

        // his block pose, for the Block cards.

        // a move's own pictures for his current form (VegetaGogetaVisuals.MoveFrames), or null
        protected static Texture2D[] MovePictures(Creature me, string move, string[] names)
        {
            try
            {
                return me == null ? null : VegetaGogetaVisuals.MoveFrames(me, move, names);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta move frames skipped: " + ex.Message);
                return null;
            }
        }

        // Limit Ultra Kamehameha's beam style, used by Super Saiyan 4 Gogeta's beams too: narrow strips of an 800x1400 slice of a
        // drawn beam, laid end to end from the muzzle, each taller the further out, the streaks scrolling along and the strips
        // flipping 10 times a second; it fades by transparency.
        protected const float StripTex = 260f;     // one strip's width in the slice's pixels
        private const float SliceW = 800f, SliceH = 1400f;
        private const float SliceR = 625f;         // the slice's visible half-height in its own pixels (inside the ragged edge)

        // a point of the picture <tex> (on a 2048 canvas) on screen, as <s> would show it
        protected static Vector2 OnPicture(Sprite2D s, Texture2D tex, float x, float y)
        {
            Vector2 local = new Vector2((x / 2048f - 0.5f) * tex.GetWidth() * (s.FlipH ? -1f : 1f), (y / 2048f - 0.5f) * tex.GetHeight());
            return s.ToGlobal(local + s.Offset);
        }

        protected static Sprite2D BeamStrip(Texture2D slice)
        {
            Sprite2D s = new Sprite2D(); s.Texture = slice; s.RegionEnabled = true; s.TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled;
            s.Modulate = new Color(1, 1, 1, 0);
            return s;
        }

        // lays the strips from <origin> along <dir> for <blen> px: <width> = one strip on screen (StripTex x his sprite scale); <r0>
        // / <r1> = the beam's half-height at the muzzle / at the head; <alpha> 0 hides them
        protected static void DrawBeamStrips(List<Sprite2D> segs, float t, Vector2 origin, Vector2 dir, float blen, float r0, float r1, float width, float alpha)
        {
            float scroll = t * 2600f; scroll -= Mathf.Floor(scroll / SliceW) * SliceW;
            bool flip = ((int)(t * 10f)) % 2 == 0;
            float ang = dir.Angle();
            for (int i = 0; i < segs.Count; i++)
            {
                Sprite2D s = segs[i];
                if (!GodotObject.IsInstanceValid(s)) { continue; }
                float x0 = i * width;
                if (alpha <= 0f || x0 > blen) { s.Modulate = new Color(1, 1, 1, 0); continue; }
                float r = Mathf.Lerp(r0, r1, x0 / Math.Max(blen, 1f));
                float rx = SliceW - scroll + i * StripTex; rx -= Mathf.Floor(rx / SliceW) * SliceW;
                s.RegionRect = new Rect2(rx, 0, StripTex, SliceH);
                s.GlobalTransform = new Transform2D(ang, new Vector2(width / StripTex * 1.04f, r / SliceR * (flip ? -1f : 1f)), 0f, origin + dir * (x0 + width / 2f));
                float a = x0 + width < blen ? 1f : Mathf.Clamp((blen - x0) / width, 0f, 1f);
                s.Modulate = new Color(1, 1, 1, a * alpha);
            }
        }

        // his punch pictures for his current form (guard, wind-up, coil, jab, recovery), or null
        protected static Texture2D[] PunchPictures(Creature me)
        {
            try
            {
                return me == null ? null : VegetaGogetaVisuals.PunchFrames(me);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta punch frames skipped: " + ex.Message);
                return null;
            }
        }

        // his real sprite takes the block pose for <hold> s
        protected static void BlockPose(Creature me, float hold)
        {
            try
            {
                if (me != null) { VegetaGogetaVisuals.Block(me, hold); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta block pose skipped: " + ex.Message);
            }
        }

        public static void FusedFlare(Creature me, bool transform)
        {
            try
            {
                if (me != null) { VegetaFusedAura.Flare(me, transform); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] fused aura Flare skipped: " + ex.Message);
            }
        }

        public static void FusedStop(Creature me)
        {
            try
            {
                if (me != null) { VegetaFusedAura.Stop(me, false); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] fused aura Stop skipped: " + ex.Message);
            }
        }

        // the four block pictures for his current form, or null
        protected static Texture2D[] BlockPictures(Creature me)
        {
            try
            {
                return me == null ? null : VegetaGogetaVisuals.BlockFrames(me);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta block frames skipped: " + ex.Message);
                return null;
            }
        }
    }
}
