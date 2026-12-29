using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.FriezaForce
{
    // Drawings: res://Vegeta/Images/Dodoria/dodoria_<pose>[_scouter].png, 2200x1700 with the floor at 1640 and his feet at x 1100
    // (the charge poses 2200x2200, floor 2140; the flying one 2300x2300, turned fists down like his aura needs it). He faces the
    // players (left).
    internal sealed class DodoriaStage
    {
        internal const string Dir = "res://Vegeta/Images/Dodoria/dodoria_";
        internal const float Unit = 0.2057f;
        internal const float FlyTurn = 124f;             // how far the flying drawing was turned

        // his aura's outline round each pose, in the format of VegetaKiAuraPoses
        internal const string Outlines =
            "dodoria_base 61 1760 1124 1107 124;dodoria_dip 116 1760 1184 1002 84;dodoria_breath_1_in 19 1760 1127 984 167;dodoria_breath 56 1760 1202 984 152;dodoria_settle 129 1760 1315 966 56;"
            + "dodoria_strike_1_windup 320 1760 1334 936 66;dodoria_strike_2_lunge 45 1760 1354 841 112;dodoria_strike -190 1760 1419 793 107;dodoria_strike_4_pull -51 1760 1396 823 94;"
            + "dodoria_flee 291 1760 1304 786 232;dodoria_flee_0_start 403 1760 1363 853 194;"
            + "dodoria_fire_1_pull 143 1760 1208 815 197;dodoria_fire_1a_in 143 1760 1208 815 197;dodoria_fire_1b_load 143 1760 1208 815 197;"
            + "dodoria_fire_2_push -29 1760 1206 918 178;dodoria_fire_2b_ease -29 1760 1206 918 178;"
            + "dodoria_fire_3_blast -420 1760 1604 768 267;dodoria_fire_3a_recoil -420 1760 1604 768 267;dodoria_fire_3b_push -420 1760 1604 768 267;"
            + "dodoria_buster 0 2270 1000 954 272;dodoria_buster_2_land 0 2270 1002 946 264;dodoria_buster_2_strain -19 2270 1000 984 285;"
            + "dodoria_fly 224 2020 793 1198 83";

        private static readonly string[] Both =
        {
            "base", "dip", "settle", "hurt_1_impact", "hurt", "hurt_3_recover", "rush", "buster_2_land", "buster", "buster_2_strain", "fire_1a_in", "fire_1_pull", "fire_1b_load",
            "fire_2_push", "fire_3_blast", "fire_3b_push", "fire_3a_recoil", "fire_2b_ease", "spike_1_coil", "spike_swing", "spike_3_back", "spike_4_hit", "spike_5_hit", "breath_1_in",
            "breath_3_puff", "breath_4_back", "wave_1_lunge", "mouth_wave", "wave_3_push", "wave_4_ease", "plea_1_drop", "plea", "plea_3_shake", "plea_4_shake", "flee_0_start", "flee",
            "fly", "down_1_reel", "down_2_fall", "down_3_land", "down"
        };
        // only ever shown with it on, only ever shown without it
        private static readonly string[] Single = { "read_1_raise", "read", "breath", "strike_1_windup", "strike_2_lunge", "strike", "strike_4_pull" };

        internal static IEnumerable<string> AllPictures()
        {
            return Both.Select(n => Dir + n + ".png").Concat(Both.Select(n => Dir + n + "_scouter.png")).Concat(Single.Select(n => Dir + n + ".png"));
        }

        private static readonly Dictionary<string, Texture2D> Pictures = new Dictionary<string, Texture2D>();

        // the game resets the fight (VegetaFightReset): up to 89 pictures, about 175 MB, are let go
        internal static void ForgetFights() { Pictures.Clear(); }

        private static readonly ConditionalWeakTable<Creature, DodoriaStage> Stages = new ConditionalWeakTable<Creature, DodoriaStage>();

        internal readonly Creature Me;
        internal readonly Sprite2D S;
        internal readonly NCreature Node;
        internal readonly NCombatRoom Room;
        private readonly Vector2 _ground;                // his feet, in the space his picture lies in
        internal bool Scouter;                           // his picture still wears it
        internal bool Begging;                           // he stays on his knees
        internal bool Fallen;
        internal DodoriaAct Now;                         // the move that is running
        private int _turn;                               // counts who took the picture last

        private DodoriaStage(Dodoria self, Sprite2D s, NCreature node, NCombatRoom room)
        {
            Me = self.Creature; S = s; Node = node; Room = room; Scouter = !self.ScouterGone; Begging = self.Begged;
            _ground = s.Position + new Vector2(0f, 790f * Unit);
        }

        // null: nothing of him is on the screen
        internal static DodoriaStage Of(Dodoria self)
        {
            Creature me = self == null ? null : self.Creature;
            NCombatRoom room = NCombatRoom.Instance;
            if (me == null || room == null) { return null; }
            DodoriaStage st;
            if (Stages.TryGetValue(me, out st)) { if (st.There && st.Room == room) { return st; } }
            NCreature node = room.GetCreatureNode(me);
            Sprite2D s = node == null ? null : VegetaCellStage.ModelSprite(me);
            if (s == null || !GodotObject.IsInstanceValid(s) || !s.IsInsideTree() || room.CombatVfxContainer == null) { return null; }
            st = new DodoriaStage(self, s, node, room);
            Stages.Remove(me); Stages.Add(me, st);
            return st;
        }

        internal bool There { get { return S != null && GodotObject.IsInstanceValid(S) && S.IsInsideTree(); } }

        // screen units in one of his units
        internal float G { get { return Mathf.Max(0.05f, Mathf.Abs(S.GlobalScale.Y) / Unit); } }

        internal Vector2 Global(float x, float y) { return S.GetParent<Node2D>().ToGlobal(_ground + new Vector2(x, y)); }
        internal Vector2 Global(Vector2 u) { return Global(u.X, u.Y); }
        internal Vector2 Local(Vector2 global) { return S.GetParent<Node2D>().ToLocal(global) - _ground; }

        // ---------------- his picture

        private Texture2D Picture(string pose)
        {
            string path = Dir + pose + (Scouter && Array.IndexOf(Single, pose) < 0 ? "_scouter" : "") + ".png";
            Texture2D t;
            if (Pictures.TryGetValue(path, out t) && GodotObject.IsInstanceValid(t)) { return t; }
            if (!ResourceLoader.Exists(path, "")) { GD.PrintErr("[Vegeta][Dodoria] missing " + path); return null; }
            t = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
            Pictures[path] = t;
            return t;
        }

        // the drawing's spot <spot> (canvas) lies on <at>, and it is turned <deg> degrees clockwise round that spot
        internal void PutAt(string pose, Vector2 at, float deg, Vector2 spot)
        {
            if (!There) { return; }
            Texture2D t = Picture(pose);
            if (t == null) { return; }
            if (S.Texture != t) { S.Texture = t; }
            float r = Mathf.DegToRad(deg);
            S.Rotation = r;
            S.Position = _ground + at + ((t.GetSize() * 0.5f - spot) * Unit).Rotated(r);
        }

        // standing <x> units to the side
        internal void Put(string pose, float x = 0f)
        {
            float floor = pose.StartsWith("buster") ? 2140f : 1640f;
            PutAt(pose, new Vector2(x, 0f), 0f, new Vector2(1100f, floor));
        }

        // where a canvas spot of the picture he shows is on the screen
        internal Vector2 Spot(float x, float y) { return S.Texture == null ? S.GlobalPosition : S.ToGlobal(new Vector2(x, y) - S.Texture.GetSize() * 0.5f); }

        internal void Rest()
        {
            if (!There || Fallen) { return; }
            S.Material = null;
            Put(Begging ? "plea" : "base");
        }

        internal int Take() { return ++_turn; }
        internal bool Mine(int turn) { return turn == _turn && There; }

        // ---------------- his moves

        // draws <frame> every step for <seconds>; from <free> on the picture may be taken by something else (a hurt pose)
        internal DodoriaAct Begin(IReadOnlyList<Creature> targets, float seconds, float free, Action<DodoriaAct, float> frame)
        {
            if (Now != null) { Now.Stop(); }
            DodoriaAct a = new DodoriaAct(this, targets, seconds, free);
            Now = a;
            a.Start(frame);
            return a;
        }

        internal bool Busy { get { return Now != null && !Now.Free; } }
    }

    // One move of his: its clock, whom it goes for, and the pens its effects are drawn with.
    internal sealed class DodoriaAct
    {
        internal readonly DodoriaStage St;
        internal readonly List<NCreature> Prey = new List<NCreature>();     // the living players
        internal readonly Vector2 Foot, Body;                               // the first one of them: the ground under it, the middle of its body
        internal VegetaKiScene K;
        internal VegetaKiPen F, B;                                          // before everyone, behind everyone
        internal bool Stay;                                                 // his picture stays as the move leaves it
        private readonly ulong _born = Time.GetTicksMsec();
        private readonly float _seconds, _free;
        private readonly int _turn;
        private readonly bool[] _done = new bool[24];
        private float _t = -1f;
        private bool _over;
        internal Action After;

        internal DodoriaAct(DodoriaStage st, IReadOnlyList<Creature> targets, float seconds, float free)
        {
            St = st; _seconds = seconds; _free = free; _turn = st.Take();
            if (targets != null)
            {
                foreach (Creature c in targets)
                {
                    NCreature n = c == null || !c.IsPlayer || !c.IsAlive ? null : st.Room.GetCreatureNode(c);
                    if (n != null && GodotObject.IsInstanceValid(n) && n.Visuals != null) { Prey.Add(n); }
                }
            }
            Prey.Sort((a, b) => b.GlobalPosition.X.CompareTo(a.GlobalPosition.X));   // the nearest first
            if (Prey.Count > 0)
            {
                Foot = st.Local(VegetaKiScene.Floor(Prey[0]));
                Vector2 mid = st.Local(Prey[0].VfxSpawnPosition);
                Body = new Vector2(Foot.X, VegetaFxKit.IsVegeta(Prey[0].Entity) ? Foot.Y - 184.4f : mid.Y);
            }
            else { Foot = new Vector2(-944f, 0f); Body = Foot + new Vector2(0f, -184.4f); }
        }

        internal bool Mine { get { return St.Mine(_turn); } }
        internal bool Free { get { return _over || _t >= _free; } }
        internal float T { get { return _over ? _seconds : _t >= 0f ? _t : (Time.GetTicksMsec() - _born) / 1000f; } }

        internal void Start(Action<DodoriaAct, float> frame)
        {
            K = VegetaKiScene.Run(St.Room.CombatVfxContainer, St.S, St.G, _seconds, false, delegate (VegetaKiScene k, float t)
            {
                _t = t;
                if (!St.There || St.Fallen || St.Me.IsDead) { k.Stop(); return; }
                frame(this, t);
            });
            if (K == null) { _over = true; return; }
            F = K.Front;
            Node under = St.Room.BackCombatVfxContainer;
            B = K.Back = new VegetaKiPen(under ?? St.Room.CombatVfxContainer, "DodoriaBehind", 0);
            K.After = delegate
            {
                _over = true;
                if (St.Now == this) { St.Now = null; }
                if (After != null) { After(); }
                if (!Stay && St.Mine(_turn)) { St.Rest(); }
            };
        }

        internal void Stop() { if (K != null) { K.Stop(); } }

        internal bool Once(int i) { if (_done[i]) { return false; } _done[i] = true; return true; }

        internal Vector2 P(float x, float y) { return St.Global(x, y); }
        internal Vector2 P(Vector2 u) { return St.Global(u); }

        internal void Put(string pose, float x = 0f) { if (St.Mine(_turn)) { St.Put(pose, x); } }
        internal void PutAt(string pose, Vector2 at, float deg, Vector2 spot) { if (St.Mine(_turn)) { St.PutAt(pose, at, deg, spot); } }

        // which pose of a list of (pose, seconds) is on at <t>
        internal static string At((string, float)[] list, float t)
        {
            foreach ((string pose, float seconds) in list) { if (t < seconds) { return pose; } t -= seconds; }
            return "base";
        }

        // everyone he hits is pushed back <by> units
        internal void Push(float by)
        {
            foreach (NCreature n in Prey)
            {
                if (GodotObject.IsInstanceValid(n)) { K.Move(n, new Vector2(-by / Mathf.Max(0.05f, St.G), 0f)); }
            }
        }

        // a Vegeta keeps his hurt pose for <seconds>, unless his Block takes all of the <damage>
        internal void Wince(float seconds, int damage)
        {
            foreach (NCreature n in Prey)
            {
                if (!GodotObject.IsInstanceValid(n) || n.Visuals == null || n.Entity == null || !n.Entity.IsAlive || n.Entity.Block >= damage || !VegetaFxKit.IsVegeta(n.Entity)) { continue; }
                Sprite2D s = n.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                if (s != null) { VegetaFxMotion.SwapPose(n.Entity, s, VegetaFormVisuals.ResolveHurtPosePath(n.Entity), seconds); }
            }
        }

        // the left edge of the screen, in screen units
        internal float Edge { get { return St.S.GetViewport().GetVisibleRect().Position.X; } }

        // ---------------- waiting on the same clock as the pictures
        internal static async Task Until(DodoriaAct a, float t)
        {
            float rest = a == null ? 0f : t - a.T;
            if (rest > 0.005f) { await Cmd.CustomScaledWait(rest, rest, false, default(CancellationToken)); }
        }
    }
}
