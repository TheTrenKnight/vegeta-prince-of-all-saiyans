using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's four no-art attacks.
    // - Shine Shot: Power Ball pose; a pale-gold shot with a trail to the target, a small burst.
    // - Ego Blast: Power Ball pose; the orb swells magenta, a bigger shot, a bigger burst and a small shake.
    // - High-Speed Impact: attack pose; see-through afterimages (his own pose) streak to every enemy, an impact star on each.
    // - Great Ape's Destruction: attack pose; five ground shockwaves roll out under all enemies, a flash and a small shake each.
    // The Great Ape (no Power Ball pose) fires the shots from his chest in his attack pose. The mod's generic punch is skipped for
    // these cards (VegetaGogetaPunisherDrive.SkipDirector). Their damage keeps the game's own hit timing, so everything lands by
    // ~0.3 s.
    // Run from VegetaCardPoses, right after VegetaFxDirector.CardPlayed; not on fused Gogeta.
    public static class VegetaNoArtAttacks
    {
        public const string Shine = "VEGETAMOD-VEGETA_SHINE_SHOT";
        public const string Ego = "VEGETAMOD-VEGETA_EGO_BLAST";
        public const string Speed = "VEGETAMOD-VEGETA_HIGH_SPEED_IMPACT";
        public const string Ape = "VEGETAMOD-VEGETA_GREAT_APE_DESTRUCTION";
        private const float Hold = 0.66f;

        public static bool Handles(string id)
        {
            return id == Shine || id == Ego || id == Speed || id == Ape;
        }

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || id == null || card.Owner != player || !Handles(id)) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me) || me.IsDead) { return; }
                List<Creature> foes = new List<Creature>();
                if (id == Speed || id == Ape)
                {
                    if (card.CombatState != null) { foreach (Creature e in card.CombatState.HittableEnemies) { if (e != null && e.IsAlive) { foes.Add(e); } } }
                }
                else if (cardPlay.Target != null) { foes.Add(cardPlay.Target); }
                if (id != Ape) { Shout(player, cardPlay, id, me); }
                Play(me, id, foes);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] no-art attack skipped: " + ex.Message);
            }
        }

        private static void Shout(Player player, CardPlay cardPlay, string id, Creature me)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            if (node == null || node.Visuals == null) { return; }
            VegetaVoiceLines.Note(player, cardPlay);
            VegetaFxKit.Play(node.Visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(id), -4f, false);
        }

        private static void Play(Creature me, string id, List<Creature> foes)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (model == null || !GodotObject.IsInstanceValid(model) || layer == null) { return; }
            string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
            if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
            string stem = attack.Substring(0, attack.Length - "_attack_pose.png".Length);
            string name = stem.Substring(stem.LastIndexOf('/') + 1);
            bool shot = id == Shine || id == Ego;
            string ball = stem + "_power_ball_pose.png";
            bool hasBall = shot && ResourceLoader.Exists(ball, "");
            string pose = hasBall ? ball : attack;
            if (!ResourceLoader.Exists(pose, "")) { return; }
            VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
            float k = Mathf.Abs(model.GlobalScale.Y) / 0.085f;
            Rect2 rect = model.GetRect();
            Vector2 feet = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * 0.5f, rect.Size.Y));
            List<Vector2> at = new List<Vector2>();
            foreach (Creature f in foes) { NCreature fn = room.GetCreatureNode(f); if (fn != null) { at.Add(fn.VfxSpawnPosition); } }
            if (at.Count == 0) { at.Add(node.VfxSpawnPosition + new Vector2(model.FlipH ? -400f : 400f, 0f)); }
            Node2D root = new Node2D(); root.ZIndex = 30; layer.AddChild(root);
            Tween tw = root.CreateTween();
            if (shot)
            {
                Vector2 frac;
                if (!hasBall || !VegetaSupportPose.Ball.TryGetValue(name, out frac)) { frac = new Vector2(0.55f, 0.4f); }
                if (model.FlipH) { frac.X = 1f - frac.X; }
                Vector2 hand = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * frac.X, rect.Size.Y * frac.Y));
                float leaves = id == Ego ? 0.20f : 0.08f;
                string thrown = hasBall ? VegetaBallThrow.ThrowPose(model, pose) : null;
                float ballUnit = 15f * (id == Ego ? 1.6f : 1f) * k;
                Vector2 palms = thrown == null ? hand : VegetaChargeOrb.InFront(model, thrown, VegetaBallThrow.Palms(model, pose, hand), ballUnit);
                if (hasBall) { VegetaBallThrow.After(me, model, pose, VegetaBallThrow.ThrowPose(model, pose), leaves, Hold - leaves); }
                VegetaPowerBallOrb.Tint(model, id == Ego ? new Color(1f, 0.35f, 0.85f) : new Color(1f, 0.9f, 0.55f));
                Shot(root, tw, hand, palms, at[0], id == Ego, k, hasBall && VegetaPowerBallOrb.Has(pose));
            }
            else if (id == Speed) { VegetaKiHits.Speed(layer, model, at); }
            else { NCreature first = foes.Count > 0 ? room.GetCreatureNode(foes[0]) : null; VegetaKiHits.ApeWaves(layer, model, feet, at, (first ?? node).GlobalPosition.Y); }
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.QueueFree(); } })));
        }

        private static void Shot(Node2D root, Tween tw, Vector2 hand, Vector2 palms, Vector2 tgt, bool ego, float k, bool held)
        {
            Vector3[] col = ego ? VegetaKiMoves.Pink : VegetaKiMoves.Gold;
            float big = ego ? 1.6f : 1f, fire = ego ? 0.20f : 0.08f, land = fire + (ego ? 0.18f : 0.22f), unit = 15f * big * k;
            Sprite2D tail = VegetaKiMoves.Tail(root, col), orb = VegetaKiMoves.Ball(root, col), burst = VegetaKiMoves.Ball(root, col);
            VegetaKiMoves.Sparks sparks = new VegetaKiMoves.Sparks(root, col, 16, 125f * big * k, 270f * big * k, 240f * k, 0.34f, ego ? 4 : 3);
            bool shook = false;
            float length = land + 0.42f;
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                VegetaKiMoves.Hide(orb); VegetaKiMoves.Hide(tail);
                if (u < fire && !held) { VegetaKiMoves.SetBall(orb, hand, unit * (0.35f + 0.65f * u / fire), u); }
                if (u >= fire && u < land)
                {
                    Vector2 p = palms.Lerp(tgt, (u - fire) / (land - fire));
                    VegetaKiMoves.SetTail(tail, palms, p, unit, u, 5.6f);
                    VegetaKiMoves.SetBall(orb, p, unit, u);
                }
                VegetaKiMoves.SetBurst(burst, tgt, 31f * big * k, u - land, 0.40f, u);
                sparks.Set(tgt, u - land);
                if (ego && u >= land && !shook) { shook = true; Shake(false); }
            }), 0f, length, length);
        }

        private static void Shake(bool strong)
        {
            NGame game = NGame.Instance;
            if (game != null) { game.ScreenShake(strong ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short, 180f); }
        }

    }
}
