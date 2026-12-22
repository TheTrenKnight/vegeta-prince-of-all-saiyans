using System;
using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxSetup
	{
		private const string Sfx = "res://Vegeta/Audio/sfx/combat/";

		private static HashSet<string> Ids(string[] cards)
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string text in cards)
			{
				hashSet.Add("VEGETAMOD-VEGETA_" + text);
			}
			return hashSet;
		}

		private static void Attack(Dictionary<string, ValueTuple<string, string, float>> table, string card, string file, string player, float db)
		{
			table["VEGETAMOD-VEGETA_" + card] = new ValueTuple<string, string, float>("res://Vegeta/Audio/sfx/combat/attack_windup/" + file, player, db);
		}

		private static void Skill(Dictionary<string, ValueTuple<string, string>> table, string card, string file, string player)
		{
			table["VEGETAMOD-VEGETA_" + card] = new ValueTuple<string, string>("res://Vegeta/Audio/sfx/combat/" + file, player);
		}

		public static void Fill()
		{
			Dictionary<string, ValueTuple<string, string, float>> dictionary = new Dictionary<string, ValueTuple<string, string, float>>(StringComparer.OrdinalIgnoreCase);
			Attack(dictionary, "ENERGY_RINGS", "sfx_consecutive_energy_blast_a.wav", "ConsecutiveEnergyBlastSfx", -1f);
			Attack(dictionary, "GALICK_GUN", "sfx_galick_gun_a.wav", "GalickGunSfx", -3f);
			Attack(dictionary, "BIG_BANG_ATTACK", "sfx_big_bang_attack_a.wav", "BigBangAttackSfx", -3f);
			Attack(dictionary, "FINAL_SHINE_ATTACK", "sfx_final_shine_attack_a.wav", "GalickGunSfx", -3f);
			Attack(dictionary, "FATHER_SON_GALICK_GUN", "sfx_galick_gun_a.wav", "GalickGunSfx", -3f);
			VegetaCombatPresentation.SpecialAttackSfxOverrides = dictionary;
			Dictionary<string, ValueTuple<string, string>> dictionary2 = new Dictionary<string, ValueTuple<string, string>>(StringComparer.OrdinalIgnoreCase);
			Skill(dictionary2, "MAJIN", "charge/sfx_majin_a.wav", "MajinSfx");
			Skill(dictionary2, "THE_LEGENDARY_SUPER_SAIYAN", "charge/sfx_transform_ssj_a.wav", "TransformSfx");
			Skill(dictionary2, "SUPER_SAIYAN_GOD_TRANSFORM", "charge/sfx_transform_divine_a.wav", "DivineTransformSfx");
			Skill(dictionary2, "ARTIFICIAL_MUTATION", "charge/sfx_transform_ss4_a.wav", "Ss4TransformSfx");
			Skill(dictionary2, "ULTRA_EGO", "charge/sfx_transform_ui_a.wav", "UiTransformSfx");
			Skill(dictionary2, "ULTRA_EGO_DESTROYER", "charge/sfx_transform_ui_a.wav", "UiTransformSfx");
			Skill(dictionary2, "BATTLE_ARMOR", "skill/sfx_battle_armor.wav", "BattleArmorSfx");
			VegetaCombatPresentation.SpecialSkillSfxOverrides = dictionary2;
			VegetaCombatPresentation.GalickGunPoseCardIds = Ids(new string[3] { "GALICK_GUN", "FINAL_SHINE_ATTACK", "FATHER_SON_GALICK_GUN" });
			VegetaCombatPresentation.GalickGunPoseOriginalTextures = new Dictionary<ulong, Texture2D>();
			VegetaCombatPresentation.GalickGunPoseOriginalPositions = new Dictionary<ulong, Vector2>();
			VegetaCombatPresentation.GalickGunPoseOriginalScales = new Dictionary<ulong, Vector2>();
			VegetaCombatPresentation.DragonTint = new Color(0.45f, 1.25f, 0.55f, 1f);
			VegetaCombatPresentation.KiDefaultColor = new Color(1f, 0.62f, 0.16f, 1f);
			VegetaCombatPresentation.FinalExplosionCore = new Color(1f, 0.94f, 0.68f, 1f);
			VegetaCombatPresentation.FinalExplosionEdge = new Color(1f, 0.52f, 0.1f, 1f);
		}
	}
}
