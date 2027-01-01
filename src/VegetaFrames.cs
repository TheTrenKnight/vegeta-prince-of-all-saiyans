using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Godot.Collections;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaFrames
	{
		private struct FfPoints
		{
			public Vector2 Palm;

			public Vector2 Back;

			public Vector2 Front;

			public bool OwnRaise;
		}

		private const string Dir = "res://Vegeta/Images/Charui/";

		private const string FadeNodeName = "VegetaPoseCrossfade";

		private const string FireSuffix = "_galick_gun_pose.png";

		private const string EvolvedFire = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved_galick_gun_pose.png";

		private const string Ssj4Fire = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_4_galick_gun_pose.png";

		private static readonly System.Collections.Generic.Dictionary<string, string[]> InFrames;

		private static readonly System.Collections.Generic.Dictionary<string, float[]> InSeconds;

		private static readonly System.Collections.Generic.Dictionary<string, string[]> OutFrames;

		private static readonly System.Collections.Generic.Dictionary<string, float[]> OutSeconds;

		private static readonly float[] FallSeconds;

		private static readonly System.Collections.Generic.Dictionary<string, string[]> FallFrom;

		private static readonly HashSet<string> AllFrames;

		private static readonly System.Collections.Generic.Dictionary<ulong, Tween> Playing;

		private static readonly System.Collections.Generic.Dictionary<ulong, Texture2D> Target;

		private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Loaded;

		private static readonly System.Collections.Generic.Dictionary<ulong, Texture2D> Shown;

		private static readonly System.Collections.Generic.Dictionary<string, HashSet<string>> FramesOf;

		private static readonly HashSet<string> Requested;

		private static string s_owner;

		private static readonly List<string> s_recent;

		// each Vegeta in the fight and the form whose pictures are held for him
		private static readonly System.Collections.Generic.Dictionary<Creature, string> s_formOf = new System.Collections.Generic.Dictionary<Creature, string>();

		private static readonly System.Collections.Generic.Dictionary<string, Vector2> OwnPalms;

		private static readonly Vector2 BaseFfPalm;

		private static readonly Vector2 SharedFfPalm;

		private static readonly Vector2 Ssj3FfPalm;

		private static readonly Vector2 MajinFfBack;

		private static readonly Vector2 MajinFfFront;

		private static readonly Vector2 MajinFfPalm;

		private static readonly Vector2 SharedFfBack;

		private static readonly Vector2 SharedFfFront;

		private static readonly Vector2 Ssj3FfBack;

		private static readonly Vector2 Ssj3FfFront;

		private static readonly System.Collections.Generic.Dictionary<string, FfPoints> OwnFf;

		private static readonly System.Collections.Generic.Dictionary<string, Vector2> BallPoints;

		private static readonly Vector2 BaseFist;

		private static readonly System.Collections.Generic.Dictionary<string, Vector2> Fists;

		private static readonly System.Collections.Generic.Dictionary<Creature, ulong> Held;

		private static readonly System.Collections.Generic.Dictionary<Creature, string> HeldFrom;

		// the game resets the fight (VegetaFightReset): the old fight's creatures are let go
		public static void ForgetFights() { Held.Clear(); HeldFrom.Clear(); Playing.Clear(); Target.Clear(); Shown.Clear(); }

		static VegetaFrames()
		{
			InFrames = new System.Collections.Generic.Dictionary<string, string[]>();
			InSeconds = new System.Collections.Generic.Dictionary<string, float[]>();
			OutFrames = new System.Collections.Generic.Dictionary<string, string[]>();
			OutSeconds = new System.Collections.Generic.Dictionary<string, float[]>();
			FallSeconds = new float[2] { 0.08f, 0.08f };
			FallFrom = new System.Collections.Generic.Dictionary<string, string[]>();
			AllFrames = new HashSet<string>();
			Playing = new System.Collections.Generic.Dictionary<ulong, Tween>();
			Target = new System.Collections.Generic.Dictionary<ulong, Texture2D>();
			Loaded = new System.Collections.Generic.Dictionary<string, Texture2D>();
			Shown = new System.Collections.Generic.Dictionary<ulong, Texture2D>();
			FramesOf = new System.Collections.Generic.Dictionary<string, HashSet<string>>();
			Requested = new HashSet<string>();
			s_owner = "vegeta_combat_model";
			s_recent = new List<string>();
			OwnPalms = new System.Collections.Generic.Dictionary<string, Vector2>
			{
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_galick_gun_pose.png",
					new Vector2(1490f, 728f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_majin_galick_gun_pose.png",
					new Vector2(1609f, 858f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_1_galick_gun_pose.png",
					new Vector2(1609f, 858f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_vegeta_galick_gun_pose.png",
					new Vector2(1468f, 867f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_3_galick_gun_pose.png",
					new Vector2(1441f, 886f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_2_galick_gun_pose.png",
					new Vector2(1609f, 858f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_ultra_ego_galick_gun_pose.png",
					new Vector2(1609f, 858f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_ultra_ego_destroyer_galick_gun_pose.png",
					new Vector2(1345f, 868f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_god_galick_gun_pose.png",
					new Vector2(1590f, 905f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_galick_gun_pose.png",
					new Vector2(1740f, 890f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved_galick_gun_pose.png",
					new Vector2(1665f, 995f)
				}
			};
			BaseFfPalm = new Vector2(1690f, 855f);
			SharedFfPalm = new Vector2(1440f, 800f);
			Ssj3FfPalm = new Vector2(1438f, 834f);
			MajinFfBack = new Vector2(345f, 910f);
			MajinFfFront = new Vector2(1710f, 915f);
			MajinFfPalm = new Vector2(1831f, 818f);
			SharedFfBack = new Vector2(576f, 304f);
			SharedFfFront = new Vector2(1648f, 656f);
			Ssj3FfBack = new Vector2(528f, 730f);
			Ssj3FfFront = new Vector2(1556f, 799f);
			OwnFf = new System.Collections.Generic.Dictionary<string, FfPoints>
			{
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model.png",
					new FfPoints
					{
						Palm = BaseFfPalm,
						Back = new Vector2(575f, 345f),
						Front = new Vector2(1570f, 690f),
						OwnRaise = true
					}
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_vegeta.png",
					new FfPoints
					{
						Palm = new Vector2(1492f, 769f),
						Back = new Vector2(610f, 410f),
						Front = new Vector2(1640f, 770f),
						OwnRaise = true
					}
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_god.png",
					new FfPoints
					{
						Palm = new Vector2(1590f, 975f), Back = new Vector2(672f, 430f), Front = new Vector2(1572f, 820f), OwnRaise = true
					}
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue.png",
					new FfPoints
					{
						Palm = new Vector2(1560f, 1020f), Back = new Vector2(640f, 420f), Front = new Vector2(1640f, 780f), OwnRaise = true
					}
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved.png",
					new FfPoints
					{
						Palm = new Vector2(1440f, 860f), Back = new Vector2(640f, 490f), Front = new Vector2(1620f, 830f), OwnRaise = true
					}
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_ultra_ego.png",
					new FfPoints
					{
						Palm = MajinFfPalm,
						Back = MajinFfBack,
						Front = MajinFfFront,
						OwnRaise = true
					}
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_ultra_ego_destroyer.png",
					new FfPoints
					{
						Palm = new Vector2(1385f, 805f),
						Back = new Vector2(405f, 880f),
						Front = new Vector2(1800f, 955f),
						OwnRaise = true
					}
				}
			};
			BallPoints = new System.Collections.Generic.Dictionary<string, Vector2>
			{
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_majin_power_ball_pose.png",
					new Vector2(0.0435f, 0.566f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_1_power_ball_pose.png",
					new Vector2(0.0435f, 0.566f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_vegeta_power_ball_pose.png",
					new Vector2(0.1177f, 0.2515f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_2_power_ball_pose.png",
					new Vector2(0.0435f, 0.566f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_3_power_ball_pose.png",
					new Vector2(0.0352f, 0.491f)
				},
				{ "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_god_power_ball_pose.png", new Vector2(0.1396f, 0.2285f) },
				{ "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_power_ball_pose.png", new Vector2(0.1616f, 0.2441f) },
				{ "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved_power_ball_pose.png", new Vector2(0.1592f, 0.2271f) },
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_4_power_ball_pose.png",
					new Vector2(0.1138f, 0.5176f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_ultra_ego_power_ball_pose.png",
					new Vector2(0.0435f, 0.566f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_ultra_ego_destroyer_power_ball_pose.png",
					new Vector2(-0.0313f, 0.4346f)
				}
			};
			BaseFist = new Vector2(1975f, 1145f);
			Fists = new System.Collections.Generic.Dictionary<string, Vector2>(StringComparer.OrdinalIgnoreCase)
			{
				{ "res://Vegeta/Images/Charui/vegeta_combat_model_attack_pose.png", BaseFist },
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_majin_attack_pose.png",
					new Vector2(1490f, 800f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_1_attack_pose.png",
					new Vector2(1490f, 800f)
				},
				{ "res://Vegeta/Images/Charui/vegeta_combat_model_super_vegeta_attack_pose.png", new Vector2(1985f, 1145f) },
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_2_attack_pose.png",
					new Vector2(1490f, 800f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_3_attack_pose.png",
					new Vector2(1415f, 885f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_4_attack_pose.png",
					new Vector2(860f, 1110f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_attack_pose.png",
					new Vector2(1390f, 800f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved_attack_pose.png",
					new Vector2(1560f, 1180f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_god_attack_pose.png",
					new Vector2(1230f, 1660f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_ultra_ego_attack_pose.png",
					new Vector2(1490f, 800f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_ultra_ego_destroyer_attack_pose.png",
					new Vector2(1010f, 1410f)
				},
				{
					"res://Vegeta/Images/Charui/vegeta_combat_model_great_ape_attack_pose.png",
					new Vector2(1290f, 1250f)
				}
			};
			Held = new System.Collections.Generic.Dictionary<Creature, ulong>();
			HeldFrom = new System.Collections.Generic.Dictionary<Creature, string>();
			string text = "res://Vegeta/Images/Charui/vegeta_combat_model.png";
			string pose = "res://Vegeta/Images/Charui/vegeta_combat_model_attack_pose.png";
			string text2 = "res://Vegeta/Images/Charui/vegeta_combat_model_hurt_pose.png";
			string pose2 = "res://Vegeta/Images/Charui/vegeta_combat_model_galick_gun_charge_pose.png";
			string pose3 = "res://Vegeta/Images/Charui/vegeta_combat_model_galick_gun_pose.png";
			string pose4 = "res://Vegeta/Images/Charui/vegeta_combat_model_power_ball_pose.png";
			string text3 = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose.png";
			string text4 = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose.png";
			Lead(InFrames, InSeconds, pose, new string[2] { "strike_2_windup", "strike_3_lunge" }, new float[2] { 0.06f, 0.04f });
			Lead(OutFrames, OutSeconds, pose, new string[1] { "strike_5_recovery" }, new float[1] { 0.08f });
			LeadBigBang("vegeta_combat_model", "");
			Lead(InFrames, InSeconds, text2, new string[1] { "hurt_2_impact" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, text2, new string[1] { "hurt_4_recover" }, new float[1] { 0.08f });
			Lead(InFrames, InSeconds, pose2, new string[1] { "galick_2_turn" }, new float[1] { 0.06f });
			Lead(InFrames, InSeconds, pose3, new string[1] { "galick_4_thrust" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, pose3, new string[1] { "galick_6_recovery" }, new float[1] { 0.08f });
			Lead(InFrames, InSeconds, pose4, new string[1] { "pb_2_gather" }, new float[1] { 0.06f });
			Lead(OutFrames, OutSeconds, pose4, new string[1] { "pb_4_throw" }, new float[1] { 0.06f });
			Lead(InFrames, InSeconds, text3, new string[1] { "ff_2_spread" }, new float[1] { 0.06f });
			Lead(InFrames, InSeconds, text4, new string[1] { "ff_4_bringin" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, text4, new string[1] { "ff_6_recovery" }, new float[1] { 0.08f });
			s_owner = "vegeta_combat_model_great_ape";
			string pose5 = "res://Vegeta/Images/Charui/vegeta_combat_model_great_ape_attack_pose.png";
			string pose6 = "res://Vegeta/Images/Charui/vegeta_combat_model_great_ape_hurt_pose.png";
			Lead(InFrames, InSeconds, pose5, new string[2] { "ape_strike_2_windup", "ape_strike_3_lunge" }, new float[2] { 0.06f, 0.04f });
			Lead(OutFrames, OutSeconds, pose5, new string[1] { "ape_strike_5_recovery" }, new float[1] { 0.08f });
			Lead(InFrames, InSeconds, pose6, new string[1] { "ape_hurt_2_impact" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, pose6, new string[1] { "ape_hurt_4_recover" }, new float[1] { 0.08f });
			s_owner = "vegeta_combat_model";
			Fall(new string[2] { text, text2 }, "defeat_2_stagger", "defeat_3_fall");
			s_owner = "vegeta_combat_model_majin";
			string text5 = "res://Vegeta/Images/Charui/vegeta_combat_model_majin";
			Lead(InFrames, InSeconds, text5 + "_attack_pose.png", new string[2] { "majin_strike_2_windup", "majin_strike_3_lunge" }, new float[2] { 0.06f, 0.04f });
			Lead(OutFrames, OutSeconds, text5 + "_attack_pose.png", new string[1] { "majin_strike_5_recovery" }, new float[1] { 0.08f });
			LeadBigBang(s_owner, "majin_");
			Lead(InFrames, InSeconds, text5 + "_hurt_pose.png", new string[1] { "majin_hurt_2_impact" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, text5 + "_hurt_pose.png", new string[1] { "majin_hurt_4_recover" }, new float[1] { 0.08f });
			Lead(InFrames, InSeconds, text5 + "_galick_gun_charge_pose.png", new string[1] { "majin_galick_2_turn" }, new float[1] { 0.06f });
			Lead(InFrames, InSeconds, text5 + "_galick_gun_pose.png", new string[1] { "majin_galick_4_thrust" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, text5 + "_galick_gun_pose.png", new string[1] { "majin_galick_6_recovery" }, new float[1] { 0.08f });
			Lead(InFrames, InSeconds, text5 + "_power_ball_pose.png", new string[1] { "majin_pb_2_gather" }, new float[1] { 0.06f });
			Lead(OutFrames, OutSeconds, text5 + "_power_ball_pose.png", new string[1] { "majin_pb_4_throw" }, new float[1] { 0.06f });
			Lead(InFrames, InSeconds, text3.Replace(".png", "_majin.png"), new string[1] { "majin_ff_2_spread" }, new float[1] { 0.06f });
			Lead(InFrames, InSeconds, text4.Replace(".png", "_majin.png"), new string[1] { "majin_ff_4_bringin" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, text4.Replace(".png", "_majin.png"), new string[1] { "majin_ff_6_recovery" }, new float[1] { 0.08f });
			Fall(new string[2]
			{
				text5 + ".png",
				text5 + "_hurt_pose.png"
			}, "defeat_2_stagger", "defeat_3_fall");
			Form("vegeta_combat_model_super_vegeta", "_super_vegeta", "sv_");
			Form("vegeta_combat_model_super_saiyan_1", "_ssj", "ssj1_", "ssj_", "ssj1_galick_6_recovery", "ssj_ff_6_recovery");
			Form("vegeta_combat_model_super_saiyan_2", "_ssj2", "ssj2_", "ssj2_", "ssj2_galick_6_recovery", "ssj2_ff_6_recovery");
			Form("vegeta_combat_model_super_saiyan_3", "_ssj3", "ssj3_", "ssj3_", "ssj3_settle", "ssj3_settle");
			Form("vegeta_combat_model_super_saiyan_4", "_ssj4", "ssj4_", "ssj4_", "ssj4_galick_6_recovery", "ssj4_settle");
			Form("vegeta_combat_model_super_saiyan_god", "_god", "god_");
			Form("vegeta_combat_model_super_saiyan_blue", "_blue", "blue_");
			Form("vegeta_combat_model_super_saiyan_blue_evolved", "_evolved", "evolved_", "evolved_", "evolved_galick_6_recovery", "evolved_settle");
			Form("vegeta_combat_model_ultra_ego", "_ue", "ue_");
			Form("vegeta_combat_model_ultra_ego_destroyer", "_destroyer", "ued_");
			GogetaPunch("vegeta_combat_model_gogeta", "gogeta_");
			GogetaPunch("vegeta_combat_model_gogeta_super_saiyan", "gogeta_ssj_");
			GogetaPunch("vegeta_combat_model_gogeta_blue", "gogeta_blue_");
			GogetaPunch("vegeta_combat_model_gogeta_super_saiyan_4", "gogeta_ssj4_");
			VegetaBlock("vegeta_combat_model", "");
			VegetaBlock("vegeta_combat_model_majin", "majin_");
			VegetaBlock("vegeta_combat_model_super_saiyan_1", "ssj1_");
			VegetaBlock("vegeta_combat_model_super_vegeta", "sv_");
			VegetaBlock("vegeta_combat_model_super_saiyan_2", "ssj2_");
			VegetaBlock("vegeta_combat_model_super_saiyan_3", "ssj3_");
			VegetaBlock("vegeta_combat_model_super_saiyan_god", "god_");
			VegetaBlock("vegeta_combat_model_super_saiyan_blue", "blue_");
			VegetaBlock("vegeta_combat_model_super_saiyan_blue_evolved", "evolved_");
			VegetaBlock("vegeta_combat_model_super_saiyan_4", "ssj4_");
			VegetaBlock("vegeta_combat_model_ultra_ego", "ue_");
			VegetaBlock("vegeta_combat_model_ultra_ego_destroyer", "ued_");
			VegetaBlock("vegeta_combat_model_great_ape", "ape_");
			VegetaBlock("vegeta_combat_model_vegito", "vegito_");
			VegetaBlock("vegeta_combat_model_vegito_super_saiyan", "vegito_ssj_");
			VegetaBlock("vegeta_combat_model_vegito_super_saiyan_4", "vegito_ssj4_");
			VegetaBlock("vegeta_combat_model_vegito_blue", "vegito_blue_");
			VegetaCharge("vegeta_combat_model", "");
			VegetaCharge("vegeta_combat_model_majin", "majin_");
			VegetaCharge("vegeta_combat_model_super_saiyan_1", "ssj1_");
			VegetaCharge("vegeta_combat_model_super_vegeta", "sv_");
			VegetaCharge("vegeta_combat_model_super_saiyan_2", "ssj2_");
			VegetaCharge("vegeta_combat_model_super_saiyan_3", "ssj3_");
			VegetaCharge("vegeta_combat_model_super_saiyan_god", "god_");
			VegetaCharge("vegeta_combat_model_super_saiyan_blue", "blue_");
			VegetaCharge("vegeta_combat_model_super_saiyan_blue_evolved", "evolved_");
			VegetaCharge("vegeta_combat_model_super_saiyan_4", "ssj4_");
			VegetaCharge("vegeta_combat_model_ultra_ego", "ue_");
			VegetaCharge("vegeta_combat_model_ultra_ego_destroyer", "ued_");
			VegetaCharge("vegeta_combat_model_great_ape", "ape_");
			VegetaCharge("vegeta_combat_model_gogeta", "gogeta_");
			VegetaCharge("vegeta_combat_model_gogeta_super_saiyan", "gogeta_ssj_");
			VegetaCharge("vegeta_combat_model_gogeta_super_saiyan_4", "gogeta_ssj4_");
			VegetaCharge("vegeta_combat_model_gogeta_blue", "gogeta_blue_");
			VegetaTaunt("vegeta_combat_model", "");
			VegetaTaunt("vegeta_combat_model_majin", "majin_");
			VegetaTaunt("vegeta_combat_model_super_saiyan_1", "ssj1_");
			VegetaTaunt("vegeta_combat_model_super_saiyan_2", "ssj2_");
			VegetaTaunt("vegeta_combat_model_ultra_ego", "ue_");
			VegetaTaunt("vegeta_combat_model_super_vegeta", "sv_");
			VegetaTaunt("vegeta_combat_model_super_saiyan_3", "ssj3_");
			VegetaTaunt("vegeta_combat_model_super_saiyan_god", "god_");
			VegetaTaunt("vegeta_combat_model_super_saiyan_blue", "blue_");
			VegetaTaunt("vegeta_combat_model_super_saiyan_blue_evolved", "evolved_");
			VegetaTaunt("vegeta_combat_model_super_saiyan_4", "ssj4_");
			VegetaTaunt("vegeta_combat_model_ultra_ego_destroyer", "ued_");
			VegetaTaunt("vegeta_combat_model_great_ape", "ape_");
			VegetaDiveKick("vegeta_combat_model", "");
			VegetaDiveKick("vegeta_combat_model_majin", "majin_");
			VegetaDiveKick("vegeta_combat_model_super_saiyan_1", "ssj1_");
			VegetaDiveKick("vegeta_combat_model_super_vegeta", "sv_");
			VegetaDiveKick("vegeta_combat_model_super_saiyan_2", "ssj2_");
			VegetaDiveKick("vegeta_combat_model_super_saiyan_3", "ssj3_");
			VegetaDiveKick("vegeta_combat_model_super_saiyan_god", "god_");
			VegetaDiveKick("vegeta_combat_model_super_saiyan_blue", "blue_");
			VegetaDiveKick("vegeta_combat_model_super_saiyan_blue_evolved", "evolved_");
			VegetaDiveKick("vegeta_combat_model_super_saiyan_4", "ssj4_");
			VegetaDiveKick("vegeta_combat_model_ultra_ego", "ue_");
			VegetaDiveKick("vegeta_combat_model_ultra_ego_destroyer", "ued_");
			VegetaDiveKick("vegeta_combat_model_great_ape", "ape_");
			VegetaDragonThrow("vegeta_combat_model", "");
			VegetaDragonThrow("vegeta_combat_model_majin", "majin_");
			VegetaDragonThrow("vegeta_combat_model_super_saiyan_1", "ssj1_");
			VegetaDragonThrow("vegeta_combat_model_super_vegeta", "sv_");
			VegetaDragonThrow("vegeta_combat_model_super_saiyan_2", "ssj2_");
			VegetaDragonThrow("vegeta_combat_model_super_saiyan_3", "ssj3_");
			VegetaDragonThrow("vegeta_combat_model_super_saiyan_god", "god_");
			VegetaDragonThrow("vegeta_combat_model_super_saiyan_blue", "blue_");
			VegetaDragonThrow("vegeta_combat_model_super_saiyan_blue_evolved", "evolved_");
			VegetaDragonThrow("vegeta_combat_model_super_saiyan_4", "ssj4_");
			VegetaDragonThrow("vegeta_combat_model_ultra_ego", "ue_");
			VegetaDragonThrow("vegeta_combat_model_ultra_ego_destroyer", "ued_");
			VegetaDragonThrow("vegeta_combat_model_great_ape", "ape_");
			VegetaUppercut("vegeta_combat_model", "");
			VegetaUppercut("vegeta_combat_model_majin", "majin_");
			VegetaUppercut("vegeta_combat_model_super_saiyan_1", "ssj1_");
			VegetaUppercut("vegeta_combat_model_super_vegeta", "sv_");
			VegetaUppercut("vegeta_combat_model_super_saiyan_2", "ssj2_");
			VegetaUppercut("vegeta_combat_model_super_saiyan_3", "ssj3_");
			VegetaUppercut("vegeta_combat_model_super_saiyan_god", "god_");
			VegetaUppercut("vegeta_combat_model_super_saiyan_blue", "blue_");
			VegetaUppercut("vegeta_combat_model_super_saiyan_blue_evolved", "evolved_");
			VegetaUppercut("vegeta_combat_model_super_saiyan_4", "ssj4_");
			VegetaUppercut("vegeta_combat_model_ultra_ego", "ue_");
			VegetaUppercut("vegeta_combat_model_ultra_ego_destroyer", "ued_");
			VegetaUppercut("vegeta_combat_model_great_ape", "ape_");
			s_owner = "vegeta_combat_model";
		}

		private static void VegetaUppercut(string model, string prefix)
		{
			s_owner = model;
			string pose = "res://Vegeta/Images/Charui/" + model + "_uppercut_pose.png";
			Lead(InFrames, InSeconds, pose, new string[2]
			{
				prefix + "uppercut_1_crouch",
				prefix + "uppercut_2_coil"
			}, new float[2] { 0.06f, 0.08f });
			Lead(OutFrames, OutSeconds, pose, new string[1] { prefix + "uppercut_4_recover" }, new float[1] { 0.12f });
		}

		private static void VegetaDragonThrow(string model, string prefix)
		{
			s_owner = model;
			string pose = "res://Vegeta/Images/Charui/" + model + "_dragonthrow_pose.png";
			Lead(InFrames, InSeconds, pose, new string[3]
			{
				prefix + "dragonthrow_1_reach",
				prefix + "dragonthrow_2_grab",
				prefix + "dragonthrow_3_swing"
			}, Secs3(0.06f, 0.08f, 0.08f));
			Lead(OutFrames, OutSeconds, pose, new string[1] { prefix + "dragonthrow_5_recover" }, new float[1] { 0.12f });
		}

		private static void VegetaDiveKick(string model, string prefix)
		{
			s_owner = model;
			string pose = "res://Vegeta/Images/Charui/" + model + "_divekick_pose.png";
			Lead(InFrames, InSeconds, pose, new string[2]
			{
				prefix + "divekick_1_crouch",
				prefix + "divekick_2_leap"
			}, new float[2] { 0.06f, 0.05f });
			Lead(OutFrames, OutSeconds, pose, new string[1] { prefix + "divekick_2_leap" }, new float[1] { 0.08f });
		}

		private static void VegetaTaunt(string model, string prefix)
		{
			s_owner = model;
			string pose = "res://Vegeta/Images/Charui/" + model + "_taunt_pose.png";
			Lead(InFrames, InSeconds, pose, new string[2]
			{
				prefix + "taunt_1_down",
				prefix + "taunt_2_fold"
			}, new float[2] { 0.06f, 0.06f });
			Lead(OutFrames, OutSeconds, pose, new string[1] { prefix + "taunt_2_fold" }, new float[1] { 0.08f });
		}

		private static void VegetaCharge(string model, string prefix)
		{
			s_owner = model;
			string pose = "res://Vegeta/Images/Charui/" + model + "_charge_pose.png";
			if (prefix == "" || prefix == "ssj2_" || prefix == "ssj3_")
			{
				Lead(InFrames, InSeconds, pose, new string[2] { prefix + "charge_3_ease", prefix + "charge_1_tighten" }, new float[2] { 0.05f, 0.08f });
				Lead(OutFrames, OutSeconds, pose, new string[2] { prefix + "charge_1_tighten", prefix + "charge_3_ease" }, new float[2] { 0.06f, 0.12f });
				return;
			}
			if (prefix == "sv_")
			{
				Lead(InFrames, InSeconds, pose, new string[3] { "sv_charge_0_rise", "sv_charge_1_tighten", "sv_charge_2_clench" }, new float[3] { 0.04f, 0.06f, 0.04f });
				Lead(OutFrames, OutSeconds, pose, new string[3] { "sv_charge_2_unclench", "sv_charge_3_ease", "sv_charge_4_settle" }, new float[3] { 0.04f, 0.08f, 0.04f });
				return;
			}
			Lead(InFrames, InSeconds, pose, new string[1] { prefix + "charge_1_tighten" }, new float[1] { 0.08f });
			Lead(OutFrames, OutSeconds, pose, new string[1] { prefix + "charge_3_ease" }, new float[1] { 0.12f });
		}

		private static void VegetaBlock(string model, string prefix)
		{
			s_owner = model;
			string pose = "res://Vegeta/Images/Charui/" + model + "_block_pose.png";
			if (RisingBlock(prefix))
			{
				Lead(InFrames, InSeconds, pose, new string[2] { prefix + "block_3_recover", prefix + "block_1_guard" }, new float[2] { 0.05f, 0.06f });
			}
			else
			{
				Lead(InFrames, InSeconds, pose, new string[1] { prefix + "block_1_guard" }, new float[1] { 0.06f });
			}
			Lead(OutFrames, OutSeconds, pose, new string[1] { prefix + "block_3_recover" }, new float[1] { 0.11f });
		}

		private static bool RisingBlock(string prefix)
		{
			return prefix == "" || prefix == "majin_" || prefix == "ssj1_" || prefix == "sv_" || prefix == "ssj2_" || prefix == "ape_"
				|| prefix == "god_" || prefix == "blue_" || prefix == "ssj3_" || prefix == "evolved_" || prefix == "ssj4_" || prefix == "ue_" || prefix == "ued_";
		}

		private static string Frame(string name)
		{
			return "res://Vegeta/Images/Charui/vegeta_combat_model_frame_" + name + ".png";
		}

		private static void GogetaPunch(string model, string prefix)
		{
			s_owner = model;
			string pose = "res://Vegeta/Images/Charui/" + model + "_attack_pose.png";
			Lead(InFrames, InSeconds, pose, new string[3]
			{
				prefix + "strike_1_guard",
				prefix + "strike_2_windup",
				prefix + "strike_3_coil"
			}, Secs3(0.03f, 0.03f, 0.02f));
			Lead(OutFrames, OutSeconds, pose, new string[1] { prefix + "strike_5_recovery" }, new float[1] { 0.04f });
			string pose2 = "res://Vegeta/Images/Charui/" + model + "_hurt_pose.png";
			Lead(InFrames, InSeconds, pose2, new string[1] { prefix + "hurt_1_impact" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, pose2, new string[1] { prefix + "strike_1_guard" }, new float[1] { 0.08f });
			string pose3 = "res://Vegeta/Images/Charui/" + model + "_block_pose.png";
			Lead(InFrames, InSeconds, pose3, new string[2]
			{
				prefix + "block_1_up",
				prefix + "block_2_cross"
			}, Secs2(0.05f, 0.05f));
			Lead(OutFrames, OutSeconds, pose3, new string[1] { prefix + "block_4_guard" }, new float[1] { 0.08f });
		}

		private static void LeadBigBang(string model, string prefix)
		{
			string pose = "res://Vegeta/Images/Charui/" + model + "_big_bang_pose.png";
			if (!VegetaMod.VegetaCode.Presentation.VegetaBigBangPose.Palms.ContainsKey(pose))
			{
				return;
			}
			Lead(InFrames, InSeconds, pose, new string[2] { prefix + "strike_2_windup", prefix + "bb_1_push" }, new float[2] { 0.06f, 0.04f });
			Lead(OutFrames, OutSeconds, pose, new string[1] { prefix + "bb_3_recover" }, new float[1] { 0.08f });
		}

		private static float[] Secs2(float a, float b)
		{
			return new float[2] { a, b };
		}

		private static float[] Secs3(float a, float b, float c)
		{
			return new float[3] { a, b, c };
		}

		private static void Own(string frame)
		{
			HashSet<string> value;
			if (!FramesOf.TryGetValue(s_owner, out value))
			{
				value = new HashSet<string>();
				FramesOf[s_owner] = value;
			}
			value.Add(frame);
		}

		private static void Lead(System.Collections.Generic.Dictionary<string, string[]> frames, System.Collections.Generic.Dictionary<string, float[]> seconds, string pose, string[] names, float[] secs)
		{
			string[] array = new string[names.Length];
			for (int i = 0; i < names.Length; i++)
			{
				array[i] = Frame(names[i]);
				AllFrames.Add(array[i]);
				Own(array[i]);
			}
			frames[pose] = array;
			seconds[pose] = secs;
			HashSet<string> poses;
			if (!PosesOf.TryGetValue(s_owner, out poses))
			{
				poses = new HashSet<string>();
				PosesOf[s_owner] = poses;
			}
			poses.Add(pose);
		}

		private static void Form(string model, string ffSuffix, string prefix)
		{
			Form(model, ffSuffix, prefix, prefix, prefix + "galick_6_recovery", prefix + "ff_6_recovery");
		}

		private static void Form(string model, string ffSuffix, string prefix, string ffPrefix, string galickOut, string ffOut)
		{
			Form(model, ffSuffix, prefix, ffPrefix, galickOut, ffOut, true);
		}

		private static void Form(string model, string ffSuffix, string prefix, string ffPrefix, string galickOut, string ffOut, bool powerBall)
		{
			s_owner = model;
			string text = "res://Vegeta/Images/Charui/" + model;
			string text2 = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_";
			Lead(InFrames, InSeconds, text + "_attack_pose.png", new string[2]
			{
				prefix + "strike_2_windup",
				prefix + "strike_3_lunge"
			}, new float[2] { 0.06f, 0.04f });
			Lead(OutFrames, OutSeconds, text + "_attack_pose.png", new string[1] { prefix + "strike_5_recovery" }, new float[1] { 0.08f });
			LeadBigBang(model, prefix);
			Lead(InFrames, InSeconds, text + "_hurt_pose.png", new string[1] { prefix + "hurt_2_impact" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, text + "_hurt_pose.png", new string[1] { prefix + "hurt_4_recover" }, new float[1] { 0.08f });
			Lead(InFrames, InSeconds, text + "_galick_gun_charge_pose.png", new string[1] { prefix + "galick_2_turn" }, new float[1] { 0.06f });
			Lead(InFrames, InSeconds, text + "_galick_gun_pose.png", new string[1] { prefix + "galick_4_thrust" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, text + "_galick_gun_pose.png", new string[1] { galickOut }, new float[1] { 0.08f });
			if (powerBall)
			{
				Lead(InFrames, InSeconds, text + "_power_ball_pose.png", new string[1] { prefix + "pb_2_gather" }, new float[1] { 0.06f });
				Lead(OutFrames, OutSeconds, text + "_power_ball_pose.png", new string[1] { prefix + "pb_4_throw" }, new float[1] { 0.06f });
			}
			Lead(InFrames, InSeconds, text2 + "raise_pose" + ffSuffix + ".png", new string[1] { ffPrefix + "ff_2_spread" }, new float[1] { 0.06f });
			Lead(InFrames, InSeconds, text2 + "throw_pose" + ffSuffix + ".png", new string[1] { ffPrefix + "ff_4_bringin" }, new float[1] { 0.04f });
			Lead(OutFrames, OutSeconds, text2 + "throw_pose" + ffSuffix + ".png", new string[1] { ffOut }, new float[1] { 0.08f });
			Fall(new string[2]
			{
				text + ".png",
				text + "_hurt_pose.png"
			}, "defeat_2_stagger", "defeat_3_fall");
		}

		private static void Fall(string[] from, string stagger, string fall)
		{
			string[] array = new string[2]
			{
				Frame(stagger),
				Frame(fall)
			};
			string[] array2 = array;
			foreach (string text in array2)
			{
				AllFrames.Add(text);
				Own(text);
			}
			foreach (string key in from)
			{
				FallFrom[key] = array;
			}
		}

		private static string PathOf(Texture2D tex)
		{
			object obj;
			if (tex != null)
			{
				obj = ((Resource)tex).ResourcePath;
				if (obj == null)
				{
					return "";
				}
			}
			else
			{
				obj = "";
			}
			return (string)obj;
		}

		private static string OwnerOf(Creature c)
		{
			try
			{
				if (c == null || c.IsDead)
				{
					return null;
				}
				string text = VegetaSpriteChooser.IdleSprite(c);
				if (string.IsNullOrEmpty(text) || !text.StartsWith("res://Vegeta/Images/Charui/", StringComparison.Ordinal) || !text.EndsWith(".png", StringComparison.Ordinal))
				{
					return null;
				}
				string text2 = text.Substring("res://Vegeta/Images/Charui/".Length, text.Length - "res://Vegeta/Images/Charui/".Length - 4);
				return FramesOf.ContainsKey(text2) ? text2 : null;
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFrames");
				return null;
			}
		}

		public static void ForgetPictures()
		{
			s_recent.Clear();
			s_formOf.Clear();
			Loaded.Clear();
			PoseHeld.Clear();
			foreach (HashSet<string> pending in new HashSet<string>[] { Requested, PosePending })
			{
				foreach (string path in new List<string>(pending))
				{
					try
					{
						ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(path, (Godot.Collections.Array)null);
						if (status == ResourceLoader.ThreadLoadStatus.InProgress) { continue; }
						if (status == ResourceLoader.ThreadLoadStatus.Loaded) { ResourceLoader.LoadThreadedGet(path); }
					}
					catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaFrames"); }
					pending.Remove(path);
				}
			}
			GC.Collect();
		}

		private static void FinishLettingGo()
		{
			try { System.Threading.Tasks.Task.Run((Action)GC.WaitForPendingFinalizers).Wait(250); }
			catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaFrames"); }
		}

		private static HashSet<string> Kept()
		{
			HashSet<string> hashSet = new HashSet<string>();
			foreach (string item in s_recent)
			{
				hashSet.UnionWith(FramesOf[item]);
			}
			return hashSet;
		}

		public static void WarmFor(Creature c)
		{
			if (c == null || !VegetaFxKit.IsVegeta(c))
			{
				return;
			}
			VegetaRunAndUiHooks.WarmBeam();
			string text = OwnerOf(c);
			if (text == null)
			{
				return;
			}
			HashSet<string> hashSet;
			string had;
			if (!s_formOf.TryGetValue(c, out had) || had != text || !s_recent.Contains(text))
			{
				s_formOf[c] = text;
				foreach (Creature other in new List<Creature>(s_formOf.Keys))
				{
					if (other != c && (other.IsDead || !ReferenceEquals(other.CombatState, c.CombatState)))
					{
						s_formOf.Remove(other);
					}
				}
				s_recent.Clear();
				s_recent.Add(text);
				foreach (string form in s_formOf.Values)
				{
					if (!s_recent.Contains(form))
					{
						s_recent.Add(form);
					}
				}
				FinishLettingGo();
				hashSet = Kept();
				foreach (string item in new List<string>(Loaded.Keys))
				{
					if (!hashSet.Contains(item))
					{
						Loaded.Remove(item);
					}
				}
				foreach (string item2 in FramesOf[text])
				{
					if (Loaded.ContainsKey(item2) || Requested.Contains(item2))
					{
						continue;
					}
					try
					{
						if (ResourceLoader.Exists(item2, "") && (long)ResourceLoader.LoadThreadedRequest(item2, "", false, (ResourceLoader.CacheMode)1) == 0)
						{
							Requested.Add(item2);
						}
					}
					catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaFrames");
					}
				}
			}
			else
			{
				hashSet = Kept();
			}
			WarmPoses(text);
			foreach (string item3 in new List<string>(Requested))
			{
				if (hashSet.Contains(item3))
				{
					continue;
				}
				try
				{
					ResourceLoader.ThreadLoadStatus val = ResourceLoader.LoadThreadedGetStatus(item3, (Godot.Collections.Array)null);
					if ((long)val == 1)
					{
						continue;
					}
					if ((long)val == 3)
					{
						ResourceLoader.LoadThreadedGet(item3);
					}
					goto IL_0194;
				}
				catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaFrames");
					goto IL_0194;
				}
				IL_0194:
				Requested.Remove(item3);
			}
			foreach (ulong item4 in new List<ulong>(Playing.Keys))
			{
				if (!GodotObject.IsInstanceValid((GodotObject)(object)Playing[item4]))
				{
					Playing.Remove(item4);
					Target.Remove(item4);
					Shown.Remove(item4);
				}
			}
		}

		// They load with the normal cache, so the pose code's own ResourceLoader.Load gets the same picture at once; held while the
		// form is his current one.
		private static readonly System.Collections.Generic.Dictionary<string, HashSet<string>> PosesOf = new System.Collections.Generic.Dictionary<string, HashSet<string>>();

		private static readonly System.Collections.Generic.Dictionary<string, Texture2D> PoseHeld = new System.Collections.Generic.Dictionary<string, Texture2D>();

		private static readonly HashSet<string> PosePending = new HashSet<string>();

		private static void WarmPoses(string owner)
		{
			HashSet<string> kept = new HashSet<string>();
			foreach (string item in s_recent)
			{
				HashSet<string> set;
				if (PosesOf.TryGetValue(item, out set))
				{
					kept.UnionWith(set);
				}
			}
			HashSet<string> own;
			if (PosesOf.TryGetValue(owner, out own))
			{
				foreach (string pose in own)
				{
					if (PoseHeld.ContainsKey(pose) || PosePending.Contains(pose))
					{
						continue;
					}
					try
					{
						if (ResourceLoader.Exists(pose, "") && (long)ResourceLoader.LoadThreadedRequest(pose, "", false, (ResourceLoader.CacheMode)1) == 0)
						{
							PosePending.Add(pose);
						}
					}
					catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaFrames");
					}
				}
			}
			foreach (string item2 in new List<string>(PosePending))
			{
				try
				{
					ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(item2, (Godot.Collections.Array)null);
					if ((long)status == 1)
					{
						continue;
					}
					if ((long)status == 3)
					{
						Texture2D tex = ResourceLoader.LoadThreadedGet(item2) as Texture2D;
						if (tex != null && kept.Contains(item2))
						{
							PoseHeld[item2] = tex;
						}
					}
				}
				catch (Exception __caught5) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught5, "VegetaFrames");
				}
				PosePending.Remove(item2);
			}
			foreach (string item3 in new List<string>(PoseHeld.Keys))
			{
				if (!kept.Contains(item3))
				{
					PoseHeld.Remove(item3);
				}
			}
		}

		private static Texture2D Ready(string path)
		{
			Texture2D value;
			if (Loaded.TryGetValue(path, out value) && value != null)
			{
				return value;
			}
			try
			{
				if (Requested.Contains(path))
				{
					Resource obj = ResourceLoader.LoadThreadedGet(path);
					value = (Texture2D)(object)((obj is Texture2D) ? obj : null);
					Requested.Remove(path);
				}
				if (value == null && ResourceLoader.Exists(path, ""))
				{
					value = ResourceLoader.Load<Texture2D>(path, (string)null, (ResourceLoader.CacheMode)1);
				}
			}
			catch (Exception __caught6) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught6, "VegetaFrames");
				value = null;
			}
			if (value != null && Kept().Contains(path))
			{
				Loaded[path] = value;
			}
			return value;
		}

		public static Texture2D Cached(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return null;
			}
			Texture2D value;
			if (Loaded.TryGetValue(path, out value) && value != null && GodotObject.IsInstanceValid((GodotObject)(object)value))
			{
				return value;
			}
			if (Requested.Contains(path) && Kept().Contains(path))
			{
				try
				{
					if ((long)ResourceLoader.LoadThreadedGetStatus(path, (Godot.Collections.Array)null) == 3)
					{
						return Ready(path);
					}
				}
				catch (Exception __caught7) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught7, "VegetaFrames");
				}
			}
			return null;
		}

		public static string ShownPath(Sprite2D s)
		{
			if (s == null || !GodotObject.IsInstanceValid((GodotObject)(object)s))
			{
				return "";
			}
			ulong instanceId = ((GodotObject)s).GetInstanceId();
			Tween value;
			Texture2D value2;
			if (Playing.TryGetValue(instanceId, out value) && GodotObject.IsInstanceValid((GodotObject)(object)value) && value.IsValid() && Target.TryGetValue(instanceId, out value2) && value2 != null)
			{
				return PathOf(value2);
			}
			return PathOf(s.Texture);
		}

		private static void Kill(Sprite2D s)
		{
			ulong instanceId = ((GodotObject)s).GetInstanceId();
			Tween value;
			if (Playing.TryGetValue(instanceId, out value) && GodotObject.IsInstanceValid((GodotObject)(object)value))
			{
				value.Kill();
			}
			Playing.Remove(instanceId);
			Target.Remove(instanceId);
			Shown.Remove(instanceId);
		}

		private static Texture2D Finish(Sprite2D s)
		{
			ulong instanceId = ((GodotObject)s).GetInstanceId();
			Texture2D value = null;
			Tween value2;
			if (Playing.TryGetValue(instanceId, out value2))
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)value2))
				{
					value2.Kill();
				}
				Playing.Remove(instanceId);
				Texture2D value3;
				bool flag = !Shown.TryGetValue(instanceId, out value3) || s.Texture == value3;
				Shown.Remove(instanceId);
				if (Target.TryGetValue(instanceId, out value) && value != null && flag)
				{
					s.Texture = value;
				}
				Target.Remove(instanceId);
				Texture2D value4;
				if (value != null && VegetaCombatPresentation.GalickGunPoseOriginalTextures.TryGetValue(instanceId, out value4) && AllFrames.Contains(PathOf(value4)))
				{
					VegetaCombatPresentation.GalickGunPoseOriginalTextures[instanceId] = value;
				}
			}
			return value;
		}

		private static bool IsPlayingTo(Sprite2D s, string path)
		{
			ulong instanceId = ((GodotObject)s).GetInstanceId();
			Tween value;
			Texture2D value2;
			// A death lays him down more than once in the same moment (his form powers leave, each refreshing his look), so the
			// second LayDown took the just-started fall for "not playing", finished it and put the lying picture up at once. A tween
			// that is still valid (not killed, not finished) is a play in progress whether or not its first step has run.
			if (Playing.TryGetValue(instanceId, out value) && GodotObject.IsInstanceValid((GodotObject)(object)value) && value.IsValid() && Target.TryGetValue(instanceId, out value2))
			{
				return PathOf(value2) == path;
			}
			return false;
		}

		private static bool Leads(string from, string to, out string[] frames, out float[] secs)
		{
			frames = null;
			secs = null;
			if (from == to)
			{
				return false;
			}
			if (InFrames.TryGetValue(to, out frames))
			{
				secs = InSeconds[to];
				return true;
			}
			if (OutFrames.TryGetValue(from, out frames))
			{
				secs = OutSeconds[from];
				return true;
			}
			return false;
		}

		private static bool Play(Sprite2D s, string[] frames, float[] secs, Texture2D target, Action after)
		{
			Texture2D[] array = (Texture2D[])(object)new Texture2D[frames.Length];
			for (int i = 0; i < frames.Length; i++)
			{
				array[i] = Ready(frames[i]);
				if (array[i] == null)
				{
					return false;
				}
			}
			Kill(s);
			ClearGhost(s);
			ulong id = ((GodotObject)s).GetInstanceId();
			Tween t = ((Node)s).CreateTween();
			t.Pause();
			for (int j = 0; j < array.Length; j++)
			{
				Texture2D f = array[j];
				t.TweenCallback(Callable.From((Action)delegate
				{
					Step(s, id, t, f);
				}));
				t.TweenInterval((double)secs[j]);
			}
			t.TweenCallback(Callable.From((Action)delegate
			{
				bool flag = StillOurs(s, id, t);
				Playing.Remove(id);
				Target.Remove(id);
				Shown.Remove(id);
				if (flag)
				{
					if (target != null)
					{
						s.Texture = target;
					}
					if (after != null)
					{
						after();
					}
				}
			}));
			Playing[id] = t;
			Target[id] = target;
			s.Texture = array[0];
			Shown[id] = s.Texture;
			StartAfterHitch(s, t);
			return true;
		}

		private static void StartAfterHitch(Sprite2D s, Tween t)
		{
			SceneTree tree = ((Node)s).IsInsideTree() ? ((Node)s).GetTree() : null;
			if (tree == null)
			{
				t.Play();
				return;
			}
			AfterTwoFrames(tree, delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)t) && t.IsValid())
				{
					t.Play();
				}
			});
		}

		public static void ReplayLastLead(Sprite2D s, string pose, float seconds)
		{
			string[] value;
			if (s == null || !GodotObject.IsInstanceValid((GodotObject)(object)s) || !InFrames.TryGetValue(pose, out value) || value.Length == 0)
			{
				return;
			}
			Texture2D val = ResourceLoader.Load<Texture2D>(pose, (string)null, (ResourceLoader.CacheMode)1);
			if (val != null)
			{
				Play(s, new string[1] { value[value.Length - 1] }, new float[1] { seconds }, val, null);
			}
		}

		internal static string[] LeadIn(string pose) { string[] v; return pose != null && InFrames.TryGetValue(pose, out v) ? v : null; }

		public static void AfterTwoFrames(SceneTree tree, Action call)
		{
			tree.CreateTimer(0.0, true, false, true).Timeout += delegate
			{
				tree.CreateTimer(0.0, true, false, true).Timeout += call;
			};
		}

		private static bool StillOurs(Sprite2D s, ulong id, Tween t)
		{
			Tween value;
			Texture2D value2;
			if (GodotObject.IsInstanceValid((GodotObject)(object)s) && Playing.TryGetValue(id, out value) && value == t && Shown.TryGetValue(id, out value2))
			{
				return s.Texture == value2;
			}
			return false;
		}

		private static void Step(Sprite2D s, ulong id, Tween t, Texture2D frame)
		{
			if (!StillOurs(s, id, t))
			{
				Tween value;
				if (Playing.TryGetValue(id, out value) && value == t)
				{
					Playing.Remove(id);
					Target.Remove(id);
					Shown.Remove(id);
				}
				if (GodotObject.IsInstanceValid((GodotObject)(object)t))
				{
					t.Kill();
				}
			}
			else
			{
				s.Texture = frame;
				Shown[id] = frame;
			}
		}

		public static void Crossfade(Sprite2D s, Texture2D tex, float seconds)
		{
			if (s == null || !GodotObject.IsInstanceValid((GodotObject)(object)s) || tex == null)
			{
				return;
			}
			WarmFor(CreatureOf((Node)(object)s));
			VegetaPoseGuard.Watch(s, PoseBusy);
			Finish(s);
			Texture2D texture = s.Texture;
			if (texture == null || !PlayLead(s, texture, tex))
			{
				if (texture == null || texture == tex)
				{
					s.Texture = tex;
				}
				else
				{
					FadeAway(s, texture, tex, seconds);
				}
			}
		}

		internal static void Cut(Sprite2D s, Texture2D tex)
		{
			WarmFor(CreatureOf((Node)(object)s));
			VegetaPoseGuard.Watch(s, PoseBusy);
			Finish(s);
			ClearGhost(s);
			s.Texture = tex;
		}

		private static bool PlayLead(Sprite2D s, Texture2D from, Texture2D to)
		{
			string[] frames;
			float[] secs;
			if (Leads(PathOf(from), PathOf(to), out frames, out secs))
			{
				return Play(s, frames, secs, to, null);
			}
			return false;
		}

		private static void ClearGhost(Sprite2D s)
		{
			Sprite2D nodeOrNull = ((Node)s).GetNodeOrNull<Sprite2D>((NodePath)("VegetaPoseCrossfade"));
			if (nodeOrNull != null)
			{
				((Node)nodeOrNull).QueueFree();
			}
		}

		private static void FadeAway(Sprite2D s, Texture2D old, Texture2D now, float seconds)
		{
			ClearGhost(s);
			Sprite2D ghost = new Sprite2D();
			((Node)ghost).Name = (StringName)("VegetaPoseCrossfade");
			ghost.Texture = old;
			ghost.Centered = s.Centered;
			ghost.FlipH = s.FlipH;
			ghost.FlipV = s.FlipV;
			((Node)s).AddChild((Node)(object)ghost, false, (Node.InternalMode)0);
			s.Texture = now;
			Tween val = ((Node)ghost).CreateTween();
			val.TweenProperty((GodotObject)(object)ghost, (NodePath)("modulate:a"), (Variant)(0f), (double)seconds).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
			val.Finished += delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)ghost))
				{
					((Node)ghost).QueueFree();
				}
			};
		}

		public static void Restore(Sprite2D s, bool crossfade)
		{
			if (s != null && GodotObject.IsInstanceValid((GodotObject)(object)s))
			{
				ulong instanceId = ((GodotObject)s).GetInstanceId();
				bool midChange = MidFormChange(s);
				if (!midChange)
				{
					BackToRememberedPicture(s, instanceId, crossfade);
				}
				BackToRestSpot(s, instanceId);
				if (!midChange)
				{
					Creature owner = CreatureOf((Node)(object)s);
					if (owner != null) { VegetaGreatApeVisuals.ApplyScale(owner, true); }
					VegetaPoseGuard.AfterRestore(s);
				}
			}
		}

		// the same test as RefreshLook: held, and the idle he would show now is the plain one
		private static bool MidFormChange(Sprite2D s)
		{
			Creature creature = CreatureOf((Node)(object)s);
			if (creature == null || creature.IsDead || !Held.ContainsKey(creature))
			{
				return false;
			}
			string text = null;
			try
			{
				text = VegetaSpriteChooser.IdleSprite(creature);
			}
			catch (Exception __caught8) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught8, "VegetaFrames");
			}
			return text == "res://Vegeta/Images/Charui/vegeta_combat_model.png" || text == "res://Vegeta/Images/Charui/vegeta_combat_model_gogeta.png";
		}

		// frames still running on this picture (VegetaGogetaPower.CombatOver waits for them before Gogeta / Vegito turns back into Vegeta)
		public static bool FramesRunning(Sprite2D s)
		{
			Tween t;
			return s != null && GodotObject.IsInstanceValid(s) && Playing.TryGetValue(s.GetInstanceId(), out t) && t != null && GodotObject.IsInstanceValid(t) && t.IsRunning();
		}

		private static bool PoseBusy(Sprite2D s)
		{
			if (Playing.ContainsKey(((GodotObject)s).GetInstanceId()))
			{
				return true;
			}
			Creature creature = CreatureOf((Node)(object)s);
			return creature != null && Held.ContainsKey(creature);
		}

		private static void BackToRememberedPicture(Sprite2D s, ulong id, bool crossfade)
		{
			Texture2D value;
			bool remembered = VegetaCombatPresentation.GalickGunPoseOriginalTextures.TryGetValue(id, out value);
			value = VegetaPoseRecovery.RestTexture(s, remembered ? value : null);
			if (value == null || (!remembered && (s.Texture == value || IsPlayingTo(s, PathOf(value)))))
			{
				return;
			}
			try
			{
				if (crossfade)
				{
					Crossfade(s, value, 0.1f);
				}
				else
				{
					Finish(s);
					if (s.Texture == null || !PlayLead(s, s.Texture, value))
					{
						s.Texture = value;
					}
				}
			}
			catch (Exception __caught9) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught9, "VegetaFrames");
			}
			VegetaCombatPresentation.GalickGunPoseOriginalTextures.Remove(id);
		}

		private static void BackToRestSpot(Sprite2D s, ulong id)
		{
			Vector2 value;
			bool flag = VegetaCombatPresentation.GalickGunPoseOriginalPositions.TryGetValue(id, out value);
			Vector2 value2;
			if (!VegetaCombatPresentation.GalickGunPoseOriginalScales.TryGetValue(id, out value2))
			{
				return;
			}
			try
			{
				VegetaFxMotion.StopBreathing(s);
				if (flag)
				{
					((Node2D)s).Position = value;
				}
				((Node2D)s).Scale = value2;
				VegetaFxMotion.Breathe(s, flag ? value : ((Node2D)s).Position, value2, 1.013f, 2f, 1.5f);
			}
			catch (Exception __caught10) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught10, "VegetaFrames");
			}
			VegetaCombatPresentation.GalickGunPoseOriginalPositions.Remove(id);
			VegetaCombatPresentation.GalickGunPoseOriginalScales.Remove(id);
		}

		private static readonly System.Collections.Generic.Dictionary<ulong, string> FellUnseen = new System.Collections.Generic.Dictionary<ulong, string>();

		internal static bool FallAgain(Sprite2D sprite)
		{
			ulong id = ((GodotObject)sprite).GetInstanceId();
			string stood, down = "res://Vegeta/Images/Charui/vegeta_combat_model_dead.png";
			string[] fall;
			if (!FellUnseen.TryGetValue(id, out stood)) { return false; }
			FellUnseen.Remove(id);
			if (!FallFrom.TryGetValue(stood, out fall) || !ResourceLoader.Exists(down, "")) { return false; }
			Texture2D target = ResourceLoader.Load<Texture2D>(down, (string)null, (ResourceLoader.CacheMode)1);
			Finish(sprite);
			ValueTuple<Vector2, Vector2> stand = VegetaSpriteChooser.StandTransform();
			VegetaFxMotion.Freeze(sprite, stand.Item1, stand.Item2);
			((CanvasItem)sprite).Visible = true;
			return Play(sprite, new string[3] { stood, fall[0], fall[1] }, new float[3] { 0.25f, 0.22f, 0.18f }, target, delegate
			{
				VegetaSpriteChooser.LayDown(sprite, VegetaSpriteChooser.DownSpot, VegetaSpriteChooser.DownSize);
			});
		}

		public static void LayDown(Sprite2D sprite)
		{
			if (sprite == null || !GodotObject.IsInstanceValid((GodotObject)(object)sprite))
			{
				return;
			}
			string text = "res://Vegeta/Images/Charui/vegeta_combat_model_dead.png";
			if (IsPlayingTo(sprite, text))
			{
				return;
			}
			Texture2D val = Finish(sprite);
			string key = PathOf(val ?? sprite.Texture);
			Vector2 spot = VegetaSpriteChooser.DownSpot;
			Vector2 size = VegetaSpriteChooser.DownSize;
			string[] value;
			ulong his = ((GodotObject)sprite).GetInstanceId();
			if (((CanvasItem)sprite).IsVisibleInTree()) { FellUnseen.Remove(his); } else if (sprite.Texture == null || PathOf(sprite.Texture) != text) { FellUnseen[his] = FallFrom.ContainsKey(key) ? key : "res://Vegeta/Images/Charui/vegeta_combat_model.png"; }
			if (FallFrom.TryGetValue(key, out value) && ResourceLoader.Exists(text, ""))
			{
				Texture2D target = ResourceLoader.Load<Texture2D>(text, (string)null, (ResourceLoader.CacheMode)1);
				VegetaCombatPresentation.TryRestoreFromGalickGunPose(sprite);
				Kill(sprite);
				ValueTuple<Vector2, Vector2> stand = VegetaSpriteChooser.StandTransform();
				VegetaFxMotion.Freeze(sprite, stand.Item1, stand.Item2);
				if (Play(sprite, value, FallSeconds, target, delegate
				{
					VegetaSpriteChooser.LayDown(sprite, spot, size);
				}))
				{
					return;
				}
			}
			VegetaSpriteChooser.LayDown(sprite, spot, size);
		}

		public static bool TryOrigin(Sprite2D staticModel, Creature caster, out Vector2 origin)
		{
			if (VegetaGreatApeBeam.TryMouthOrigin(staticModel, caster, out origin))
			{
				return true;
			}
			try
			{
				if (staticModel == null || staticModel.Texture == null)
				{
					return false;
				}
				string text = ShownPath(staticModel);
				float num = (staticModel.FlipH ? (-1f) : 1f);
				Vector2 value;
				if (!string.IsNullOrEmpty(text) && (OwnPalms.TryGetValue(text, out value) || VegetaMod.VegetaCode.Presentation.VegetaBigBangPose.Palms.TryGetValue(text, out value) || Fists.TryGetValue(text, out value)))
				{
					origin = ((Node2D)staticModel).ToGlobal(new Vector2((value.X - 1024f) * num, value.Y - 1024f));
					return true;
				}
				if (string.IsNullOrEmpty(text) || !text.EndsWith("_galick_gun_pose.png", StringComparison.Ordinal) || text == "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved_galick_gun_pose.png" || text == "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_4_galick_gun_pose.png")
				{
					return false;
				}
				Vector2 val = VegetaSsj4ShineBeams.Fire(staticModel);
				origin = ((Node2D)staticModel).ToGlobal(new Vector2((val.X - 1024f) / 1.12f * num, (val.Y - 1024f) / 1.12f));
				return true;
			}
			catch (Exception __caught11) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught11, "VegetaFrames");
				return false;
			}
		}

		public static bool UseSsj4GalickOrigin(Sprite2D model, Creature caster)
		{
			return ShownPath(model) == "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_4_galick_gun_pose.png";
		}

		public static bool UseShineOrigin(Sprite2D model, Creature caster)
		{
			return ShownPath(model) == "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose_ssj4.png";
		}

		public static bool UseOrbOrigin(Sprite2D model, Creature caster)
		{
			return ShownPath(model) == "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj3.png";
		}

		public static bool UseEvolvedGalickOrigin(Sprite2D model, Creature caster)
		{
			return false;
		}

		private static string FfSet(Sprite2D model)
		{
			try
			{
				Creature val = CreatureOf((Node)(object)model);
				if (val == null)
				{
					return "";
				}
				switch (val.IsDead ? "" : VegetaSpriteChooser.IdleSprite(val))
				{
				case "res://Vegeta/Images/Charui/vegeta_combat_model.png":
					return "base";
				case "res://Vegeta/Images/Charui/vegeta_combat_model_majin.png":
				case "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_1.png":
				case "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_2.png":
					return "majin";
				default:
					if (VegetaRaiseThrowPoses.FormSuffix(val) == "ssj")
					{
						VegetaSuperSaiyanPower power = val.GetPower<VegetaSuperSaiyanPower>();
						if (power != null && ((PowerModel)power).Amount >= 3)
						{
							return "ssj3";
						}
					}
					break;
				}
			}
			catch (Exception __caught12) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught12, "VegetaFrames");
			}
			return "";
		}

		private static bool TryOwnFf(Sprite2D model, out FfPoints p)
		{
			p = default(FfPoints);
			try
			{
				Creature val = CreatureOf((Node)(object)model);
				return val != null && !val.IsDead && OwnFf.TryGetValue(VegetaSpriteChooser.IdleSprite(val) ?? "", out p);
			}
			catch (Exception __caught13) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught13, "VegetaFrames");
				return false;
			}
		}

		public static Vector2 FinalFlashPalm(Sprite2D model)
		{
			FfPoints p;
			if (TryOwnFf(model, out p))
			{
				return p.Palm;
			}
			switch (FfSet(model))
			{
			case "base":
				return BaseFfPalm;
			case "majin":
				return MajinFfPalm;
			case "ssj3":
				if (ResourceLoader.Exists("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose_ssj3.png", ""))
				{
					return Ssj3FfPalm;
				}
				break;
			}
			return SharedFfPalm;
		}

		public static Vector2 FinalFlashBack(Sprite2D model)
		{
			FfPoints p;
			if (TryOwnFf(model, out p) && p.OwnRaise)
			{
				return p.Back;
			}
			string text = FfSet(model);
			if (text == "majin")
			{
				return MajinFfBack;
			}
			if (text == "ssj3" && ResourceLoader.Exists("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj3.png", ""))
			{
				return Ssj3FfBack;
			}
			return SharedFfBack;
		}

		public static Vector2 FinalFlashFront(Sprite2D model)
		{
			FfPoints p;
			if (TryOwnFf(model, out p) && p.OwnRaise)
			{
				return p.Front;
			}
			string text = FfSet(model);
			if (text == "majin")
			{
				return MajinFfFront;
			}
			if (text == "ssj3" && ResourceLoader.Exists("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj3.png", ""))
			{
				return Ssj3FfFront;
			}
			return SharedFfFront;
		}

		public static string FfPoseFor(string stem, Sprite2D model)
		{
			try
			{
				Creature val = CreatureOf((Node)(object)model);
				string text = VegetaRaiseThrowPoses.FormSuffix(val);
				if (text == "ssj" && !val.IsDead && VegetaSpriteChooser.IdleSprite(val) == "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_2.png" && ResourceLoader.Exists(stem + "_ssj2.png", ""))
				{
					return stem + "_ssj2.png";
				}
				if (text != null)
				{
					string text2 = stem + "_" + text + ".png";
					if (ResourceLoader.Exists(text2, ""))
					{
						return text2;
					}
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Final Flash form pose skipped: " + ex.Message);
			}
			return stem + ".png";
		}

		private static Creature CreatureOf(Node node)
		{
			while (node != null)
			{
				NCreature val = (NCreature)(object)((node is NCreature) ? node : null);
				if (val != null)
				{
					return val.Entity;
				}
				node = node.GetParent();
			}
			return null;
		}

		public static Vector2 BallPointOf(string pose)
		{
			Vector2 value;
			return BallPoints.TryGetValue(pose ?? "", out value) ? value : new Vector2(0.0943f, 0.2335f);
		}

		public static float PowerBallHandX()
		{
			return BallPointOf(VegetaPoseEventAndVfxFixes.PbLast()).X;
		}

		public static float PowerBallHandY()
		{
			return BallPointOf(VegetaPoseEventAndVfxFixes.PbLast()).Y;
		}

		public static Vector2 FistFor(string posePath)
		{
			Vector2 value;
			if (posePath == null || !Fists.TryGetValue(posePath, out value))
			{
				return BaseFist;
			}
			return value;
		}

		public static void CreatureLook(NCreature __instance)
		{
			if (__instance != null && __instance.Entity != null)
			{
				WarmFor(__instance.Entity);
				VegetaFormVisuals.Refresh(__instance.Entity);
			}
		}

		public static void HoldLook(Creature c)
		{
			if (c == null || !VegetaFxKit.IsVegeta(c))
			{
				return;
			}
			ulong stamp = Time.GetTicksUsec();
			Held[c] = stamp;
			string value = null;
			try
			{
				value = (c.IsDead ? null : VegetaSpriteChooser.IdleSprite(c));
			}
			catch (Exception __caught14) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught14, "VegetaFrames");
			}
			HeldFrom[c] = value;
			MainLoop mainLoop = Engine.GetMainLoop();
			SceneTree val = (SceneTree)(object)((mainLoop is SceneTree) ? mainLoop : null);
			if (val == null)
			{
				return;
			}
			val.CreateTimer(2.5, true, false, true).Timeout += delegate
			{
				ulong value2;
				if (Held.TryGetValue(c, out value2) && value2 == stamp)
				{
					Held.Remove(c);
					HeldFrom.Remove(c);
					VegetaSpriteChooser.Show(c);
				}
			};
		}

		public static Task RemoveAllTransformPowers(Creature c)
		{
			HoldLook(c);
			return VegetaFormCode.ClearAllForms(c);
		}

		public static Task RemoveUltraEgoForms(Creature c)
		{
			HoldLook(c);
			return VegetaFormCode.ClearUltraEgo(c);
		}

		public static Task RemoveSaiyanTransformsForUltraEgo(Creature c)
		{
			HoldLook(c);
			return VegetaFormCode.ClearSaiyanForms(c);
		}

		public static void RefreshLook(Creature c)
		{
			if (c != null && Held.ContainsKey(c))
			{
				string text = null;
				try
				{
					text = (c.IsDead ? null : VegetaSpriteChooser.IdleSprite(c));
				}
				catch (Exception __caught15) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught15, "VegetaFrames");
				}
				if (text == "res://Vegeta/Images/Charui/vegeta_combat_model.png" || text == "res://Vegeta/Images/Charui/vegeta_combat_model_gogeta.png")
				{
					return;
				}
				string value;
				if (!HeldFrom.TryGetValue(c, out value) || value == null || !(text == value))
				{
					Held.Remove(c);
					HeldFrom.Remove(c);
				}
			}
			if (!VegetaPowerDown.Intercept(c))
			{
				WarmFor(c);
				VegetaVegitoMoves2.Warm(c);
				VegetaGogetaVisuals.WarmMoves(c);
				VegetaSpriteChooser.Show(c);
			}
		}
	}
}
