using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaGogetaPunisherDrive : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_PUNISHER_DRIVE";
        private const int Hits = 4;
        private const float Gap = 0.17f;
        private const float Lunge = 0.08f;
        // per hit: height of the strike, angles of its 2 punch streaks
        private static float SpotY(int i) { i %= 4; return i == 0 ? 36f : i == 1 ? -44f : i == 2 ? -60f : 28f; }
        private static float AngleA(int i) { i %= 4; return i == 0 ? -18f : i == 1 ? 22f : i == 2 ? -30f : 16f; }
        private static float AngleB(int i) { i %= 4; return i == 0 ? 12f : i == 1 ? -10f : i == 2 ? 6f : -24f; }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get
            {
                return new DynamicVar[]
                {
                    new DamageVar(4m, ValueProp.Move | ValueProp.Unblockable),
                    new DynamicVar("Repeat", Hits),
                    new PowerVar<WeakPower>(1m)
                };
            }
        }

        public VegetaGogetaPunisherDrive()
            : base(2, CardType.Attack, TargetType.AnyEnemy)
        {
        }

        // Gogeta's attacks that play their own animation: this one, Stardust Breaker, Big Bang Kamehameha (268); and Vegeta's four
        // no-art attacks + Vicious Strike / Ruthless Elimination / Prince of All Saiyans
        public static bool SkipDirector(string id)
        {
            return id == CardId || id == "VEGETAMOD-VEGETA_DIVE_KICK" || id == "VEGETAMOD-VEGETA_DRAGON_THROW" || id == "VEGETAMOD-VEGETA_SUPERMASSIVE_UPPERCUT" || id == "VEGETAMOD-VEGETA_VICIOUS_STRIKE" || id == "VEGETAMOD-VEGETA_RUTHLESS_ELIMINATION" || id == "VEGETAMOD-VEGETA_PRINCE_OF_ALL_SAIYANS" || id == "VEGETAMOD-VEGETA_SHINE_SHOT" || id == "VEGETAMOD-VEGETA_EGO_BLAST" || id == "VEGETAMOD-VEGETA_HIGH_SPEED_IMPACT" || id == "VEGETAMOD-VEGETA_GREAT_APE_DESTRUCTION" || id == "VEGETAMOD-VEGETA_GOGETA_STARDUST_BREAKER" || id == "VEGETAMOD-VEGETA_GOGETA_BIG_BANG_KAMEHAMEHA" || id == "VEGETAMOD-VEGETA_GOGETA_RISING_VORTEX" || id == "VEGETAMOD-VEGETA_GOGETA_PUNISHER_SHIELD" || id == "VEGETAMOD-VEGETA_GOGETA_KEEP_UP" || id == "VEGETAMOD-VEGETA_GOGETA_FINAL_SHINE_KAMEHAMEHA" || id == "VEGETAMOD-VEGETA_GOGETA_METEOR_EXPLOSION" || id == "VEGETAMOD-VEGETA_GOGETA_LIMIT_ULTRA_KAMEHAMEHA"
                || id == "VEGETAMOD-VEGETA_VEGITO_SPIRIT_SWORD" || id == "VEGETAMOD-VEGETA_VEGITO_SUPER_BAJIT_SWORD" || id == "VEGETAMOD-VEGETA_VEGITO_GALAXY_SPIRIT_SWORD" || id == "VEGETAMOD-VEGETA_VEGITO_STRIKE"
                || id == "VEGETAMOD-VEGETA_VEGITO_BANSHEE_BLAST" || id == "VEGETAMOD-VEGETA_VEGITO_BIG_BANG_FLASH" || id == "VEGETAMOD-VEGETA_VEGITO_SAIYAN_SHIELD"
                || id == "VEGETAMOD-VEGETA_VEGITO_PRESSURE_SIGN" || id == "VEGETAMOD-VEGETA_VEGITO_SAVAGE_COUNTER" || id == "VEGETAMOD-VEGETA_VEGITO_FINAL_KAMEHAMEHA" || id == "VEGETAMOD-VEGETA_VEGITO_GOD_FINAL_KAMEHAMEHA";
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null || foe == null) { return; }
            VegetaFormVisuals.RefreshFacingToTarget(me, foe);
            Sprite2D model = ModelOf(me);
            NCreatureVisuals visuals = VisualsOf(me);
            Vanish(me, foe, model);
            VegetaKiSfx.Play(me, "gogeta_drive_start");
            Texture2D[] punch = PunchPictures(me);
            try
            {
                await Wait(0.2f - Lunge);
                int hits = HitsNow(cardPlay, Hits);
                for (int i = 0; i < hits; i++)
                {
                    if (foe.IsDead) { break; }
                    Strike(foe, model, i, i == hits - 1, punch);
                    await Wait(Lunge);
                    if (visuals != null) { VegetaFxKit.Play(visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(CardId), -4f, true); }
                    if (i >= Hits) { VegetaKiSfx.PlayOn(me, "gogeta_drive_hit_" + (i == hits - 1 ? 4 : 1 + i % 3), i == hits - 1 ? 4 : 1 + i % 2); }   // strikes beyond the four the sound has
                    await AtOnce(CommonActions.CardAttack(this, cardPlay, 1, null, null, null)).Execute(choiceContext);
                    if (i < hits - 1) { await Wait(Gap - Lunge); }
                }
                await Wait(0.25f);
            }
            finally
            {
                Return(model);
            }
            if (!foe.IsDead)
            {
                await VegetaPowerCmd.Apply<WeakPower>(choiceContext, foe, DynamicVars.Weak.BaseValue, me, this);
            }
        }

        protected override void OnUpgrade()
        {
        }

        private static Task Wait(float secs) { return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken)); }

        // ------------------------------------------------------------ the animation
        private static NCreatureVisuals VisualsOf(Creature c)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null || c == null ? null : room.GetCreatureNode(c);
            return node == null ? null : node.Visuals;
        }

        private static Sprite2D ModelOf(Creature c)
        {
            NCreatureVisuals v = VisualsOf(c);
            return v == null ? null : v.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
        }

        private static Vector2 BodyOf(Creature c)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null || c == null ? null : room.GetCreatureNode(c);
            return node == null ? Vector2.Zero : node.VfxSpawnPosition;
        }

        private static Node Layer()
        {
            NCombatRoom room = NCombatRoom.Instance;
            return room == null ? null : room.CombatVfxContainer;
        }

        // one shared additive material

        // Gogeta vanishes, a pale streak shoots from him to the enemy
        private static void Vanish(Creature me, Creature foe, Sprite2D model)
        {
            try
            {
                if (model != null && GodotObject.IsInstanceValid(model))
                {
                    Tween t = model.CreateTween();
                    t.TweenProperty(model, "modulate:a", 0f, 0.10);
                }
                Node layer = Layer();
                if (layer == null) { return; }
                Vector2 home = BodyOf(me), body = BodyOf(foe);
                VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.DriveOff(layer, model, home, body);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] Punisher Drive vanish fx skipped: " + ex.Message); }
        }

        // one shadow strike: it lunges in now and lands Lunge seconds later round 2: with his punch pictures the lead copy winds up
        // while it closes in and lands with his extended jab (from 60 % of the lunge), the 2 trail copies show his coil
        private static void Strike(Creature foe, Sprite2D model, int i, bool last, Texture2D[] punch)
        {
            try
            {
                Node layer = Layer();
                if (layer == null) { return; }
                float side = i % 2 == 0 ? -1f : 1f;                       // -1 = from the player's side, 1 = from behind
                Vector2 contact = BodyOf(foe) + new Vector2(side * 68f, SpotY(i));
                NCombatRoom room = NCombatRoom.Instance;
                Texture2D tex = model != null && GodotObject.IsInstanceValid(model) ? model.Texture : null;
                if (tex == null) { return; }
                VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.DriveStrike(layer, model, room.GetCreatureNode(foe), punch == null ? tex : punch[1], punch == null ? tex : punch[3], punch == null ? tex : punch[2], contact, side, AngleA(i), AngleB(i), i, last);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] Punisher Drive strike fx skipped: " + ex.Message); }
        }

        // Gogeta fades back in at his spot
        private static void Return(Sprite2D model)
        {
            try
            {
                if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
                if (MoveCancelled(model)) { model.RemoveMeta("vegeta_gogeta_move_cancelled"); return; }
                Tween t = model.CreateTween();
                t.TweenProperty(model, "modulate:a", 1f, 0.12);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGogetaPunisherDrive");
            }
        }
    }
}
