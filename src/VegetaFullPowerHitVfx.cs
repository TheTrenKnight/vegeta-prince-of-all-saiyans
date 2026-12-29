using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaFullPowerHitVfx
    {
        public static Node2D FullPowerHit(Creature enemy)
        {
            try
            {
                int index = VegetaCombatPresentation._full_power_final_explosionHitIndex;
                VegetaCombatPresentation._full_power_final_explosionHitIndex = index + 1;
                Creature caster = VegetaCombatPresentation._full_power_final_explosionCaster;
                Sprite2D casterModel = VegetaCombatPresentation._full_power_final_explosionCasterModel;
                if (caster != null && GodotObject.IsInstanceValid(casterModel))
                {
                    VegetaCombatPresentation.TrySwapToPose(caster, casterModel, VegetaFormVisuals.ResolveAttackPosePath(caster), 0.45f);
                }
                Node2D holder = new Node2D();
                holder.Name = "VegetaFullPowerFinalExplosionFx";
                holder.ZIndex = 31;
                Vector2 chest;
                if (VegetaCombatPresentation.TryGetCreatureChestWorld(enemy, out chest))
                {
                    holder.TreeEntered += delegate
                    {
                        if (GodotObject.IsInstanceValid(holder))
                        {
                            holder.GlobalPosition = chest;
                        }
                    };
                }
                float slant = Mathf.DegToRad(index % 2 == 0 ? -22f : 18f);
                Vector2 way = new Vector2(Mathf.Cos(slant) * VegetaFxKi.SideOf(caster, enemy), Mathf.Sin(slant)), off = new Vector2(0f, -30f + (float)(index % 3) * 26f);

                Sprite2D streak = VegetaKiMoves.Tail(holder, VegetaKiMoves.Gold), ring = VegetaKiMoves.Ring(holder, VegetaKiMoves.Fire), burst = VegetaKiMoves.Ball(holder, VegetaKiMoves.Fire);
                VegetaKiMoves.Sparks sparks = new VegetaKiMoves.Sparks(holder, VegetaKiMoves.Fire, 16, 300f, 720f, 500f, 0.30f, 11 + index % 3);
                Tween tw = holder.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float u)
                {
                    if (!GodotObject.IsInstanceValid(holder) || !holder.IsInsideTree()) { return; }
                    Vector2 at = holder.GlobalPosition;
                    float p = VegetaKiMoves.Out(u / 0.16f);
                    VegetaKiMoves.SetTail(streak, at + off - way * 420f, at + off + way * (-330f + 680f * p), 30f, u, 20f, 1f - VegetaKiMoves.Win(u, 0.12f, 0.20f), true);
                    VegetaKiMoves.SetRing(ring, at, new Vector2(70f + 70f * p, 42f + 44f * p), u, 1f - VegetaKiMoves.Win(u, 0.08f, 0.25f), 1.4f);
                    VegetaKiMoves.SetBurst(burst, at, 62f, u, 0.34f, u + index % 3);
                    sparks.Set(at, u);
                }), 0f, 0.36f, 0.36f);
                tw.TweenCallback(Callable.From((Action)delegate
                {
                    if (GodotObject.IsInstanceValid(holder))
                    {
                        holder.QueueFree();
                    }
                }));
                return holder;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Vfx] FullPowerFinalExplosion hit failed: " + ex.Message);
                return null;
            }
        }
    }
}
