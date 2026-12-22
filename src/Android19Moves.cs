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
        private static readonly Color GemRed = new Color(0.95f, 0.12f, 0.1f);
        private static readonly Color MoteStart = new Color(1f, 0.55f, 0.1f);
        public const float PunchStrike = 0.46f, DrainStrike = 0.32f, DrainHold = 1.80f, LifeforceStrike = 0.32f, LifeforceUp = 0.95f;
        // the palm gem in the palm-up frame (android19_drain_2) on the 950x1100 canvas
        private const float Gem2X = 266.3f, Gem2Y = 517.6f;
        // the palm of the Ki Volley fire frame (android19_ki_2) on the 950x1100 canvas: the ki bolts start here
        private const float PalmX = 40f, PalmY = 290f;
        private static readonly Color KiCore = new Color(1f, 0.96f, 0.75f);
        private static readonly Dictionary<ulong, int> s_run = new Dictionary<ulong, int>();

        // ---------------- moves

        public static async Task DrainPunch(Android19 self, IReadOnlyList<Creature> targets)
        {
            Creature me = self.Creature;
            float due = Lunge(me, "punch", 5, Times(0f, 0.10f, 0.28f, 0.38f, 0.46f, 0.80f), 0.28f, 0.46f, 0.80f);
            Android19Voice.PunchShout(me);
            if (due > 0f) { await Cmd.CustomScaledWait(due, due, false, default(CancellationToken)); }
            VegetaKiSfx.Play(me, "gogeta_drive_hit");
            AttackCommand hit = await DamageCmd.Attack((decimal)Android19.PunchDamage).FromMonster(self).WithNoAttackerAnim()
                .WithHitFx("vfx/vfx_attack_blunt", null, null)
                .WithHitVfxNode(VegetaFxKi.HitMaker(KiHitStyle.Fist, 1.1f, Ki, -1f))
                .Execute(null);
            // heals half the damage that got past Block (rounded down)
            int heal = Unblocked(hit, null) / 2;
            if (heal > 0 && me.IsAlive)
            {
                me.GetPower<Android19AbsorberPower>()?.FlashNow();
                PulseGold(me);
                await CreatureCmd.Heal(me, (decimal)heal, true);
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
            Creature prey = null;
            foreach (Creature t in targets) { if (t != null && t.IsPlayer && t.IsAlive) { prey = t; break; } }
            try { if (s != null && prey != null) { VolleyFx(s, prey); } }
            catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            // the first bolt leaves at 0.35 and lands 0.24 s later
            await Cmd.CustomScaledWait(0.59f, 0.59f, false, default(CancellationToken));
            await DamageCmd.Attack((decimal)Android19.VolleyDamage).WithHitCount(Android19.VolleyHits).FromMonster(self).WithNoAttackerAnim()
                .WithHitFx("vfx/vfx_attack_blunt", null, null)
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
            VegetaKiSfx.Play(me, "cell_tail_drain");
            await Cmd.CustomScaledWait(DrainStrike, DrainStrike, false, default(CancellationToken));
            // the drain motes leave the players at the strike
            try
            {
                foreach (Creature t in targets)
                {
                    if (t != null && t.IsPlayer && t.IsAlive)
                    {
                        DrainFx(me, t);
                        if (s != null) { DrainStream(me, s, t, DrainHold - DrainStrike - 0.3f, 0.3f); }
                    }
                }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            AttackCommand hit = await DamageCmd.Attack((decimal)Android19.DrainDamage).FromMonster(self).WithNoAttackerAnim()
                .WithHitFx("vfx/vfx_attack_blunt", null, null)
                .Execute(null);
            List<Creature> hitPlayers = new List<Creature>();
            int drained = Unblocked(hit, hitPlayers);
            Android19AbsorberPower absorber = me.GetPower<Android19AbsorberPower>();
            if (drained > 0 && me.IsAlive)
            {
                absorber?.FlashNow();
                await CreatureCmd.Heal(me, (decimal)drained, true);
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
                try { GatherFx(s, 32, 0.12f, 0.35f); } catch (Exception ex) { VegetaLog.Caught(ex, "Android19Moves"); }
            }
            VegetaKiSfx.Play(me, "android19_steal_lifeforce");
            await Cmd.CustomScaledWait(LifeforceStrike, LifeforceStrike, false, default(CancellationToken));
            await DamageCmd.Attack((decimal)Android19.LifeforceDamage).FromMonster(self).WithNoAttackerAnim()
                .WithHitFx("vfx/vfx_attack_blunt", null, null)
                .WithHitVfxNode(VegetaFxKi.HitMaker(KiHitStyle.Fist, 0.8f, Ki, -1f))
                .Execute(null);
            Android19Voice.Say(me, "lifeforce");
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
            VegetaKiSfx.Play(me, "cell_solar_charge");
            CellVfxKit.PlayTransformFlash(me, Ki);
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
            if (s == null || frames == null) { return; }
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
                tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.GlobalPosition = home; } })));
                return true;
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] slide failed: " + ex.Message); return false; }
        }

        private static void DrainStream(Creature me, Sprite2D s, Creature prey, float seconds, float delay)
        {
            Node layer = s.GetParent();
            if (layer == null) { return; }
            Node2D holder = new Node2D { Name = "A19DrainStream" };
            layer.AddChild(holder, false, Node.InternalMode.Disabled);
            Tween tw = holder.CreateTween();
            if (delay > 0f) { tw.TweenInterval(delay); }
            int n = Math.Max(1, (int)(seconds / 0.3f));
            for (int i = 0; i < n; i++)
            {
                int k = i;
                if (k > 0) { tw.TweenInterval(0.3f); }
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (!GodotObject.IsInstanceValid(s) || !me.IsAlive || prey == null || !prey.IsAlive) { return; }
                    Motes(me, prey, GemWorld(s), 4, k % 3 == 2, null);
                })));
            }
            tw.TweenInterval(0.8f);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(holder)) { holder.QueueFree(); } })));
        }

        private static void GatherFx(Sprite2D s, int count, float start, float spread)
        {
            Node layer = s.GetParent();
            if (layer == null) { return; }
            Node2D holder = new Node2D { Name = "A19Gather" };
            layer.AddChild(holder, false, Node.InternalMode.Disabled);
            Tween tw = holder.CreateTween();
            tw.TweenInterval(start);
            tw.TweenCallback(Callable.From(new Action(delegate
            {
                if (!GodotObject.IsInstanceValid(s) || !GodotObject.IsInstanceValid(layer)) { return; }
                Vector2 c = CanvasWorld(s, Gem2X, Gem2Y);
                float r0 = 0.34f * CanvasH * Math.Abs(s.GlobalScale.Y);
                Random rnd = new Random();
                float last = 0f;
                for (int i = 0; i < count; i++)
                {
                    float a0 = (float)(rnd.NextDouble() * Math.PI * 2.0);
                    float r1 = r0 * (0.45f + 0.55f * (float)rnd.NextDouble());
                    float curl = (rnd.Next(2) == 0 ? -1f : 1f) * (0.35f + 0.5f * (float)rnd.NextDouble());
                    float size = 0.08f + 0.16f * (float)rnd.NextDouble();
                    float delay = spread * (float)rnd.NextDouble();
                    float fly = 0.28f + 0.14f * (float)rnd.NextDouble();
                    last = Math.Max(last, delay + fly);
                    Sprite2D orb = Glow(layer, c, size, Ki, false);
                    Sprite2D halo = Glow(layer, c, size * 1.7f, Ki, true);
                    orb.Modulate = new Color(Ki.R, Ki.G, Ki.B, 0f); halo.Modulate = new Color(Ki.R, Ki.G, Ki.B, 0f);
                    Tween t = orb.CreateTween();
                    t.TweenInterval(delay);
                    t.TweenMethod(Callable.From<float>(delegate (float u)
                    {
                        if (!GodotObject.IsInstanceValid(orb)) { return; }
                        float k = u * u;   // pulled in faster and faster
                        float r = r1 * (1f - k);
                        float ang = a0 + curl * k;
                        Vector2 p = c + new Vector2((float)Math.Cos(ang) * r, (float)Math.Sin(ang) * r * 0.8f);
                        float sc = size * (1f - 0.45f * k);
                        Color col = Ki.Lerp(GemRed, k);
                        float al = u < 0.15f ? u / 0.15f : 1f;
                        orb.GlobalPosition = p; orb.GlobalScale = new Vector2(sc, sc); orb.Modulate = new Color(col.R, col.G, col.B, al);
                        if (GodotObject.IsInstanceValid(halo)) { halo.GlobalPosition = p; halo.GlobalScale = new Vector2(sc * 1.7f, sc * 1.7f); halo.Modulate = new Color(Ki.R, Ki.G, Ki.B, 0.5f * al); }
                    }), 0f, 1f, fly);
                    t.TweenCallback(Callable.From(new Action(delegate
                    {
                        if (GodotObject.IsInstanceValid(orb)) { orb.QueueFree(); }
                        if (GodotObject.IsInstanceValid(halo)) { halo.QueueFree(); }
                    })));
                }
                Sprite2D gem = Glow(layer, c, 0.08f, GemRed, false);
                gem.Modulate = new Color(GemRed.R, GemRed.G, GemRed.B, 0f);
                Tween gt = gem.CreateTween();
                gt.TweenInterval(Math.Max(0.05f, last - 0.12f));
                gt.TweenProperty(gem, "modulate:a", 0.95f, 0.08);
                gt.Parallel().TweenProperty(gem, "global_scale", new Vector2(0.5f, 0.5f), 0.18).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
                gt.TweenInterval(0.2f);
                gt.TweenProperty(gem, "modulate:a", 0f, 0.2);
                gt.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(gem)) { gem.QueueFree(); } })));
            })));
            tw.TweenInterval(spread + 1.5f);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(holder)) { holder.QueueFree(); } })));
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
                tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.GlobalPosition = home; } })));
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

        private static void VolleyFx(Sprite2D s, Creature prey)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature pn = room == null ? null : room.GetCreatureNode(prey);
            Node layer = s.GetParent();
            if (pn == null || layer == null) { return; }
            Vector2 to = pn.VfxSpawnPosition;
            Node2D holder = new Node2D { Name = "A19KiVolley" };
            layer.AddChild(holder, false, Node.InternalMode.Disabled);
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
            Sprite2D halo = Glow(layer, from, 0.9f, Ki, true);
            Sprite2D ball = Glow(layer, from, 0.42f, Ki, false);
            Sprite2D core = Glow(layer, from, 0.22f, KiCore, false);
            Vector2 ctrl = (from + to) / 2f + new Vector2(0f, k % 2 == 0 ? -40f : 25f);
            Tween t = ball.CreateTween();
            t.TweenMethod(Callable.From<float>(delegate (float u)
            {
                Vector2 p = from.Lerp(ctrl, u).Lerp(ctrl.Lerp(to, u), u);
                foreach (Sprite2D g in new Sprite2D[] { halo, ball, core }) { if (GodotObject.IsInstanceValid(g)) { g.GlobalPosition = p; } }
            }), 0f, 1f, 0.24);
            t.TweenCallback(Callable.From(new Action(delegate
            {
                foreach (Sprite2D g in new Sprite2D[] { halo, ball, core }) { if (GodotObject.IsInstanceValid(g)) { g.QueueFree(); } }
                try
                {
                    if (!GodotObject.IsInstanceValid(layer)) { return; }
                    Node2D at = VegetaCellSparks.NewHolder(layer, to, "A19KiBurst", 31);
                    VegetaCellSparks.SpawnBoltImpact(at, KiCore, Ki, 1.0f);
                    Sprite2D flash = Glow(layer, to, 0.35f, Ki, false);
                    Tween ft = flash.CreateTween();
                    ft.TweenProperty(flash, "global_scale", new Vector2(0.9f, 0.9f), 0.14).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
                    ft.Parallel().TweenProperty(flash, "modulate:a", 0f, 0.22);
                    ft.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(flash)) { flash.QueueFree(); } })));
                    Tween at2 = at.CreateTween();
                    at2.TweenInterval(1.0f);
                    at2.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(at)) { at.QueueFree(); } })));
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
            Motes(me, from, mine.VfxSpawnPosition, 6, false, "his body");
            PulseGold(me);
        }

        private static void DrainFx(Creature me, Creature from)
        {
            Sprite2D s = VegetaCellStage.ModelSprite(me);
            if (s == null) { return; }
            Motes(me, from, GemWorld(s), 10, true, "the palm gem");
        }

        // drain motes from a player to a point on him; gemFlare = the red palm gem flares when they arrive; where = the log line's target
        // (null: no log line, for Steal Lifeforce's stream of small bursts)
        private static void Motes(Creature me, Creature from, Vector2 b, int count, bool gemFlare, string where)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                Sprite2D s = VegetaCellStage.ModelSprite(me);
                NCreature pn = room == null || from == null ? null : room.GetCreatureNode(from);
                if (room == null || s == null || pn == null) { return; }
                Node layer = s.GetParent();
                if (layer == null) { return; }
                Vector2 a = pn.VfxSpawnPosition;
                if (where != null) GD.Print("[Vegeta][Android19] drain fx: from " + a + " to " + where + " at " + b + " (sprite at " + s.GlobalPosition + ", scale " + s.GlobalScale + ")");
                Vector2 ctrl = (a + b) / 2f + new Vector2(0f, -200f);
                for (int i = 0; i < count; i++)
                {
                    int k = i;
                    Sprite2D orb = Glow(layer, a, 0.3f, MoteStart, false);
                    Sprite2D halo = Glow(layer, a, 0.45f, Ki, true);
                    Tween t = orb.CreateTween();
                    t.TweenInterval(0.03f * k);
                    t.TweenMethod(Callable.From<float>(delegate (float u)
                    {
                        if (!GodotObject.IsInstanceValid(orb)) { return; }
                        Vector2 p = a.Lerp(ctrl, u).Lerp(ctrl.Lerp(b, u), u) + new Vector2(0f, (float)Math.Sin(u * Math.PI * 2.0 + k) * 14f);
                        float sc = 0.3f - 0.12f * u;
                        Color c = MoteStart.Lerp(GemRed, u);
                        float al = u < 1f ? 1f : 0f;
                        orb.GlobalPosition = p; orb.GlobalScale = new Vector2(sc, sc); orb.Modulate = new Color(c.R, c.G, c.B, al);
                        if (GodotObject.IsInstanceValid(halo)) { halo.GlobalPosition = p; halo.GlobalScale = new Vector2(sc * 1.5f, sc * 1.5f); halo.Modulate = new Color(Ki.R, Ki.G, Ki.B, 0.6f * al); }
                    }), 0f, 1f, 0.45);
                    t.TweenCallback(Callable.From(new Action(delegate
                    {
                        if (GodotObject.IsInstanceValid(orb)) { orb.QueueFree(); }
                        if (GodotObject.IsInstanceValid(halo)) { halo.QueueFree(); }
                    })));
                }
                if (!gemFlare) { return; }
                // the gem flares red when the motes arrive, then a soft gold pulse
                Sprite2D gem = Glow(layer, b, 0.08f, GemRed, false);
                gem.Modulate = new Color(GemRed.R, GemRed.G, GemRed.B, 0f);
                Tween gt = gem.CreateTween();
                gt.TweenInterval(0.42f);
                gt.TweenProperty(gem, "modulate:a", 0.95f, 0.08);
                gt.Parallel().TweenProperty(gem, "global_scale", new Vector2(0.55f, 0.55f), 0.18).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
                gt.TweenInterval(0.25f);
                gt.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(gem)) { gem.QueueFree(); } })));
                Tween st = s.CreateTween();
                st.TweenInterval(0.5f);
                st.TweenProperty(s, "modulate", new Color(1.35f, 1.25f, 0.85f), 0.18);
                st.TweenProperty(s, "modulate", Colors.White, 0.22);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] drain fx failed: " + ex.Message); }
        }

        private static Sprite2D Glow(Node layer, Vector2 at, float scale, Color tint, bool additive)
        {
            Sprite2D g = new Sprite2D
            {
                Texture = VegetaFxKit.KiGlow(),
                Material = additive ? VegetaFxKit.Additive() : null,
                Modulate = new Color(tint.R, tint.G, tint.B, 1f),
                ZIndex = 30
            };
            layer.AddChild(g, false, Node.InternalMode.Disabled);
            g.GlobalPosition = at;
            g.GlobalScale = new Vector2(scale, scale);
            return g;
        }
    }
}
