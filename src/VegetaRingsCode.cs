using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
    // Also: knocked out of Great Ape -> every other transformation is cleared too.
    public static class VegetaRingsCode
    {
        public const int Damage = 2;
        public const int Weak = 1;
        public const int MajinCastsNeeded = 3;
        private const float Gather = 0.32f;          // power ball pose, ki gathering
        private const float RingGap = 0.13f;         // between throws (shorter with many enemies, see Gap)
        private const float Flight = 0.32f;
        private const float High = 0.22f, Middle = 0.5f, Low = 0.78f;     // band heights, fraction of the hitbox from its top
        private const float PreviewK = 0.0881f;
        private const string Dir = "res://Vegeta/Images/Charui/";
        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);

        private static readonly Dictionary<string, Vector2> Fists = new Dictionary<string, Vector2>(StringComparer.OrdinalIgnoreCase)
        {
            { Dir + "vegeta_combat_model_attack_pose.png", new Vector2(1975f, 1145f) },
            { Dir + "vegeta_combat_model_majin_attack_pose.png", new Vector2(1490f, 800f) },
            { Dir + "vegeta_combat_model_super_saiyan_1_attack_pose.png", new Vector2(1490f, 800f) },
            { Dir + "vegeta_combat_model_super_saiyan_2_attack_pose.png", new Vector2(1490f, 800f) },
            { Dir + "vegeta_combat_model_super_vegeta_attack_pose.png", new Vector2(1985f, 1145f) },
            { Dir + "vegeta_combat_model_super_saiyan_3_attack_pose.png", new Vector2(1415f, 885f) },
            { Dir + "vegeta_combat_model_super_saiyan_4_attack_pose.png", new Vector2(860f, 1110f) },
            { Dir + "vegeta_combat_model_super_saiyan_god_attack_pose.png", new Vector2(1230f, 1660f) },
            { Dir + "vegeta_combat_model_super_saiyan_blue_attack_pose.png", new Vector2(1390f, 800f) },
            { Dir + "vegeta_combat_model_super_saiyan_blue_evolved_attack_pose.png", new Vector2(1560f, 1180f) },
            { Dir + "vegeta_combat_model_ultra_ego_attack_pose.png", new Vector2(1490f, 800f) },
            { Dir + "vegeta_combat_model_ultra_ego_destroyer_attack_pose.png", new Vector2(1010f, 1410f) },
            { Dir + "vegeta_combat_model_great_ape_attack_pose.png", new Vector2(1290f, 1250f) },
        };

        // power ball pose: the ki ball point as fractions (x from the picture's centre, y from its top), as VegetaFrames.BallPoints
        private static readonly Dictionary<string, Vector2> Balls = new Dictionary<string, Vector2>(StringComparer.OrdinalIgnoreCase)
        {
            { Dir + "vegeta_combat_model_majin_power_ball_pose.png", new Vector2(0.0435f, 0.566f) },
            { Dir + "vegeta_combat_model_super_saiyan_1_power_ball_pose.png", new Vector2(0.0435f, 0.566f) },
            { Dir + "vegeta_combat_model_super_saiyan_2_power_ball_pose.png", new Vector2(0.0435f, 0.566f) },
            { Dir + "vegeta_combat_model_super_vegeta_power_ball_pose.png", new Vector2(0.1177f, 0.2515f) },
            { Dir + "vegeta_combat_model_super_saiyan_3_power_ball_pose.png", new Vector2(0.0352f, 0.491f) },
            { Dir + "vegeta_combat_model_super_saiyan_4_power_ball_pose.png", new Vector2(0.1138f, 0.5176f) },
            { Dir + "vegeta_combat_model_super_saiyan_god_power_ball_pose.png", new Vector2(0.1396f, 0.2285f) },
        };

        private static ImageTexture s_ring, s_band, s_halfBand;

        // ------------------------------------------------------------ the card
        public static IEnumerable<DynamicVar> Vars(CardModel card)   // CardModel: the card passes itself
        {
            return new DynamicVar[] { new DamageVar(Damage, (ValueProp)8), new PowerVar<WeakPower>(Weak) };
        }

        private static int Stage(Creature me)
        {
            VegetaSuperSaiyanPower p = me.GetPower<VegetaSuperSaiyanPower>();
            return p == null ? 0 : p.Amount;
        }

        public static bool MajinReady(Creature me)
        {
            VegetaMajinPower m = me.GetPower<VegetaMajinPower>();
            return m != null && m.CastCount >= MajinCastsNeeded;
        }

        // replaces VegetaCardRules.RapidBlastReady
        public static bool Ready(CardModel card, bool baseOk)
        {
            if (!baseOk || card.Owner == null)
            {
                return false;
            }
            Creature me = card.Owner.Creature;
            if (me == null)
            {
                return false;
            }
            int stage = Stage(me);
            return stage == 2 || stage == 3 || MajinReady(me);
        }

        // replaces VegetaCardPlays.EnergyRings (was Rapid Energy Blast's play)
        public static async Task Play(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            // the hit lands when the first round of rings (one per enemy) has clamped on
            int n = Math.Max(1, card.CombatState.HittableEnemies.Count);
            float wait = Gather + (n - 1) * Gap(n) + Flight;
            await DamageCmd.Attack(card.DynamicVars.Damage.BaseValue).FromVegetaCard(card, play)
                .AfterAttackerAnim(() => Cmd.CustomScaledWait(wait, wait, false, default(System.Threading.CancellationToken)))
                .TargetingAllOpponents(card.CombatState).Execute(ctx);
            Creature me = card.Owner.Creature;
            decimal weak = card.DynamicVars["WeakPower"].BaseValue;
            List<Creature> foes = new List<Creature>(card.CombatState.HittableEnemies);
            foreach (Creature foe in foes)
            {
                if (foe != null && foe.IsAlive)
                {
                    await VegetaPowerCmd.Apply<WeakPower>(ctx, foe, weak, me, card);
                }
            }
        }

        // ------------------------------------------------------------ Majin: the 3rd cast in a row adds Energy Rings
        // replaces VegetaMajinPower.AfterApplied (it only refreshed his look); like The Legendary Super Saiyan it always hands one out
        public static async Task MajinApplied(VegetaMajinPower power, Creature applier, CardModel cardSource)
        {
            await VegetaSmallCode.RefreshLook(power, applier, cardSource);
            Creature me = power.Owner;
            Player player = me != null ? me.Player : null;
            if (player == null || power.CastCount != MajinCastsNeeded || me.CombatState == null)
            {
                return;
            }
            CardModel rings = me.CombatState.CreateCard<VegetaEnergyRings>(player);
            await CardPileCmd.AddGeneratedCardToCombat(rings, PileType.Hand, player, CardPilePosition.Bottom);
        }

        // ------------------------------------------------------------ Great Ape break: always back to base
        public static async Task GreatApeBreak(PowerModel model, PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
        {
            VegetaGreatApePower self = (VegetaGreatApePower)model;
            Creature owner = self.Owner;
            await VegetaTailCut.Break(self, choiceContext, target, result, props, dealer, cardSource);
            if (owner != null && !owner.IsDead && target == owner && !owner.HasPower<VegetaGreatApePower>() && VegetaGreatApePower.HasOtherForm(owner))
            {
                await VegetaUltraEgoTriggerHelper.RemoveAllTransformPowers(owner);
            }
        }

        // ------------------------------------------------------------ the animation
        // replaces VegetaRapidFireShots.RapidSwap (called by the card-play director): gather pose, then the thrust
        public static void Pose(Creature creature, Sprite2D model, string posePath, float duration)
        {
            try
            {
                string gather = VegetaSpriteChooser.PoseSprite(creature, "_power_ball_pose");
                string thrust = VegetaSpriteChooser.AttackPose(creature);
                if (!string.IsNullOrEmpty(gather))
                {
                    VegetaFxMotion.SwapPose(creature, model, gather, Gather + 0.05f);
                    VegetaPowerBallOrb.Tint(model, Gold);
                }
                SceneTree tree = model.GetTree();
                if (tree != null && !string.IsNullOrEmpty(thrust))
                {
                    tree.CreateTimer(Gather, true, false, false).Timeout += delegate
                    {
                        if (GodotObject.IsInstanceValid(model)) { VegetaFxMotion.SwapPose(creature, model, thrust, 0.6f); }
                    };
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] energy rings pose skipped: " + ex.Message);
            }
        }

        private static float Gap(int foes)
        {
            return Math.Min(RingGap, 0.5f / Math.Max(1, foes));
        }

        // replaces VegetaRapidFireShots.RapidShot (called twice by the director; the rings play once)
        public static void Shot(Player player, CardPlay cardPlay, bool echo)
        {
            if (echo || player == null)
            {
                return;
            }
            try
            {
                Creature me = player.Creature;
                NCreature node = NCombatRoom.Instance != null ? NCombatRoom.Instance.GetCreatureNode(me) : null;
                Sprite2D model = (node != null && node.Visuals != null) ? node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel") : null;
                if (model == null || node.GetParent() == null || me.CombatState == null)
                {
                    return;
                }
                Node2D layer = new Node2D();
                layer.Name = "VegetaEnergyRings";
                layer.TopLevel = true;
                layer.ZIndex = 5;
                node.GetParent().AddChild(layer);
                float f = Mathf.Abs(model.GlobalScale.X) / PreviewK;
                bool flip = model.FlipH;
                string gather = VegetaSpriteChooser.PoseSprite(me, "_power_ball_pose");
                string thrust = VegetaSpriteChooser.AttackPose(me);
                Vector2 ball;
                if (gather == null || !Balls.TryGetValue(gather, out ball)) { ball = new Vector2(0.125f, 0.205f); }
                GatherGlow(layer, Point(model, new Vector2(1024f + ball.X * 2048f, ball.Y * 2048f), flip), f, !VegetaPowerBallOrb.Has(gather));
                List<Creature> foes = new List<Creature>(me.CombatState.HittableEnemies);
                float gap = Gap(foes.Count);
                SceneTree tree = model.GetTree();
                int n = 0;
                foreach (float h in new List<float> { High, Middle, Low })
                {
                    foreach (Creature foe in foes)
                    {
                        Creature target = foe;
                        float height = h;
                        tree.CreateTimer(Gather + n * gap, true, false, false).Timeout += delegate
                        {
                            if (!GodotObject.IsInstanceValid(layer) || !GodotObject.IsInstanceValid(model)) { return; }
                            Vector2 fist;
                            if (thrust == null || !Fists.TryGetValue(thrust, out fist)) { fist = new Vector2(1975f, 1145f); }
                            Throw(layer, Point(model, fist, flip), target, height, f);
                        };
                        n++;
                    }
                }
                tree.CreateTimer(Gather + n * gap + Flight + 0.6f, true, false, false).Timeout += delegate
                {
                    if (GodotObject.IsInstanceValid(layer)) { layer.QueueFree(); }
                };
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] energy rings skipped: " + ex.Message);
            }
        }
        // a point of the 2048 picture on screen (the sprite is centred)
        private static Vector2 Point(Sprite2D model, Vector2 tex, bool flip)
        {
            Vector2 p = tex - new Vector2(1024f, 1024f);
            if (flip) { p.X = -p.X; }
            return model.GlobalPosition + p * new Vector2(Mathf.Abs(model.GlobalScale.X), Mathf.Abs(model.GlobalScale.Y));
        }

        private static CanvasItemMaterial Additive()
        {
            CanvasItemMaterial m = new CanvasItemMaterial();
            m.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
            return m;
        }

        private static Sprite2D Glow(Node2D layer, Vector2 at, Color col, float scale)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = VegetaFxKit.KiGlow();
            s.Material = Additive();
            s.Position = at;
            s.Modulate = col;
            s.Scale = new Vector2(scale, scale);
            layer.AddChild(s);
            return s;
        }

        private static void FreeAfter(Tween t, Node n)
        {
            t.Finished += delegate { if (GodotObject.IsInstanceValid(n)) { n.QueueFree(); } };
        }

        private static void GatherGlow(Node2D layer, Vector2 at, float f, bool glow)
        {
            if (glow)
            {
            Sprite2D core = Glow(layer, at, new Color(Gold.R, Gold.G, Gold.B, 0f), 0.1f * f);
            Tween t = core.CreateTween();
            t.SetParallel(true);
            t.TweenProperty(core, "modulate:a", 1f, 0.3f);
            t.TweenProperty(core, "scale", Vector2.One * 0.55f * f, 0.42f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            FreeAfter(t, core);
            }
            for (int k = 0; k < 8; k++)
            {
                Sprite2D p = new Sprite2D();
                p.Texture = VegetaFxKit.Dot();
                p.Material = Additive();
                p.Modulate = new Color(1f, 0.9f, 0.5f, 0f);
                p.Position = at + Vector2.FromAngle(k * Mathf.Tau / 8f) * 55f * f;
                p.Scale = Vector2.One * 0.5f * f;
                layer.AddChild(p);
                Tween tp = p.CreateTween();
                tp.TweenInterval(k * 0.03f);
                tp.TweenProperty(p, "modulate:a", 1f, 0.06f);
                tp.Parallel().TweenProperty(p, "position", at, 0.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                FreeAfter(tp, p);
            }
        }

        private static ImageTexture Make(int mode)
        {
            Image img = Image.CreateEmpty(128, 128, false, Image.Format.Rgba8);
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    Vector2 v = new Vector2(x + 0.5f - 64f, y + 0.5f - 64f) / 64f;
                    float d = v.Length();
                    float a;
                    if (mode == 0) { a = Mathf.Clamp(1f - Mathf.Abs(d - 0.8f) / 0.16f, 0f, 1f); }           // thin hoop (in flight)
                    else if (mode == 1) { a = Mathf.Clamp(1f - Mathf.Abs(d - 0.8f) / 0.2f, 0f, 1f); }       // thick band
                    else { a = Mathf.Pow(Mathf.Clamp(1f - Mathf.Abs(d - 0.8f) / 0.2f, 0f, 1f), 0.7f) * Mathf.Clamp(v.Y * 4f + 0.5f, 0f, 1f); }   // its front (lower) half
                    img.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            return ImageTexture.CreateFromImage(img);
        }

        private static ImageTexture RingTexture() { if (s_ring == null) { s_ring = Make(0); } return s_ring; }
        private static ImageTexture BandTexture() { if (s_band == null) { s_band = Make(1); } return s_band; }
        private static ImageTexture HalfBandTexture() { if (s_halfBand == null) { s_halfBand = Make(2); } return s_halfBand; }

        // where a band goes: the foe's hitbox (else its sprite) at height h; width = 62 % of the box
        private static bool Spot(Creature foe, float h, out NCreature node, out Vector2 at, out float width)
        {
            node = NCombatRoom.Instance != null ? NCombatRoom.Instance.GetCreatureNode(foe) : null;
            at = Vector2.Zero;
            width = 0f;
            if (node == null || node.Visuals == null || foe.IsDead)
            {
                return false;
            }
            Rect2 box;
            if (node.Hitbox != null && node.Hitbox.Size.X > 4f && node.Hitbox.Size.Y > 4f)
            {
                box = node.Hitbox.GetGlobalRect();
            }
            else
            {
                Sprite2D m = node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                if (m == null || m.Texture == null) { return false; }
                Rect2 r = m.GetRect();
                Vector2 a = m.ToGlobal(r.Position), b = m.ToGlobal(r.End);
                box = new Rect2(new Vector2(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Vector2(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y)));
            }
            at = new Vector2(box.Position.X + box.Size.X * 0.5f, box.Position.Y + box.Size.Y * h);
            width = box.Size.X * 0.62f;
            return true;
        }

        // one ring: a flash at the fist, the ring flies flat along a low arc to the foe and clamps around it at height h
        private static void Throw(Node2D layer, Vector2 fist, Creature foe, float h, float f)
        {
            NCreature node;
            Vector2 spot;
            float width;
            if (foe == null || !Spot(foe, h, out node, out spot, out width))
            {
                return;
            }
            Flash(layer, fist, 0.45f * f, 0.14f);
            Node2D r = new Node2D();
            r.Position = fist;
            layer.AddChild(r);
            Sprite2D hoop = new Sprite2D();
            hoop.Texture = RingTexture();
            hoop.Material = Additive();
            hoop.Modulate = new Color(1f, 0.85f, 0.3f, 1f);
            hoop.Scale = new Vector2(0.36f, 0.12f) * f;
            r.AddChild(hoop);
            Sprite2D glow = new Sprite2D();
            glow.Texture = VegetaFxKit.KiGlow();
            glow.Material = Additive();
            glow.Modulate = new Color(1f, 0.75f, 0.2f, 0.5f);
            glow.Scale = new Vector2(0.5f, 0.5f) * f;
            r.AddChild(glow);
            Vector2 mid = (fist + spot) * 0.5f + new Vector2(0f, -40f * f);
            Tween t = r.CreateTween();
            t.SetParallel(true);
            t.TweenMethod(Callable.From<float>(u =>
            {
                if (GodotObject.IsInstanceValid(r)) { r.Position = fist.Lerp(mid, u).Lerp(mid.Lerp(spot, u), u); }
            }), 0f, 1f, Flight).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
            t.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(r)) { r.QueueFree(); }
                if (GodotObject.IsInstanceValid(layer)) { Clamp(layer, foe, h, f); }
            }));
        }

        // the ring arrives wide and tightens into a band around the body; it stays on (on the foe's visuals, the back half behind
        // the body) until the end of the turn or the foe's death
        private static void Clamp(Node2D layer, Creature foe, float h, float f)
        {
            NCreature node;
            Vector2 spot;
            float width;
            if (!Spot(foe, h, out node, out spot, out width))
            {
                return;
            }
            Flash(layer, spot, 0.7f * f, 0.22f);
            for (int i = 0; i < 6; i++)
            {
                Spark(layer, spot, f);
            }
            Node2D vis = node.Visuals;
            Vector2 local = vis.ToLocal(spot);
            Vector2 gs = new Vector2(Mathf.Abs(vis.GlobalScale.X), Mathf.Abs(vis.GlobalScale.Y));
            if (gs.X < 0.001f || gs.Y < 0.001f) { return; }
            float k = width / 110f;                       // band texture outer diameter ~110 px
            Vector2 wide = new Vector2(k * 1.8f / gs.X, k * 0.5f / gs.Y);
            Vector2 tight = new Vector2(k / gs.X, k * 0.3f / gs.Y);
            Sprite2D back = Band(BandTexture(), local, new Color(1f, 0.7f, 0.2f, 0.8f), wide);
            Sprite2D halo = Band(VegetaFxKit.KiGlow(), local, new Color(1f, 0.7f, 0.2f, 0.22f), new Vector2(k * 1.2f / gs.X, k * 0.45f / gs.Y));
            Sprite2D front = Band(HalfBandTexture(), local, new Color(1f, 0.92f, 0.45f, 1f), wide);
            Sprite2D core = Band(HalfBandTexture(), local, new Color(1f, 0.95f, 0.7f, 0.7f), wide);
            vis.AddChild(back);
            vis.MoveChild(back, 0);                       // drawn before the body sprite
            vis.AddChild(halo);
            vis.AddChild(front);
            vis.AddChild(core);
            foreach (Sprite2D s in new[] { back, front, core })
            {
                s.CreateTween().TweenProperty(s, "scale", tight, 0.16f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
            }
            Tween p = front.CreateTween().SetLoops();
            p.TweenProperty(front, "modulate", new Color(1.3f, 1.2f, 0.8f, 1f), 0.35f).SetDelay(0.2f);
            p.TweenProperty(front, "modulate", new Color(1f, 0.85f, 0.35f, 0.85f), 0.35f);
            new BandWatch(foe, new Node[] { back, halo, front, core }, vis.GetTree()).Start();
        }

        private static Sprite2D Band(Texture2D tex, Vector2 at, Color col, Vector2 scale)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = tex;
            s.Material = Additive();
            s.Position = at;
            s.Modulate = col;
            s.Scale = scale;
            s.Name = "VegetaEnergyRingBand";
            return s;
        }

        private static void Flash(Node2D layer, Vector2 at, float size, float life)
        {
            Sprite2D s = Glow(layer, at, new Color(1f, 0.9f, 0.5f, 1f), size * 0.3f);
            Tween t = s.CreateTween();
            t.SetParallel(true);
            t.TweenProperty(s, "scale", Vector2.One * size, life).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            t.TweenProperty(s, "modulate:a", 0f, life);
            FreeAfter(t, s);
        }

        private static void Spark(Node2D layer, Vector2 at, float f)
        {
            Sprite2D p = new Sprite2D();
            p.Texture = VegetaFxKit.Dot();
            p.Material = Additive();
            p.Position = at;
            p.Modulate = new Color(1f, 0.85f, 0.4f, 1f);
            p.Scale = Vector2.One * (float)GD.RandRange(0.2, 0.35) * f;
            layer.AddChild(p);
            Vector2 d = Vector2.FromAngle((float)GD.RandRange(0.0, Mathf.Tau));
            Tween t = p.CreateTween();
            t.SetParallel(true);
            t.TweenProperty(p, "position", at + d * (float)GD.RandRange(14.0, 30.0) * f, 0.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            t.TweenProperty(p, "modulate:a", 0f, 0.3f);
            FreeAfter(t, p);
        }

        // takes a foe's bands off (fading) when its turn side changes away from the player, the round changes, the foe dies, or
        // the combat ends (then the nodes are gone with the room)
        private sealed class BandWatch
        {
            private readonly Creature _foe;
            private readonly Node[] _bands;
            private readonly SceneTree _tree;
            private readonly int _round;

            public BandWatch(Creature foe, Node[] bands, SceneTree tree)
            {
                _foe = foe;
                _bands = bands;
                _tree = tree;
                _round = foe.CombatState != null ? foe.CombatState.RoundNumber : -1;
            }

            public void Start()
            {
                if (_tree != null) { _tree.ProcessFrame += Tick; }
            }

            private void Tick()
            {
                try
                {
                    bool alive = false;
                    foreach (Node n in _bands) { if (GodotObject.IsInstanceValid(n)) { alive = true; } }
                    if (!alive) { _tree.ProcessFrame -= Tick; return; }
                    ICombatState cs = _foe.CombatState;
                    bool off = _foe.IsDead || cs == null || cs.RoundNumber != _round || cs.CurrentSide != CombatSide.Player;
                    if (!off) { return; }
                    _tree.ProcessFrame -= Tick;
                    foreach (Node n in _bands)
                    {
                        CanvasItem c = n as CanvasItem;
                        if (c == null || !GodotObject.IsInstanceValid(c)) { continue; }
                        Tween t = c.CreateTween();
                        t.TweenProperty(c, "modulate:a", 0f, 0.25f);
                        FreeAfter(t, c);
                    }
                }
                catch (Exception ex)
                {
                    _tree.ProcessFrame -= Tick;
                    GD.PrintErr("[Vegeta] energy ring bands: " + ex.Message);
                }
            }
        }
    }
}
