using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaLookCraft
	{
		private struct BoltPlan
		{
			public float Seed;

			public float Side;

			public float Top;

			public float Length;

			public float Down;

			public float X;

			public float Drift;
		}

		private const string MapHiddenMeta = "vegeta_map_hidden";

		private static readonly VegetaAuraForm[] HighForms;

		private static readonly VegetaAuraForm[] GodTier;

		private static readonly Vector2 StandSpot;

		private static readonly Vector2 StandSize;

		private static readonly Color SphereDark;

		private static readonly Color SphereEdge;

		private static readonly ImageTexture[] s_glows;

		private static Texture2D s_sphere;

		private static Texture2D s_ring;

		public static VegetaAuraForm CurrentForm(Creature c)
		{
			VegetaAuraForm kept;
			if (VegetaMod.VegetaCode.Patches.VegetaAfterFight.Kept(c, out kept)) { return kept; }
			if (VegetaTransformRules.IsSuperVegeta(c))
			{
				return VegetaAuraForm.SuperSaiyan1;
			}
			if (c == null)
			{
				return VegetaAuraForm.Base;
			}
			int num = FirstHeld(HighForms, c);
			if (num < 0)
			{
				return StageOrMajin(c);
			}
			return HighForms[num];
		}

		private static int FirstHeld(VegetaAuraForm[] forms, Creature c)
		{
			for (int i = 0; i < forms.Length; i++)
			{
				if (HoldsPowerOf(c, forms[i]))
				{
					return i;
				}
			}
			return -1;
		}

		private static bool HoldsPowerOf(Creature c, VegetaAuraForm form)
		{
			switch (form)
			{
			case VegetaAuraForm.UltraEgoDestroyer:
				return c.HasPower<VegetaUltraEgoDestroyerPower>();
			case VegetaAuraForm.UltraEgo:
				return c.HasPower<VegetaUltraEgoPower>();
			case VegetaAuraForm.SuperSaiyan4:
				return c.HasPower<VegetaSuperSaiyan4Power>();
			case VegetaAuraForm.SuperSaiyanBlue:
				return VegetaBlueEvolvedRules.BlueOrEvolved(c);
			case VegetaAuraForm.SuperSaiyanGod:
				return c.HasPower<VegetaSuperSaiyanGodPower>();
			default:
				return false;
			}
		}

		private static VegetaAuraForm StageOrMajin(Creature c)
		{
			VegetaSuperSaiyanPower power = c.GetPower<VegetaSuperSaiyanPower>();
			if (power != null)
			{
				return StageForm(((PowerModel)power).Amount);
			}
			if (!c.HasPower<VegetaMajinPower>())
			{
				return VegetaAuraForm.Base;
			}
			return VegetaAuraForm.Majin;
		}

		private static VegetaAuraForm StageForm(int stage)
		{
			return (VegetaAuraForm)(Math.Max(1, Math.Min(stage, 3)) + 1);
		}

		public static bool GodFinalFlashForm(CardModel card)
		{
			Player val = ((card != null) ? card.Owner : null);
			Creature val2 = ((val != null) ? val.Creature : null);
			if (val2 != null)
			{
				return FirstHeld(GodTier, val2) >= 0;
			}
			return false;
		}

		public static bool CardFlare(string id, Creature c, out bool transform, out VegetaAuraForm target, out bool waitForForm)
		{
			return VegetaTurnEndFix.CardFlare(id, c, out transform, out target, out waitForForm);
		}

		public static void Play(Sprite2D model, Creature c, string cardId)
		{
			try
			{
				FlareOn(model, c, cardId);
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaLookCraft");
			}
		}

		private static void FlareOn(Sprite2D model, Creature c, string cardId)
		{
			bool transform;
			VegetaAuraForm target;
			bool waitForForm;
			if (VegetaAura.Usable(model, c) && CardFlare(cardId, c, out transform, out target, out waitForForm))
			{
				Node parent = ((Node)model).GetParent();
				VegetaAura.Aura aura = AuraBeside((Node2D)(object)((parent is Node2D) ? parent : null), model, c);
				if (aura != null)
				{
					VegetaAura.Flare(aura, transform, target, waitForForm);
				}
			}
		}

		private static VegetaAura.Aura AuraBeside(Node2D holder, Sprite2D model, Creature c)
		{
			if (holder == null)
			{
				return null;
			}
			VegetaAura.Aura aura = VegetaAura.Find((Node)(object)holder);
			return aura ?? VegetaAura.Create((Node)(object)holder, model, c);
		}

		public static void Lightning(object a)
		{
			VegetaAura.Aura aura = (VegetaAura.Aura)a;
			VegetaAura.Look look = VegetaAura.Blended(aura);
			float num = BoltPresence(aura);
			if (num <= 0.02f || aura.Level <= 0.01f)
			{
				VegetaAura.HideBolts(aura);
				return;
			}
			if (VegetaFormLightning.Show(aura, num))
			{
				return;
			}
			if (aura.BoltClock >= aura.NextBolt)
			{
				VegetaAura.NewFlash(aura);
			}
			float num2 = FlashAge(aura);
			if (num2 >= 1f)
			{
				VegetaAura.HideBolts(aura);
			}
			else
			{
				LightBolts(aura, look.Bolt, BoltAlpha(aura, num, num2));
			}
		}

		private static float BoltPresence(VegetaAura.Aura a)
		{
			float num = (a.From.Lightning ? 1f : 0f);
			float num2 = (a.To.Lightning ? 1f : 0f);
			return Mathf.Lerp(num, num2, VegetaAura.BlendAmount(a));
		}

		private static float FlashAge(VegetaAura.Aura a)
		{
			if (!(a.BoltLife <= 0f))
			{
				return VegetaAura.Unit(a.BoltClock / a.BoltLife);
			}
			return 1f;
		}

		private static float BoltAlpha(VegetaAura.Aura a, float presence, float age)
		{
			float num = 1f - VegetaAura.Smooth(age);
			float num2 = VegetaAura.Unit(a.Level / 0.24f);
			float num3 = Mathf.Lerp(a.To.Strong ? 0.75f : 0.52f, 1f, a.Activity);
			return presence * num * num2 * num3;
		}

		private static void LightBolts(VegetaAura.Aura a, Color bolt, float alpha)
		{
			Color white = Colors.White;
			Color val = white.Lerp(bolt, 0.24f);
			bool flag = alpha > 0.02f;
			for (int i = 0; i < a.Bolts.Length; i++)
			{
				bool flag2 = i < a.BoltsLit && flag;
				VegetaAura.Bolt bolt2 = a.Bolts[i];
				VegetaAura.ShowBolt(bolt2, flag2);
				if (flag2)
				{
					TintPair(bolt2.Glow, bolt2.BranchGlow, new Color(bolt, alpha * 0.46f));
					TintPair(bolt2.Core, bolt2.BranchCore, new Color(val, alpha * 0.98f));
				}
			}
		}

		private static void TintPair(Line2D main, Line2D branch, Color colour)
		{
			main.DefaultColor = colour;
			branch.DefaultColor = main.DefaultColor;
		}

		public static void Shape(object b, int index, int round, float size)
		{
			VegetaAura.Bolt bolt = (VegetaAura.Bolt)b;
			BoltPlan p = PlanBolt(index, round, size);
			Vector2[] array = Trunk(p);
			Vector2[] points = Twig(p, array);
			SharePoints(bolt.Glow, bolt.Core, array);
			SharePoints(bolt.BranchGlow, bolt.BranchCore, points);
		}

		private static void SharePoints(Line2D first, Line2D second, Vector2[] points)
		{
			first.Points = points;
			second.Points = points;
		}

		private static float Hash(float seed, float offset)
		{
			return VegetaAura.Noise(seed + offset);
		}

		private static float Span(float seed, float offset, float from, float size)
		{
			return from + Hash(seed, offset) * size;
		}

		private static float Pick(float seed, float offset, float cut)
		{
			if (!(Hash(seed, offset) < cut))
			{
				return 1f;
			}
			return -1f;
		}

		private static float Arc(float f)
		{
			return MathF.Sin(f * (float)Math.PI);
		}

		private static BoltPlan PlanBolt(int index, int round, float size)
		{
			BoltPlan result = default(BoltPlan);
			result.Seed = (float)round * 19.7f + (float)index * 31.1f;
			result.Side = Pick((float)round * 19.7f, 0.71f, 0.5f) * ((index % 2 == 0) ? 1f : -1f);
			float place = Hash((float)round * 19.7f + (float)(index % 2) * 31.1f, 1.37f);
			result.Top = -150f + ((place + (float)(index / 2) * 0.5f) % 1f) * 290f;
			result.Length = Span(result.Seed, 2.11f, 46f, 48f) * size;
			result.Down = Pick(result.Seed, 2.73f, 0.24f);
			result.Top = Mathf.Clamp(result.Top, (result.Down < 0f) ? (result.Length - 170f) : -170f, (result.Down < 0f) ? 160f : (160f - result.Length));
			float middle = result.Top + result.Down * result.Length * 0.5f;
			result.X = result.Side * Span(result.Seed, 3.19f, (middle < -70f) ? 38f : 42f, 18f);
			result.Drift = (Hash(result.Seed, 4.07f) - 0.5f) * 2f * 18f;
			return result;
		}

		private static Vector2[] Trunk(BoltPlan p)
		{
			Vector2[] array = (Vector2[])(object)new Vector2[5];
			for (int i = 0; i < array.Length; i++)
			{
				float num = (float)i / 4f;
				float num2 = (Hash(p.Seed, (float)i * 4.73f) - 0.5f) * 2f * 28f * Arc(num);
				array[i] = new Vector2(p.X + p.Drift * num + num2, p.Top + p.Down * p.Length * num);
			}
			return array;
		}

		private static Vector2[] Twig(BoltPlan p, Vector2[] trunk)
		{
			int num = Math.Min(2 + ((Hash(p.Seed, 8.41f) < 0.38f) ? 1 : 0), 3);
			Vector2 val = trunk[num];
			float num2 = Span(p.Seed, 9.13f, 20f, 16f);
			Vector2 val2 = val + new Vector2(p.Side * num2, (Hash(p.Seed, 10.37f) - 0.5f) * 34f);
			float seed = p.Seed + 11.71f;
			Vector2[] array = (Vector2[])(object)new Vector2[3];
			for (int i = 0; i < array.Length; i++)
			{
				float num3 = (float)i / 2f;
				float num4 = (Hash(seed, (float)i * 2.91f) - 0.5f) * 28f * Arc(num3);
				array[i] = val.Lerp(val2, num3) + new Vector2(0f, num4);
			}
			return array;
		}

		private static NCreature NodeFor(Creature c)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance == null || c == null)
			{
				return null;
			}
			return instance.GetCreatureNode(c);
		}

		private static NCreatureVisuals VisualsOf(Creature c)
		{
			NCreature val = NodeFor(c);
			if (val == null)
			{
				return null;
			}
			return val.Visuals;
		}

		private static Sprite2D StaticModelOf(Node visuals)
		{
			return visuals.GetNodeOrNull<Sprite2D>((NodePath)("StaticModel"));
		}

		private static bool FileThere(string path)
		{
			if (!string.IsNullOrEmpty(path))
			{
				return ResourceLoader.Exists(path, "");
			}
			return false;
		}

		private static Texture2D LoadPicture(string path)
		{
			return ResourceLoader.Load<Texture2D>(path, (string)null, (ResourceLoader.CacheMode)1);
		}

		private static void Present(Sprite2D sprite, bool standing)
		{
			((CanvasItem)sprite).Visible = true;
			if (standing)
			{
				((Node2D)sprite).Position = StandSpot;
				((Node2D)sprite).Scale = StandSize;
			}
			((CanvasItem)sprite).ZIndex = 0;
		}

		public static void Show(Creature c)
		{
			VegetaGreatApeVisuals.ApplyScale(c);
			try
			{
				ShowBody(c);
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaLookCraft");
			}
		}

		private static void ShowBody(Creature c)
		{
			Sprite2D val = (VegetaSpriteChooser.IsVegeta(c) ? BodySprite(c) : null);
			if (val == null)
			{
				return;
			}
			if (c.IsDead)
			{
				VegetaSpriteChooser.LayDown(val);
				return;
			}
			if (VegetaPoseHold.PoseRunning(val) && ((CanvasItem)val).Modulate.A > 0.02f)
			{
				VegetaPoseGuard.ShowAfterPose(val);
				VegetaAura.FormChanged(val, c);
				return;
			}
			VegetaCombatPresentation.TryRestoreFromGalickGunPose(val);
			string text = VegetaSpriteChooser.IdleSprite(c);
			if (FileThere(text))
			{
				StandAs(c, val, text);
			}
		}

		private static Sprite2D BodySprite(Creature c)
		{
			NCreatureVisuals val = VisualsOf(c);
			if (val == null)
			{
				return null;
			}
			return StaticModelOf((Node)(object)val);
		}

		private static void StandAs(Creature c, Sprite2D body, string file)
		{
			Texture2D texture = body.Texture;
			if (texture == null || !string.Equals(((Resource)texture).ResourcePath, file, StringComparison.Ordinal))
			{
				body.Texture = LoadPicture(file);
			}
			Present(body, true);
			FaceNearest(c, body);
			VegetaCombatPresentation.StartIdleBreathing(body, StandSpot, StandSize);
			VegetaAura.FormChanged(body, c);
		}

		public static void LayDown(Sprite2D sprite, Vector2 spot, Vector2 size)
		{
			if (StillThere(sprite))
			{
				VegetaAura.Stop(sprite);
				VegetaCombatPresentation.TryRestoreFromGalickGunPose(sprite);
				WearIfThere(sprite, "res://Vegeta/Images/Charui/vegeta_combat_model_dead.png");
				Present(sprite, false);
				VegetaCombatPresentation.StopAllMotion(sprite, spot, size);
			}
		}

		private static bool StillThere(Sprite2D sprite)
		{
			if (sprite != null)
			{
				return GodotObject.IsInstanceValid((GodotObject)(object)sprite);
			}
			return false;
		}

		private static void WearIfThere(Sprite2D sprite, string file)
		{
			if (FileThere(file))
			{
				sprite.Texture = LoadPicture(file);
			}
		}

		public static void FaceNearest(Creature c, Sprite2D sprite)
		{
			SurroundedPower between = ((c != null) ? c.GetPower<SurroundedPower>() : null);
			if (between != null)
			{
				sprite.FlipH = between.Facing == SurroundedPower.Direction.Left;
				return;
			}
			NCreature val = NodeFor(c);
			if (val != null)
			{
				NCreature val3 = ClosestFoe(c, val);
				if (val3 != null)
				{
					sprite.FlipH = ((Control)val3).GlobalPosition.X < ((Control)val).GlobalPosition.X;
				}
			}
		}

		private static NCreature ClosestFoe(Creature c, NCreature me)
		{
			NCreature result = null;
			float num = float.MaxValue;
			foreach (NCreature val in NCombatRoom.Instance.CreatureNodes)
			{
				Creature val2 = FoeOn(val, c);
				if (val2 != null)
				{
					float num2 = Math.Abs(((Control)val).GlobalPosition.X - ((Control)me).GlobalPosition.X);
					if (num2 < num)
					{
						num = num2;
						result = NodeFor(val2);
					}
				}
			}
			return result;
		}

		private static Creature FoeOn(NCreature node, Creature c)
		{
			Creature val = ((node != null) ? node.Entity : null);
			if (val == null || val == c || val.IsDead || val.Side == c.Side)
			{
				return null;
			}
			return val;
		}

		public static bool TryChest(Creature creature, out Vector2 world)
		{
			world = Vector2.Zero;
			NCreatureVisuals val = VisualsOf(creature);
			if (val == null)
			{
				return false;
			}
			world = ChestOf(StaticModelOf((Node)(object)val), (Node2D)(object)val);
			return true;
		}

		private static Vector2 ChestOf(Sprite2D model, Node2D visuals)
		{
			if (model != null && model.Texture != null)
			{
				Rect2 rect = model.GetRect();
				return ((Node2D)model).ToGlobal(rect.GetCenter()) + new Vector2(0f, -8f);
			}
			Node2D val = (Node2D)((model != null) ? ((object)model) : ((object)visuals));
			return val.GlobalPosition + new Vector2(0f, -36f);
		}

		public static void HideCombatBodyForMap(Node root)
		{
			if (root != null)
			{
				Stack<Node> stack = new Stack<Node>();
				stack.Push(root);
				while (stack.Count > 0)
				{
					HideAmong(stack.Pop(), stack);
				}
			}
		}

		private static void HideAmong(Node parent, Stack<Node> waiting)
		{
			foreach (Node child in parent.GetChildren(false))
			{
				HideIfBody(child);
				waiting.Push(child);
			}
		}

		private static void HideIfBody(Node node)
		{
			CanvasItem val = (CanvasItem)(object)((node is CanvasItem) ? node : null);
			if (val != null && VegetaMod.VegetaCode.Patches.VegetaPatchCode.IsVegetaVisual(node) && val.Visible)
			{
				val.Visible = false;
				((GodotObject)val).SetMeta((StringName)("vegeta_map_hidden"), (Variant)(true));
			}
		}

		public static ImageTexture PowerBallThrowGlow()
		{
			return CachedGlow(1, 0);
		}

		public static ImageTexture FinalFlashGlow()
		{
			return CachedGlow(2, 1);
		}

		public static ImageTexture FinalShineGlow()
		{
			return CachedGlow(3, 1);
		}

		private static ImageTexture CachedGlow(int slot, int shade)
		{
			if (s_glows[slot] == null)
			{
				s_glows[slot] = ImageTexture.CreateFromImage(Radial(shade));
			}
			return s_glows[slot];
		}

		public static Texture2D Sphere()
		{
			if (s_sphere == null)
			{
				s_sphere = (Texture2D)(object)ImageTexture.CreateFromImage(Radial(2));
			}
			return s_sphere;
		}

		private static Image Radial(int shade)
		{
			Image val = BlankSheet();
			for (int i = 0; i < 128; i++)
			{
				PaintRow(val, shade, i);
			}
			return val;
		}

		private static Image BlankSheet()
		{
			return Image.CreateEmpty(128, 128, false, (Image.Format)5);
		}

		private static void PaintRow(Image img, int shade, int row)
		{
			for (int i = 0; i < 128; i++)
			{
				img.SetPixel(i, row, Shade(shade, Distance(i, row)));
			}
		}

		private static float Distance(int col, int row)
		{
			float num = Centred(col);
			float num2 = Centred(row);
			return Mathf.Sqrt(num * num + num2 * num2);
		}

		private static float Centred(int i)
		{
			return ((float)i + 0.5f - 64f) / 64f;
		}

		private static Color Shade(int shade, float d)
		{
			if (shade == 1)
			{
				return new Color(1f, 1f, 1f, (d >= 1f) ? 0f : Mathf.Pow(1f - d, 1.3f));
			}
			if (d >= 1f)
			{
				return new Color(0f, 0f, 0f, 0f);
			}
			if (shade != 0)
			{
				return SpherePixel(d);
			}
			return MoonPixel(d);
		}

		private static Color MoonPixel(float d)
		{
			float num = Mathf.Clamp(1f - d / 0.45f, 0f, 1f);
			float num2 = Mathf.Pow(1f - d, 1.25f);
			return new Color(0.82f + 0.18f * num, 0.9f + 0.1f * num, 1f, num2);
		}

		private static Color SpherePixel(float d)
		{
			Color sphereDark = SphereDark;
			Color result = sphereDark.Lerp(SphereEdge, Mathf.Pow(d, 2.2f));
			result.A = Mathf.Clamp((1f - d) / 0.12f, 0f, 1f);
			return result;
		}

		private static Gradient RingFade(Color ring, float clearTo, float ringAt)
		{
			Color val = default(Color);
			val = new Color(ring.R, ring.G, ring.B, 0f);
			Gradient val2 = new Gradient();
			BothEnds(val2, val);
			val2.AddPoint(clearTo, val);
			val2.AddPoint(ringAt, ring);
			return val2;
		}

		private static void BothEnds(Gradient g, Color colour)
		{
			g.SetColor(0, colour);
			g.SetColor(1, colour);
		}

		private static GradientTexture2D RadialSheet(Gradient g)
		{
			GradientTexture2D val = new GradientTexture2D();
			val.Width = 128;
			val.Height = 128;
			val.Fill = (GradientTexture2D.FillEnum)1;
			val.FillFrom = new Vector2(0.5f, 0.5f);
			val.FillTo = new Vector2(0.5f, 0f);
			val.Gradient = g;
			return val;
		}

		static VegetaLookCraft()
		{
			HighForms = new VegetaAuraForm[5]
			{
				VegetaAuraForm.UltraEgoDestroyer,
				VegetaAuraForm.UltraEgo,
				VegetaAuraForm.SuperSaiyan4,
				VegetaAuraForm.SuperSaiyanBlue,
				VegetaAuraForm.SuperSaiyanGod
			};
			GodTier = new VegetaAuraForm[4]
			{
				VegetaAuraForm.SuperSaiyanGod,
				VegetaAuraForm.SuperSaiyanBlue,
				VegetaAuraForm.UltraEgo,
				VegetaAuraForm.UltraEgoDestroyer
			};
			StandSpot = new Vector2(0f, -180f);
			StandSize = new Vector2(0.176f, 0.176f);
			SphereDark = new Color(0.09f, 0f, 0.15f, 1f);
			SphereEdge = new Color(0.34f, 0.03f, 0.52f, 1f);
			s_glows = (ImageTexture[])(object)new ImageTexture[4];
		}
	}
}
