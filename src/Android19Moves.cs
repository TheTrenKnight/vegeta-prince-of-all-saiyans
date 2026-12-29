using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Androids
{
    // Android 19's moves, poses and effects.
    // Pictures res://Vegeta/Images/Android19/android19*.png: all on one 950x1100 canvas, feet on y 1087, body axis x 481.5.
    // - Drain Punch: stance 0, windup 0.10, fist back 0.28 (lunging in 0.28-0.46), half punch 0.38, punch 0.46 (the hit), home
    //   0.46-0.80; heals half the unblocked damage (gold pulse, Energy Absorber flashes).
    // - Ki Volley (moves v2): cupped hand at the hip (ki_1) 0, palm out (ki_2) 0.30-1.00; 3 gold ki bolts leave the palm at 0.35 /
    //   0.50 / 0.65 and land 0.24 s later; the 3 hits start when the first lands. (The painted follow-through frame reached 63 px past
    //   the 950 px canvas, so it is not used.)
    // - Power Surge: standing with a gold glow (Cell's transformation flash in his ki colour), then +Strength and Block.
    // - Hurt (any HP loss): tipped back 0, wincing 0.10, standing 0.42, white flash, knocked back 22 px.
    public static class Android19Moves
    {
        private const string Dir = "res://Vegeta/Images/Android19/android19";
        public const string StandingPath = Dir + ".png";
        private const float CanvasW = 950f, CanvasH = 1100f, GemX = 327.2f, GemY = 457.6f;
        public static readonly Color Ki = new Color(1f, 0.82f, 0.25f);
        public const float PunchStrike = 0.46f, DrainStrike = 0.32f, DrainHold = 1.80f, LifeforceStrike = 0.32f, LifeforceUp = 0.95f;
        // the palm gem in the palm-up frame (android19_drain_2) on the 950x1100 canvas
        private const float Gem2X = 266.3f, Gem2Y = 517.6f;
        // the palm of the Ki Volley fire frame (android19_ki_2) on the 950x1100 canvas: the ki bolts start here
        private const float PalmX = 40f, PalmY = 290f, BallSize = 19f;
        private static readonly Dictionary<ulong, int> s_run = new Dictionary<ulong, int>();

        internal static void ForgetSprites() { foreach (ulong id in new List<ulong>(s_run.Keys)) { if (!GodotObject.IsInstanceIdValid(id)) { s_run.Remove(id); } } }

        // where his model stood before the slide or lunge that is running
        private static readonly Dictionary<ulong, Vector2> s_home = new Dictionary<ulong, Vector2>();

        private static async Task HealWhereHeStands(Creature me, int amount)
        {
            Vector2 off = Vector2.Zero;
            List<Node> places = new List<Node>();
            HashSet<ulong> before = new HashSet<ulong>();
            try
            {
                Node2D root = VegetaCellStage.ModelRoot(me);
                Vector2 home;
                if (root != null && s_home.TryGetValue(root.GetInstanceId(), out home)) { off = root.GlobalPosition - home; }
                Node a = me.GetVfxContainer(), b = NCombatRoom.Instance == null ? null : NCombatRoom.Instance.CombatVfxContainer;
                if (a != null) { places.Add(a); }
                if (b != null && b != a) { places.Add(b); }
                foreach (Node place in places) { foreach (Node n in place.GetChildren()) { before.Add(n.GetInstanceId()); } }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            Task heal = CreatureCmd.Heal(me, (decimal)amount, true);
            try
            {
                if (off.LengthSquared() > 1f)
                {
                    foreach (Node place in places)
                    {
                        foreach (Node n in place.GetChildren())
                        {
                            if (before.Contains(n.GetInstanceId())) { continue; }
                            if (n is Node2D flat) { flat.GlobalPosition += off; }
                            else if (n is Control box) { box.GlobalPosition += off; }
                        }
                    }
                }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            await heal;
        }

        // ---------------- moves

        public static async Task DrainPunch(Android19 self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            float due = Lunge(me, "punch", 5, Times(0f, 0.10f, 0.28f, 0.38f, 0.46f, 0.80f), 0.28f, 0.46f, 0.80f);
            Android19Voice.PunchShout(me);
            VegetaKiSfx.Play(me, "android19_punch");
            if (due > 0f) { await Cmd.CustomScaledWait(due, due, false, default(CancellationToken)); }
            AttackCommand hit = await DamageCmd.Attack((decimal)Android19.PunchDamage).FromMonster(self).WithNoAttackerAnim()
                .WithHitFx(null, null, null)
                .WithHitVfxNode(VegetaFxKi.HitMaker(KiHitStyle.Fist, 1.1f, Ki, -1f))
                .Execute(null);
            // heals half the damage that got past Block (rounded down)
            int heal = Unblocked(hit, null) / 2;
            if (heal > 0 && me.IsAlive)
            {
                me.GetPower<Android19AbsorberPower>()?.FlashNow();
                PulseGold(me);
                await HealWhereHeStands(me, heal);
            }
        }

        public static async Task KiVolley(Android19 self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            Sprite2D s = VegetaCellStage.ModelSprite(me);
            Texture2D[] f = Frames("ki", 2);
            if (s != null && f != null)
            {
                Play(s, new Texture2D[] { f[0], f[1], f[1], f[1], f[1] }, Times(0f, 0.30f, 1.00f, 1.00f, 1.00f, 1.00f));
            }
            Android19Voice.Say(me, "ki_volley_line");
            VegetaKiSfx.Play(me, "android19_ki_volley");
            bool first = true;
            foreach (Creature t in targets)
            {
                if (s == null || t == null || !t.IsPlayer || !t.IsAlive) { continue; }
                try { VolleyFx(s, t, first); first = false; }
                catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            }
            // the first bolt leaves at 0.35 and lands 0.24 s later
            await Cmd.CustomScaledWait(0.59f, 0.59f, false, default(CancellationToken));
            await DamageCmd.Attack((decimal)Android19.VolleyDamage).WithHitCount(Android19.VolleyHits).FromMonster(self).WithNoAttackerAnim()
                .WithHitFx(null, null, null)
                .Execute(null);
        }

        public static async Task EnergyAbsorption(Android19 self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            Sprite2D s = VegetaCellStage.ModelSprite(me);
            Texture2D[] f = Frames("drain", 3);
            if (s != null && f != null)
            {
                Play(s, new Texture2D[] { f[0], f[1], f[2], f[1], f[0] }, Times(0f, 0.12f, 0.24f, DrainHold, DrainHold + 0.10f, DrainHold + 0.20f));
                SlideToPrey(me, 0.12f, 0.24f, DrainHold, DrainHold + 0.20f);
            }
            Android19Voice.Say(me, "drain");
            VegetaKiSfx.Play(me, "android19_absorption");
            await Cmd.CustomScaledWait(DrainStrike, DrainStrike, false, default(CancellationToken));
            // the drain motes leave the players at the strike
            try
            {
                bool first = true;   // one palm gem, however many players he drains
                foreach (Creature t in targets)
                {
                    if (t != null && t.IsPlayer && t.IsAlive)
                    {
                        DrainFx(me, t, first);
                        first = false;
                    }
                }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            AttackCommand hit = await DamageCmd.Attack((decimal)Android19.DrainDamage).FromMonster(self).WithNoAttackerAnim()
                .WithHitFx(null, null, null)
                .Execute(null);
            List<Creature> hitPlayers = new List<Creature>();
            int drained = Unblocked(hit, hitPlayers);
            Android19AbsorberPower absorber = me.GetPower<Android19AbsorberPower>();
            if (drained > 0 && me.IsAlive)
            {
                absorber?.FlashNow();
                await HealWhereHeStands(me, drained);
            }
            // takes up to 1 Ki from each Vegeta it hit (Ki = the game's Stars)
            foreach (Creature p in hitPlayers)
            {
                Player pl = p.Player;
                if (pl == null || !(pl.Character is VegetaMod.VegetaCode.Characters.Vegeta) || pl.PlayerCombatState == null) { continue; }
                int take = Math.Min(Android19.KiSteal, pl.PlayerCombatState.Stars);
                if (take <= 0) { continue; }
                absorber?.FlashNow();
                await PlayerCmd.LoseStars((decimal)take, pl);
            }
            float rest = DrainHold + 0.20f - DrainStrike - 0.3f;
            if (rest > 0f) { await Cmd.CustomScaledWait(rest, rest, false, default(CancellationToken)); }
        }

        public static async Task StealLifeforce(Android19 self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            Sprite2D s = VegetaCellStage.ModelSprite(me);
            Texture2D[] f = Frames("drain", 2);
            if (s != null && f != null)
            {
                Play(s, new Texture2D[] { f[0], f[1], f[1], f[1], f[0] }, Times(0f, 0.12f, LifeforceUp, LifeforceUp, LifeforceUp, LifeforceUp + 0.10f));
                try { GatherFx(s); } catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            }
            VegetaKiSfx.Play(me, "android19_steal_lifeforce");
            await Cmd.CustomScaledWait(LifeforceStrike, LifeforceStrike, false, default(CancellationToken));
            await DamageCmd.Attack((decimal)Android19.LifeforceDamage).FromMonster(self).WithNoAttackerAnim()
                .WithHitFx(null, null, null)
                .WithHitVfxNode(VegetaFxKi.HitMaker(KiHitStyle.Fist, 0.8f, Ki, -1f))
                .Execute(null);
            if (me.IsAlive) { Android19Voice.Say(me, "lifeforce"); }
            float rest = LifeforceUp + 0.10f - LifeforceStrike - 0.25f;
            if (rest > 0f) { await Cmd.CustomScaledWait(rest, rest, false, default(CancellationToken)); }
            PulseGold(me);
            await CreatureCmd.GainBlock(me, (decimal)Android19.LifeforceBlock, (ValueProp)8, null, false);
            await VegetaPowerCmd.Apply<Android19StealLifeforcePower>(me, (decimal)Android19.LifeforceCards, me, null, false);
        }

        public static async Task PowerSurge(Android19 self)
        {
            Creature me = self.Creature;
            Android19Voice.Say(me, "surge");
            VegetaKiSfx.Play(me, "android19_surge");
            bool aura = false;
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(me);
                NCombatRoom room = NCombatRoom.Instance;
                aura = room != null && VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Surge19(room.CombatVfxContainer, s, room.GetCreatureNode(me), delegate { return CanvasWorld(s, 481.5f, 1087f); },
                    delegate { StrengthPower p = me.GetPower<StrengthPower>(); return p != null && p.Amount > 0; }, delegate { return me.IsDead || s.HasMeta(Fallen); });
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            if (!aura) { CellVfxKit.PlayTransformFlash(me, Ki); }
            await Cmd.CustomScaledWait(0.35f, 0.35f, false, default(CancellationToken));
            await VegetaPowerCmd.Apply<StrengthPower>(me, (decimal)Android19.SurgeStrength, me, null, false);
            await CreatureCmd.GainBlock(me, (decimal)Android19.SurgeBlock, (ValueProp)8, null, false);
        }

        // the damage an attack got past Block, over all its hits; fills hitPlayers (if given) with the players it hit
        private static int Unblocked(AttackCommand hit, List<Creature> hitPlayers)
        {
            int total = 0;
            try
            {
                foreach (List<DamageResult> list in hit.Results)
                {
                    foreach (DamageResult r in list)
                    {
                        if (r == null) { continue; }
                        total += Math.Max(0, r.UnblockedDamage);
                        if (hitPlayers != null && r.Receiver != null && r.Receiver.IsPlayer && !hitPlayers.Contains(r.Receiver)) { hitPlayers.Add(r.Receiver); }
                    }
                }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            return total;
        }

        // ---------------- hurt

        public static void Hurt(Creature me)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(me);
                Texture2D[] f = Frames("hurt", 2);
                if (s == null || f == null) { return; }
                Play(s, new Texture2D[] { f[0], f[1], f[1], f[1], f[1] }, Times(0f, 0.10f, 0.42f, 0.42f, 0.42f, 0.42f));
                Tween flash = s.CreateTween();
                s.SelfModulate = new Color(2.2f, 2.2f, 2.2f);
                flash.TweenProperty(s, "self_modulate", Colors.White, 0.14);
                if (!s.HasMeta("vegeta_a19_offset")) { s.SetMeta("vegeta_a19_offset", s.Offset); }
                Vector2 o0 = (Vector2)s.GetMeta("vegeta_a19_offset");
                float push = 22f / Math.Max(0.001f, Math.Abs(s.GlobalScale.X));
                Tween tw = s.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(s)) { return; }
                    s.Offset = o0 + new Vector2(push * (t < 0.08f ? 1f : 1f - Mathf.Clamp((t - 0.08f) / 0.52f, 0f, 1f)), 0f);
                }), 0f, 0.6f, 0.6);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] hurt pose failed: " + ex.Message); }
        }

        public const float FallSeconds = 0.8f;
        private const string Fallen = "vegeta_a19_fallen";

        public static void Fall(Creature me)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(me);
                Texture2D[] h = Frames("hurt", 2), f = Frames("death", 4);
                if (s == null || h == null || f == null || s.HasMeta(Fallen)) { return; }
                Play(s, new Texture2D[] { h[0], f[0], f[1], f[2], f[3] }, Times(0f, 0.12f, 0.23f, 0.33f, 0.39f, 30f));
                s.SetMeta(Fallen, true);   // nothing takes his picture from here on
                bool landed = false;
                Tween tw = s.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!landed && t >= 0.33f) { landed = true; VegetaKiSfx.PlayFree("android19_fall"); }
                }), 0f, 4f, 4f);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (!GodotObject.IsInstanceValid(s) || me == null || !me.IsAlive) { return; }
                    s.RemoveMeta(Fallen);
                    Play(s, new Texture2D[] { h[1], h[1], h[1], h[1], h[1] }, Times(0f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f));
                })));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] fall failed: " + ex.Message); }
        }

        // ---------------- poses

        private static float[] Times(float a, float b, float c, float d, float e, float f)
        {
            return new float[] { a, b, c, d, e, f };
        }

        private static Texture2D[] Frames(string move, int count)
        {
            Texture2D[] t = new Texture2D[count];
            for (int i = 0; i < count; i++)
            {
                string p = Dir + "_" + move + "_" + (i + 1) + ".png";
                if (!ResourceLoader.Exists(p, "")) { GD.PrintErr("[Vegeta][Android19] missing " + p); return null; }
                t[i] = ResourceLoader.Load<Texture2D>(p, null, ResourceLoader.CacheMode.Reuse);
            }
            return t;
        }

        private static Texture2D Standing()
        {
            return ResourceLoader.Load<Texture2D>(StandingPath, null, ResourceLoader.CacheMode.Reuse);
        }

        private static void Play(Sprite2D s, Texture2D[] frames, float[] starts)
        {
            if (s == null || frames == null || s.HasMeta(Fallen)) { return; }
            Texture2D stand = Standing();
            if (stand == null) { return; }
            ulong id = s.GetInstanceId();
            int run = (s_run.ContainsKey(id) ? s_run[id] : 0) + 1;
            s_run[id] = run;
            s.Texture = frames[0];
            float end = starts[5];
            Tween tw = s.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                int v;
                if (!GodotObject.IsInstanceValid(s) || !s_run.TryGetValue(id, out v) || v != run) { return; }
                int fi = -1;
                for (int i = 0; i < 5; i++) { if (t >= starts[i] && t < starts[i + 1]) { fi = i; } }
                s.Texture = fi < 0 ? stand : frames[fi];
            }), 0f, end, end);
            tw.TweenCallback(Callable.From(new Action(delegate
            {
                int v;
                if (GodotObject.IsInstanceValid(s) && s_run.TryGetValue(id, out v) && v == run) { s.Texture = stand; s_run.Remove(id); }
            })));
        }

        private static bool SlideToPrey(Creature me, float inA, float inB, float holdTo, float outB)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(me);
                Node2D root = VegetaCellStage.ModelRoot(me);
                NCombatRoom room = NCombatRoom.Instance;
                Creature prey = null;
                foreach (Player p in me.CombatState.Players) { if (p.Creature != null && p.Creature.IsAlive) { prey = p.Creature; break; } }
                NCreature pn = room == null || prey == null ? null : room.GetCreatureNode(prey);
                if (s == null || root == null || pn == null) { return false; }
                Vector2 home = root.GlobalPosition;
                s_home[root.GetInstanceId()] = home;
                float h = CanvasH * Math.Abs(s.GlobalScale.Y);
                float side = pn.VfxSpawnPosition.X < home.X ? -1f : 1f;
                float dx = (pn.VfxSpawnPosition.X - side * 0.85f * h) - home.X;
                if (dx * side <= 0f) { return false; }
                Tween tw = root.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(root)) { return; }
                    float k = 0f;
                    if (t >= inA && t < inB) { float a = (t - inA) / (inB - inA); k = 1f - (1f - a) * (1f - a); }
                    else if (t >= inB && t < holdTo) { k = 1f; }
                    else if (t >= holdTo && t < outB) { float a = (t - holdTo) / (outB - holdTo); k = (1f - a) * (1f - a); }
                    root.GlobalPosition = new Vector2(home.X + dx * k, home.Y);
                }), 0f, outB, outB);
                tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.GlobalPosition = home; s_home.Remove(root.GetInstanceId()); } })));
                return true;
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] slide failed: " + ex.Message); return false; }
        }

        private static void GatherFx(Sprite2D s)
        {
            Node layer = s.GetParent();
            if (layer == null) { return; }
            Vector2 last = CanvasWorld(s, Gem2X, Gem2Y);
            Android19Ki.Gather(layer, delegate { if (GodotObject.IsInstanceValid(s) && s.IsInsideTree()) { last = CanvasWorld(s, Gem2X, Gem2Y); } return last; }, 0.34f * CanvasH * Math.Abs(s.GlobalScale.Y));
        }

        // a move's frames plus the lunge toward the first living player and back (Cell Jr.'s Rush dash, shorter)
        private static float Lunge(Creature me, string move, int count, float[] starts, float inA, float inB, float outB)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(me);
                Node2D root = VegetaCellStage.ModelRoot(me);
                Texture2D[] f = Frames(move, count);
                if (s == null || f == null) { return 0f; }
                Play(s, f, starts);
                NCombatRoom room = NCombatRoom.Instance;
                Creature prey = null;
                foreach (Player p in me.CombatState.Players) { if (p.Creature != null && p.Creature.IsAlive) { prey = p.Creature; break; } }
                NCreature pn = room == null || prey == null ? null : room.GetCreatureNode(prey);
                if (root == null || pn == null) { return inB; }
                Vector2 home = root.GlobalPosition;
                s_home[root.GetInstanceId()] = home;
                float h = CanvasH * Math.Abs(s.GlobalScale.Y);
                float side = pn.VfxSpawnPosition.X < home.X ? -1f : 1f;
                float dx = (pn.VfxSpawnPosition.X - side * 0.85f * h) - home.X;
                if (dx * side <= 0f) { return inB; }
                Tween tw = root.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(root)) { return; }
                    float k = 0f;
                    if (t >= inA && t < inB) { float a = (t - inA) / (inB - inA); k = 1f - (1f - a) * (1f - a); }
                    else if (t >= inB && t < inB + 0.06f) { k = 1f; }
                    else if (t >= inB + 0.06f && t < outB) { float a = (t - inB - 0.06f) / (outB - inB - 0.06f); k = (1f - a) * (1f - a); }
                    root.GlobalPosition = new Vector2(home.X + dx * k, home.Y);
                }), 0f, outB, outB);
                tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.GlobalPosition = home; s_home.Remove(root.GetInstanceId()); } })));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] " + move + " pose failed: " + ex.Message); }
            return inB;
        }

        // ---------------- drain effect: gold motes from the player into the red palm gem, the gem flares, a gold pulse on him

        // a point of his 950x1100 canvas in world space
        private static Vector2 CanvasWorld(Sprite2D s, float x, float y)
        {
            Vector2 local = new Vector2(x - CanvasW / 2f, y - CanvasH / 2f) + s.Offset;
            if (s.FlipH) { local.X = -local.X; }
            return s.GlobalPosition + local * s.GlobalScale;
        }

        private static Vector2 GemWorld(Sprite2D s)
        {
            return CanvasWorld(s, GemX, GemY);
        }

        // a soft gold pulse on him (a heal or a stance)
        private static void PulseGold(Creature me)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(me);
                if (s == null) { return; }
                Tween st = s.CreateTween();
                st.TweenProperty(s, "modulate", new Color(1.35f, 1.25f, 0.85f), 0.18);
                st.TweenProperty(s, "modulate", Colors.White, 0.3);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] gold pulse failed: " + ex.Message); }
        }

        private static void VolleyFx(Sprite2D s, Creature prey, bool palm)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature pn = room == null ? null : room.GetCreatureNode(prey);
            Node layer = s.GetParent();
            if (pn == null || layer == null) { return; }
            Vector2 to = pn.VfxSpawnPosition;
            Node2D holder = new Node2D { Name = "A19KiVolley" };
            layer.AddChild(holder, false, Node.InternalMode.Disabled);
            // the first ball gathers in his palm before it flies
            if (palm) { VegetaKiBall.Alone(layer, VegetaKiBall.Gold, 0.35f, 31,
                delegate (float t) { return GodotObject.IsInstanceValid(s) && s.IsInsideTree() ? CanvasWorld(s, PalmX - 12f, PalmY) : Vector2.Zero; },
                delegate (float t) { return GodotObject.IsInstanceValid(s) && s.IsInsideTree() && t >= 0.30f ? BallSize * (0.5f + 0.5f * VegetaKiBall.Rise(t, 0.30f, 0.35f)) : 0f; }); }
            Tween tw = holder.CreateTween();
            for (int i = 0; i < Android19.VolleyHits; i++)
            {
                int k = i;
                tw.TweenInterval(k == 0 ? 0.35f : 0.15f);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (!GodotObject.IsInstanceValid(s) || !GodotObject.IsInstanceValid(layer)) { return; }
                    KiBall(layer, CanvasWorld(s, PalmX, PalmY), to + new Vector2(0f, (k - 1) * 22f), k);
                })));
            }
            tw.TweenInterval(1.2f);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(holder)) { holder.QueueFree(); } })));
        }

        private static void KiBall(Node layer, Vector2 from, Vector2 to, int k)
        {
            ShaderMaterial paint = VegetaChargeOrb.Paint(VegetaKiBall.Gold, 1f);
            Sprite2D ball = VegetaChargeOrb.Make("A19KiBall", paint);
            ball.ZIndex = 31;
            layer.AddChild(ball, false, Node.InternalMode.Disabled);
            Vector2 ctrl = (from + to) / 2f + new Vector2(0f, k % 2 == 0 ? -40f : 25f);
            Tween t = ball.CreateTween();
            t.TweenMethod(Callable.From<float>(delegate (float u)
            {
                Vector2 p = from.Lerp(ctrl, u).Lerp(ctrl.Lerp(to, u), u);
                if (GodotObject.IsInstanceValid(ball) && ball.IsInsideTree()) { ball.Visible = true; VegetaChargeOrb.Place(ball, paint, p, BallSize, u * 0.24f + k, 1f, 1f); }
            }), 0f, 1f, 0.24);
            t.TweenCallback(Callable.From(new Action(delegate
            {
                if (GodotObject.IsInstanceValid(ball)) { ball.QueueFree(); }
                try
                {
                    if (!GodotObject.IsInstanceValid(layer)) { return; }
                    Android19Ki.Landing(layer, to, k);
                }
                catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] ki burst failed: " + ex.Message); }
            })));
        }

        // Steal Lifeforce absorbing a hit: gold motes from the attacker into his body, a gold pulse
        public static void LifeforceFx(Creature me, Creature from)
        {
            Sprite2D s = VegetaCellStage.ModelSprite(me);
            NCombatRoom room = NCombatRoom.Instance;
            NCreature mine = room == null ? null : room.GetCreatureNode(me);
            if (s == null || mine == null) { return; }
            Vector2 body = mine.VfxSpawnPosition;
            Motes(me, from, delegate { return body; }, 6, 0, 0f, false, "his body");
            PulseGold(me);
        }

        // Energy Absorption, from the strike on: a burst of 10 bits, then 4 more every 0.3 s until his hand drops; the palm gem takes them in
        private static void DrainFx(Creature me, Creature from, bool gem)
        {
            Sprite2D s = VegetaCellStage.ModelSprite(me);
            if (s == null) { return; }
            Vector2 last = GemWorld(s);
            Motes(me, from, delegate { if (GodotObject.IsInstanceValid(s) && s.IsInsideTree()) { last = GemWorld(s); } return last; }, 10, 4, DrainHold - DrainStrike - 0.3f, gem, "the palm gem");
            Tween st = s.CreateTween();
            st.TweenInterval(0.5f);
            st.TweenProperty(s, "modulate", new Color(1.35f, 1.25f, 0.85f), 0.18);
            st.TweenProperty(s, "modulate", Colors.White, 0.22);
        }

        // stolen ki from a player to a point on him; where = the log line's target
        private static void Motes(Creature me, Creature from, Func<Vector2> to, int first, int then, float seconds, bool gem, string where)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                Sprite2D s = VegetaCellStage.ModelSprite(me);
                NCreature pn = room == null || from == null ? null : room.GetCreatureNode(from);
                Node layer = s == null ? null : s.GetParent();
                if (pn == null || layer == null) { return; }
                Vector2 a = pn.VfxSpawnPosition;
                GD.Print("[Vegeta][Android19] drain fx: from " + a + " to " + where + " at " + to() + " (sprite at " + s.GlobalPosition + ", scale " + s.GlobalScale + ")");
                Android19Ki.Drain(layer, a, to, delegate { return me.IsAlive && from.IsAlive; }, first, then, seconds, gem, DrainHold - DrainStrike);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] drain fx failed: " + ex.Message); }
        }
    }
}
