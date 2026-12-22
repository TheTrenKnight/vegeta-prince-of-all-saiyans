using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaSpriteChooser
	{
		private enum Form
		{
			UltraEgoDestroyer,
			UltraEgo,
			SuperSaiyan4,
			Blue,
			God,
			SuperSaiyanStage,
			Majin
		}

		private sealed class FormRule
		{
			public Form Form;

			public string[] Files;

			public bool UseBaseIfMissing;

			public FormRule(Form form, bool useBaseIfMissing, string[] forms)
			{
				Form = form;
				UseBaseIfMissing = useBaseIfMissing;
				Files = new string[forms.Length];
				for (int i = 0; i < forms.Length; i++)
				{
					Files[i] = Named(forms[i]);
				}
			}
		}

		private static readonly Vector2 StandSpot;

		private static readonly Vector2 StandSize;

		public static readonly Vector2 DownSpot;

		public static readonly Vector2 DownSize;

		private static readonly FormRule[] Rules;

		private static bool IsIn(Creature c, Form form)
		{
			switch (form)
			{
			case Form.UltraEgoDestroyer:
				return c.HasPower<VegetaUltraEgoDestroyerPower>();
			case Form.UltraEgo:
				return c.HasPower<VegetaUltraEgoPower>();
			case Form.SuperSaiyan4:
				return c.HasPower<VegetaSuperSaiyan4Power>();
			case Form.Blue:
				return VegetaBlueEvolvedRules.BlueOrEvolved(c);
			case Form.God:
				return c.HasPower<VegetaSuperSaiyanGodPower>();
			case Form.SuperSaiyanStage:
				return c.GetPower<VegetaSuperSaiyanPower>() != null;
			default:
				return c.HasPower<VegetaMajinPower>();
			}
		}

		private static string[] FilesFor(Creature c, FormRule rule)
		{
			if (rule.Form != Form.SuperSaiyanStage)
			{
				return rule.Files;
			}
			return new string[1] { Named(StageName(((PowerModel)c.GetPower<VegetaSuperSaiyanPower>()).Amount)) };
		}

		private static string StageName(int stage)
		{
			switch (stage)
			{
			default:
				return "super_saiyan_1";
			case 2:
				return "super_saiyan_2";
			case 3:
				return "super_saiyan_3";
			}
		}

		private static string Named(string form)
		{
			return "res://Vegeta/Images/Charui/vegeta_combat_model_" + form + ".png";
		}

		private static bool Exists(string path)
		{
			if (!string.IsNullOrEmpty(path))
			{
				return ResourceLoader.Exists(path, "");
			}
			return false;
		}

		public static string IdleSprite(Creature c)
		{
			string text = VegetaTransformRules.ModelPath(c);
			if (text != null)
			{
				return text;
			}
			if (c.IsDead && Exists("res://Vegeta/Images/Charui/vegeta_combat_model_dead.png"))
			{
				return "res://Vegeta/Images/Charui/vegeta_combat_model_dead.png";
			}
			FormRule[] rules = Rules;
			foreach (FormRule formRule in rules)
			{
				if (IsIn(c, formRule.Form))
				{
					string text2 = FirstThatExists(FilesFor(c, formRule));
					if (text2 != null)
					{
						return text2;
					}
					if (formRule.UseBaseIfMissing)
					{
						return "res://Vegeta/Images/Charui/vegeta_combat_model.png";
					}
				}
			}
			return "res://Vegeta/Images/Charui/vegeta_combat_model.png";
		}

		public static string PoseSprite(Creature c, string suffix)
		{
			string text = VegetaBlueEvolvedVisuals.PosePath(c, suffix);
			if (text != null)
			{
				return text;
			}
			if (c == null || !IsVegeta(c))
			{
				return null;
			}
			string text2 = WithSuffix(IdleSprite(c), suffix);
			if (Exists(text2))
			{
				return text2;
			}
			string text3 = WithSuffix("res://Vegeta/Images/Charui/vegeta_combat_model.png", suffix);
			if (!Exists(text3))
			{
				return null;
			}
			return text3;
		}

		public static string GalickPose(Creature c)
		{
			return PoseSprite(c, "_galick_gun_pose");
		}

		public static string AttackPose(Creature c)
		{
			return PoseSprite(c, "_attack_pose");
		}

		public static string HurtPose(Creature c)
		{
			return PoseSprite(c, "_hurt_pose");
		}

		public static string WithSuffix(string sprite, string suffix)
		{
			if (string.IsNullOrEmpty(sprite) || !sprite.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			return sprite.Substring(0, sprite.Length - 4) + suffix + ".png";
		}

		public static string FirstThatExists(string[] paths)
		{
			foreach (string text in paths)
			{
				if (Exists(text))
				{
					return text;
				}
			}
			return null;
		}

		public static ValueTuple<Vector2, Vector2> RestTransform(Creature c)
		{
			bool flag = c != null && c.IsDead;
			return new ValueTuple<Vector2, Vector2>(flag ? DownSpot : StandSpot, flag ? DownSize : StandSize);
		}

		public static ValueTuple<Vector2, Vector2> StandTransform()
		{
			return new ValueTuple<Vector2, Vector2>(StandSpot, StandSize);
		}

		public static bool IsVegeta(Creature c)
		{
			Player val = ((c != null) ? c.Player : null);
			CharacterModel val2 = ((val != null) ? val.Character : null);
			string text = ((val2 != null) ? ((AbstractModel)val2).Id.Entry : null);
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text.IndexOf("VEGETAMOD-", StringComparison.OrdinalIgnoreCase) >= 0;
			}
			return false;
		}

		private static NCreature NodeOf(Creature c)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance == null || c == null)
			{
				return null;
			}
			return instance.GetCreatureNode(c);
		}

		private static Sprite2D SpriteOf(Creature c)
		{
			NCreature val = NodeOf(c);
			NCreatureVisuals val2 = ((val != null) ? val.Visuals : null);
			if (val2 == null)
			{
				return null;
			}
			return ((Node)val2).GetNodeOrNull<Sprite2D>((NodePath)("StaticModel"));
		}

		public static void Show(Creature c)
		{
			VegetaLookCraft.Show(c);
		}

		public static void LayDown(Sprite2D sprite)
		{
			VegetaFrames.LayDown(sprite);
		}

		public static void LayDown(Sprite2D sprite, Vector2 spot, Vector2 size)
		{
			VegetaLookCraft.LayDown(sprite, spot, size);
		}

		public static void FaceNearestFoe(Creature c)
		{
			try
			{
				if (IsVegeta(c) && !c.IsDead)
				{
					Sprite2D val = SpriteOf(c);
					if (val != null)
					{
						FaceNearest(c, val);
					}
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaSpriteChooser");
			}
		}

		public static void FaceTarget(Creature c, Creature target)
		{
			try
			{
				if (IsVegeta(c) && !c.IsDead && target != null && !target.IsDead)
				{
					Sprite2D val = SpriteOf(c);
					if (val != null && !TurnTo(c, target, val))
					{
						FaceNearest(c, val);
					}
				}
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaSpriteChooser");
			}
		}

		public static void FaceNearest(Creature c, Sprite2D sprite)
		{
			VegetaLookCraft.FaceNearest(c, sprite);
		}

		public static bool TurnTo(Creature c, Creature target, Sprite2D sprite)
		{
			NCreature val = NodeOf(c);
			NCreature val2 = NodeOf(target);
			if (val == null || val2 == null)
			{
				return false;
			}
			sprite.FlipH = ((Control)val2).GlobalPosition.X < ((Control)val).GlobalPosition.X;
			return true;
		}

		static VegetaSpriteChooser()
		{
			StandSpot = new Vector2(0f, -180f);
			StandSize = new Vector2(0.176f, 0.176f);
			DownSpot = new Vector2(0f, -54f);
			DownSize = new Vector2(0.24f, 0.24f);
			Rules = new FormRule[7]
			{
				new FormRule(Form.UltraEgoDestroyer, false, new string[3] { "ultra_ego_destroyer", "ultra_ego", "super_saiyan_3" }),
				new FormRule(Form.UltraEgo, false, new string[2] { "ultra_ego", "super_saiyan_3" }),
				new FormRule(Form.SuperSaiyan4, true, new string[2] { "super_saiyan_4", "super_saiyan4" }),
				new FormRule(Form.Blue, true, new string[2] { "super_saiyan_blue", "super_saiyan_god_blue" }),
				new FormRule(Form.God, true, new string[2] { "super_saiyan_god", "god" }),
				new FormRule(Form.SuperSaiyanStage, false, new string[0]),
				new FormRule(Form.Majin, false, new string[1] { "majin" })
			};
		}
	}
}
