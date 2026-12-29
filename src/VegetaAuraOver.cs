using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace VegetaMod.VegetaCode.Presentation
{
    internal sealed class VegetaAuraOver
    {
        private static readonly HashSet<ulong> s_all = new HashSet<ulong>();
        private Node2D _over, _one, _two, _body;      // his front aura and stones; the lightning; what hangs on his sprite (bolts, flames)

        internal static void ForgetFights() { s_all.Clear(); }

        // after the aura has gone to his place, before its layers are put to theirs
        internal void Frame(Node2D aura, Sprite2D model, Creature who)
        {
            Node holder = model.GetParent();
            if (holder == null) { return; }
            if (_over == null || !GodotObject.IsInstanceValid(_over))
            {
                if (_over != null || !Company(who)) { return; }
                Make(aura, holder);
            }
            Last(holder);
            // while a move shows a copy of him in another place, the layers lie as they do alone
            bool copy = !ReferenceEquals(VegetaKiAura.Shown(model), model);
            _over.ZIndex = model.ZIndex; _one.ZIndex = copy ? 1 : 0; _two.ZIndex = _body.ZIndex = copy ? 2 : 0;
            _one.GlobalTransform = _two.GlobalTransform = aura.GlobalTransform; _one.Visible = _two.Visible = aura.Visible; _one.Modulate = _two.Modulate = aura.Modulate;
            _body.GlobalTransform = model.GlobalTransform; _body.Visible = model.Visible; _body.Modulate = model.Modulate;
            Take(aura, null); Take(model, "VegetaEgoBolts"); Take(model, "VegetaDestroyerFlamesFront");
        }

        internal void Sweep(Node2D aura, Sprite2D model)
        {
            if (_over == null || !GodotObject.IsInstanceValid(_over)) { return; }
            Take(aura, null); Take(model, "VegetaEgoBolts"); Take(model, "VegetaDestroyerFlamesFront");
        }

        // another player in the same row
        private static bool Company(Creature who)
        {
            NCombatRoom room = NCombatRoom.Instance;
            if (who == null || who.Player == null || room == null || !GodotObject.IsInstanceValid(room)) { return false; }
            foreach (NCreature node in room.CreatureNodes)
            {
                if (node != null && GodotObject.IsInstanceValid(node) && node.Entity != null && node.Entity != who && node.Entity.Player != null) { return true; }
            }
            return false;
        }

        private void Make(Node2D aura, Node holder)
        {
            Node2D over = new Node2D(); over.Name = "VegetaAuraOver";
            _one = new Node2D(); _two = new Node2D(); _body = new Node2D();
            over.AddChild(_one); over.AddChild(_two); over.AddChild(_body);
            holder.AddChild(over);
            _over = over;
            s_all.Add(over.GetInstanceId());
            aura.TreeExiting += delegate   // it goes with his aura
            {
                if (!GodotObject.IsInstanceValid(over) || !aura.IsQueuedForDeletion()) { return; }
                s_all.Remove(over.GetInstanceId()); over.Visible = false; over.QueueFree();
            };
        }

        // over everything else he has; a fusion's aura has its own holder beside this one
        private void Last(Node holder)
        {
            for (int i = holder.GetChildCount(false) - 1; i >= 0; i--)
            {
                Node one = holder.GetChild(i, false);
                if (ReferenceEquals(one, _over)) { return; }
                if (!s_all.Contains(one.GetInstanceId())) { holder.MoveChild(_over, -1); return; }
            }
        }

        // the layers above his body that are not here yet: they keep their place on him; new ones come when he changes form
        private void Take(Node from, string name)
        {
            for (int i = 0; i < from.GetChildCount(false); i++)
            {
                CanvasItem one = from.GetChild(i, false) as CanvasItem;
                if (one == null || one.IsQueuedForDeletion()) { continue; }
                int z = one is Node2D ? ((Node2D)one).ZIndex : 0;
                if (z != 1 && z != 2 || name != null && !one.Name.ToString().StartsWith(name, StringComparison.Ordinal)) { continue; }
                one.Reparent(name != null ? _body : z == 1 ? _one : _two, false);
                one.ZIndex = 0;
                i--;
            }
        }
    }
}
