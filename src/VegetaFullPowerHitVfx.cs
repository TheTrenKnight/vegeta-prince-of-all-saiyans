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
        private static Texture2D s_burstTex;

        private static Material Additive()
        {
            return VegetaCombatPresentation.CreateAdditiveMaterial() as Material;
        }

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
                Color core = VegetaCombatPresentation.FinalExplosionCore;
                Color edge = VegetaCombatPresentation.FinalExplosionEdge;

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
                float rotation = Mathf.DegToRad(index % 2 == 0 ? -22f : 18f);
                float y = -30f + (float)(index % 3) * 26f;

                // B: glow, core streak, white pop
                Sprite2D glow = VegetaCombatPresentation.CreateWhiteGlow(0f) as Sprite2D;
                if (glow != null)
                {
                    glow.Modulate = new Color(1f, 0.62f, 0.16f, 0.85f);
                    glow.Scale = new Vector2(3.4f, 0.75f);
                    glow.Position = new Vector2(-80f, y);
                    glow.Rotation = rotation;
                    glow.ZIndex = 0;
                    holder.AddChild(glow);
                }
                Sprite2D streak = new Sprite2D();
                streak.Texture = VegetaCombatPresentation.CreateStreakTexture() as Texture2D;
                streak.Centered = true;
                streak.Material = Additive();
                streak.Modulate = new Color(1f, 0.98f, 0.92f, 1f);
                streak.Scale = new Vector2(3f, 2.7f);
                streak.Position = new Vector2(-80f, y);
                streak.Rotation = rotation;
                streak.ZIndex = 1;
                holder.AddChild(streak);
                Sprite2D flash = new Sprite2D();
                flash.Texture = VegetaCombatPresentation.GetKiGlowTexture() as Texture2D;
                flash.Centered = true;
                flash.Material = Additive();
                flash.Modulate = new Color(1f, 1f, 1f, 1f);
                flash.Scale = new Vector2(0.27f, 0.27f);
                flash.Position = new Vector2(6f, y);
                flash.ZIndex = 2;
                holder.AddChild(flash);
                Tween ft = flash.CreateTween();
                ft.SetParallel(true);
                ft.TweenProperty(flash, "scale", new Vector2(0.9f, 0.9f), 0.072).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
                ft.TweenProperty(flash, "modulate:a", 0f, 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                ft.Chain().TweenCallback(Callable.From((Action)delegate
                {
                    if (GodotObject.IsInstanceValid(flash))
                    {
                        flash.QueueFree();
                    }
                }));

                Tween tw = holder.CreateTween();
                tw.SetParallel(true);
                tw.TweenProperty(streak, "position", new Vector2(92f, y), 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                tw.TweenProperty(streak, "modulate:a", 0f, 0.2).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
                if (glow != null)
                {
                    tw.TweenProperty(glow, "position", new Vector2(92f, y), 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                    tw.TweenProperty(glow, "modulate:a", 0f, 0.2).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
                }

                // C: gold burst, ring, shards on the chest
                if (s_burstTex == null)
                {
                    s_burstTex = VegetaCombatPresentation.CreateRadialGlowTexture(128, new Color(1f, 0.8f, 0.42f, 1f), edge) as Texture2D;
                }
                Sprite2D burst = new Sprite2D();
                burst.Texture = s_burstTex;
                burst.Centered = true;
                burst.Material = Additive();
                burst.Modulate = new Color(1f, 0.9f, 0.62f, 1f);
                burst.Scale = new Vector2(0.5f, 0.5f);
                burst.ZIndex = -1;
                holder.AddChild(burst);
                tw.TweenProperty(burst, "scale", new Vector2(1.9f, 1.9f), 0.1).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
                tw.TweenProperty(burst, "modulate:a", 0f, 0.25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                VegetaCombatPresentation.SpawnBlastRing(holder, core, edge, 2f, 0.62f, 0.25f);
                VegetaCombatPresentation.SpawnBlastShards(holder, 8, core, edge, 0.8f, 150f, 320f, 0.25f);

                tw.Chain().TweenCallback(Callable.From((Action)delegate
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
