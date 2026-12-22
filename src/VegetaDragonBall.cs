using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Energy counter = an orange Dragon Ball.
    // - Counter: replaces VegetaPatchCode.EnergyCounter in VegetaEnergyOrbReadyHook (textures, then this).
    // - VegetaDragonBallRefreshPatch: after each RefreshLabel.
    public static class VegetaDragonBall
    {
        private const string Stars = "res://images/ui/combat/energy_counters/vegeta/vegeta_db_stars_";

        public static void Counter(NEnergyCounter counter)
        {
            VegetaPatchCode.EnergyCounter(counter);
            Apply(counter);
        }

        public static void Apply(NEnergyCounter counter)
        {
            try
            {
                Player player = VegetaGameInternals.Get<Player>(VegetaGameInternals.EnergyCounterPlayer, counter);
                if (!VegetaPatchCode.IsVegeta(player) || player.PlayerCombatState == null)
                {
                    return;
                }
                int energy = player.PlayerCombatState.Energy;
                int shown = Math.Max(0, Math.Min(7, energy));
                TextureRect layer = counter.GetNodeOrNull<TextureRect>("Layers/Layer4");
                string path = Stars + shown + ".png";
                if (layer != null && ResourceLoader.Exists(path, ""))
                {
                    Texture2D tex = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                    if (tex != null)
                    {
                        layer.Texture = tex;
                    }
                }
                Control root = counter.GetNodeOrNull<Control>("%Layers");
                if (root == null)
                {
                    return;
                }
                // the game's own rule for the whole counter: grey at 0 Energy, otherwise untinted
                root.Modulate = energy == 0 ? Colors.DarkGray : Colors.White;
                Stack<Node> todo = new Stack<Node>();
                todo.Push(root);
                while (todo.Count > 0)
                {
                    foreach (Node n in todo.Pop().GetChildren(false))
                    {
                        CanvasItem item = n as CanvasItem;
                        if (item != null)
                        {
                            item.Modulate = Colors.White;
                        }
                        todo.Push(n);
                    }
                }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaDragonBall");
            }
        }
    }
}
