using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaKiArt
	{
		private sealed class Strike
		{
			public float FlashK;

			public float FlashLife;

			public float FlashStretch;

			public float RingK;

			public float RingSquash;

			public float RingLife;

			public int Sparks;

			public float SparkK;

			public float SparkSpread;

			public float SparkMin;

			public float SparkMax;

			public float SparkLife;

			public int Motes;

			public float MoteSpread;

			public float MoteMin;

			public float MoteMax;

			public float MoteLife;

			public float MoteFall;
		}

		private sealed class Shell
		{
			public int Px;

			public float Boost;

			public float Falloff;

			public float Wide;

			public float Tall;

			public float Alpha;

			public float Start;

			public float Peak;

			public float FlyWide;

			public float FlyTall;

			public double FadeIn;

			public double Swell;

			public double FadeOut;
		}

		private sealed class BlastLook
		{
			public string HitName;

			public float HitWhite;

			public float HitK;

			public int HitSparks;

			public float HitSparkMax;

			public int HitDots;

			public float HitDotMax;

			public bool HitRing;

			public string ShotName;

			public float ShotWhite;

			public float ShotGrow;

			public int ShotTrail;
		}

		private static readonly Strike FistRecipe;

		private static readonly Strike PalmRecipe;

		private static readonly Strike SlashRecipe;

		private static readonly Shell[] ShotBall;

		private static readonly Shell[] OrbBall;

		private static readonly BlastLook NormalBlast;

		private static readonly BlastLook EchoBlast;

		private static readonly Color KiOrange;

		private static float Facing(Sprite2D model)
		{
			if (!model.FlipH)
			{
				return 1f;
			}
			return -1f;
		}

		private static float Forward(float facing)
		{
			if (!(facing < 0f))
			{
				return 0f;
			}
			return (float)Math.PI;
		}

		private static Sprite2D Dress(Sprite2D s, Texture2D tex, Color tint)
		{
			s.Texture = tex;
			s.Centered = true;
			((CanvasItem)s).Material = (Material)(object)VegetaFxKit.Additive();
			((CanvasItem)s).Modulate = tint;
			return s;
		}

		private static Sprite2D Settle(Sprite2D s, Vector2 size, int layer)
		{
			((Node2D)s).Scale = size;
			((CanvasItem)s).ZIndex = layer;
			return s;
		}

		private static Sprite2D Strip(Sprite2D s, Texture2D tex, float shift, Material shader, Vector2 size)
		{
			s.Texture = tex;
			s.Centered = true;
			s.Offset = new Vector2(shift, 0f);
			((CanvasItem)s).Material = (Material)((shader != null) ? ((object)shader) : ((object)VegetaFxKit.Additive()));
			((Node2D)s).Scale = size;
			return s;
		}

		private static Node2D Named(string name, int layer)
		{
			Node2D val = new Node2D();
			((Node)val).Name = (StringName)(name);
			((CanvasItem)val).ZIndex = layer;
			return val;
		}

		private static float Aim(Node2D h, Vector2 from, Vector2 to, bool scaleFirst)
		{
			Vector2 val = to - from;
			float num = val.Angle();
			if (scaleFirst)
			{
				h.GlobalScale = Vector2.One;
				h.GlobalPosition = from;
			}
			else
			{
				h.GlobalPosition = from;
				h.GlobalScale = Vector2.One;
			}
			h.GlobalRotation = num;
			return num;
		}

		private static void AimLocal(Node2D h, Vector2 from, Vector2 to)
		{
			h.GlobalPosition = from;
			Vector2 val = to - from;
			h.Rotation = val.Angle();
		}

		private static Tween Together(Node n)
		{
			Tween val = n.CreateTween();
			val.SetParallel(true);
			return val;
		}

		private static PropertyTweener Step(Tween on, GodotObject what, NodePath prop, Variant value, double time)
		{
			return on.TweenProperty(what, prop, value, time);
		}

		private static PropertyTweener Step(Tween on, GodotObject what, NodePath prop, Variant value, double time, Tween.TransitionType trans, Tween.EaseType ease)
		{
			return on.TweenProperty(what, prop, value, time).SetTrans(trans).SetEase(ease);
		}

		private static void Release(Tween on, Node node)
		{
			on.TweenCallback(Callable.From((Action)delegate
			{
				VegetaFxKit.FreeLater(node);
			}));
		}

		private static void DropWhenDone(Tween t, Node node)
		{
			t.Finished += delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)node))
				{
					node.QueueFree();
				}
			};
		}

		private static void Jolt()
		{
			VegetaFxPunch.Feedback((ShakeStrength)4, (ShakeDuration)2, true);
		}

		private static bool Present(string path, string complaint, string detail)
		{
			if (ResourceLoader.Exists(path, ""))
			{
				return true;
			}
			GD.PrintErr(complaint + detail);
			return false;
		}

		private static Vector2 PastTheFoes(Player player, Sprite2D model, Creature target, Vector2 origin, float facing, float reach)
		{
			float num = 320f * facing;
			float x;
			if (!VegetaFxKit.FarthestEnemyX(player, model, out x))
			{
				Vector2 world;
				if (target == null || !VegetaFxKit.ChestOf(target, out world))
				{
					return origin + new Vector2(reach * facing, 0f);
				}
				x = world.X;
			}
			return new Vector2(x + num, origin.Y);
		}

		private static Sprite2D Glows(Shell[] ball, int i, Color main, Color clear, Color rim, float alpha)
		{
			Shell shell = ball[i];
			ImageTexture tex = ((i < 2) ? VegetaFxKit.SoftGlowTexture(shell.Px, main, clear, shell.Boost, shell.Falloff) : VegetaFxKit.SoftGlowTexture(shell.Px, Colors.White, rim, shell.Boost, shell.Falloff));
			return Dress(new Sprite2D(), (Texture2D)(object)tex, new Color(1f, 1f, 1f, alpha));
		}

		private static Vector2 ShellSize(Shell sh, float d, float stretch, bool flying)
		{
			float num = (flying ? sh.FlyWide : sh.Wide);
			float num2 = (flying ? sh.FlyTall : sh.Tall);
			return new Vector2(d * num * stretch / (float)sh.Px, d * num2 / (float)sh.Px);
		}

		private static void Pop(Sprite2D muzzle, Vector2 peak, double swell, double fade)
		{
			Tween val = Together((Node)(object)muzzle);
			Step(val, (GodotObject)(object)muzzle, (NodePath)("scale"), (Variant)(peak), swell, (Tween.TransitionType)7, (Tween.EaseType)1);
			Step(val, (GodotObject)(object)muzzle, (NodePath)("modulate:a"), (Variant)(0f), fade);
			Release(val.Chain(), (Node)(object)muzzle);
		}

		private static void Flare(Node2D holder, float size, Color core, Strike r)
		{
			VegetaFxBursts.Flash(holder, size * r.FlashK, core, r.FlashLife, r.FlashStretch);
		}

		private static void Scatter(Node2D holder, float size, Color core, Color ki, float aim, Strike r)
		{
			VegetaFxBursts.KiSparks(holder, r.Sparks, size * r.SparkK, core, aim, Mathf.DegToRad(r.SparkSpread), r.SparkMin, r.SparkMax, r.SparkLife);
			VegetaFxBursts.KiMotes(holder, r.Motes, size, core, ki, aim, Mathf.DegToRad(r.MoteSpread), r.MoteMin, r.MoteMax, r.MoteLife, r.MoteFall);
		}

		private static void Spray(Node2D holder, float size, Color core, Color ki, float aim, Strike r)
		{
			Flare(holder, size, core, r);
			VegetaFxBursts.KiRing(holder, size * r.RingK, r.RingSquash, ki, r.RingLife, 0f);
			Scatter(holder, size, core, ki, aim, r);
		}

		public static void KiFist(Node2D holder, float size, Color core, Color ki, int n, float facing)
		{
			Spray(holder, size, core, ki, Forward(facing) + Mathf.DegToRad((n % 2 == 0) ? (-8f) : 10f), FistRecipe);
		}

		public static void KiPalm(Node2D holder, float size, Color core, Color ki, float facing)
		{
			Spray(holder, size, core, ki, Forward(facing), PalmRecipe);
		}

		private static void Sweep(Sprite2D arc, Vector2 wide)
		{
			Tween val = Together((Node)(object)arc);
			Step(val, (GodotObject)(object)arc, (NodePath)("modulate:a"), (Variant)(1f), 0.05);
			Step(val, (GodotObject)(object)arc, (NodePath)("scale"), (Variant)(wide), 0.14, (Tween.TransitionType)4, (Tween.EaseType)1);
			Step(val.Chain(), (GodotObject)(object)arc, (NodePath)("modulate:a"), (Variant)(0f), 0.09, (Tween.TransitionType)1, (Tween.EaseType)0);
			Release(val.Chain(), (Node)(object)arc);
		}

		public static void KiSlash(Node2D holder, float size, Color core, Color ki, int n, float facing)
		{
			float num = Mathf.DegToRad((n % 2 == 0) ? (-34f) : 26f);
			float num2 = ((facing < 0f) ? ((float)Math.PI - num) : num);
			Sprite2D val = Dress(new Sprite2D(), (Texture2D)(object)VegetaFxKit.KiCrescent(), new Color(core.R, core.G, core.B, 0f));
			((Node2D)val).Rotation = num2;
			((Node2D)val).Scale = new Vector2(size * 0.62f, size);
			((Node2D)val).Position = new Vector2(-Mathf.Cos(num2), -Mathf.Sin(num2)) * (size * 62f);
			((CanvasItem)val).ZIndex = 1;
			((Node)holder).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			Sweep(val, new Vector2(size * 1.7f, size * 1.28f));
			Flare(holder, size, core, SlashRecipe);
			Scatter(holder, size, core, ki, num2, SlashRecipe);
		}

		public static Node2D KiBlastImpact(Creature enemy, bool echo)
		{
			try
			{
				BlastLook blastLook = (echo ? EchoBlast : NormalBlast);
				Node2D val = VegetaFxKi.HolderAtChest(blastLook.HitName, enemy);
				VegetaKiHits.Land(val, 0.92f * blastLook.HitK, VegetaKiPen.Orange);
				return val;
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Ki blast hit failed: " + ex);
				return null;
			}
		}

		public static Vector2 BeamTip(Sprite2D model, Creature target, Vector2 origin, Player player)
		{
			Vector2 flatEnd = PastTheFoes(player, model, target, origin, Facing(model), 900f);
			return VegetaUltraEgoAndApeEnds.GreatApeBeamEnd(flatEnd, player, target, origin);
		}

		private static Sprite2D ModelOf(Player player, out Creature me, out Node2D visuals)
		{
			me = ((player != null) ? player.Creature : null);
			NCombatRoom instance = NCombatRoom.Instance;
			NCreature val = ((me != null && instance != null) ? instance.GetCreatureNode(me) : null);
			visuals = (Node2D)(object)((val != null) ? val.Visuals : null);
			if (visuals == null)
			{
				return null;
			}
			return ((Node)visuals).GetNodeOrNull<Sprite2D>((NodePath)("StaticModel"));
		}

		public static void KiBlastShot(Player player, CardPlay cardPlay, bool echo)
		{
			try
			{
				Creature me;
				Node2D visuals;
				Sprite2D val = ModelOf(player, out me, out visuals);
				if (val != null)
				{
					BlastLook blastLook = (echo ? EchoBlast : NormalBlast);
					float dir = Facing(val);
					Vector2 val2 = VegetaFxKi.BeamOrigin(val, me);
					Vector2 val3 = VegetaFxKit.KiBlastLanding(cardPlay.Target, val2, dir);
					VegetaKiHits.KiBlast((Node)(object)visuals, val2, val3, blastLook.ShotGrow);
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Ki blast projectile failed: " + ex);
			}
		}

		private static NoiseTexture2D Ripples(float frequency)
		{
			return VegetaRunAndUiHooks.Ripples(frequency);
		}

		private static void Feed(ShaderMaterial mat, string[] keys, Variant[] values)
		{
			for (int i = 0; i < keys.Length; i++)
			{
				mat.SetShaderParameter((StringName)(keys[i]), values[i]);
			}
		}

		public static bool ShaderBeam(Node container, Vector2 from, Vector2 to, Color beamColor, Color coreColor, float thickness, float grow, float hold, float fade, bool dark, float orbScale)
		{
			string text = (dark ? "res://Vegeta/Shaders/vegeta_energy_beam_dark.gdshader" : "res://Vegeta/Shaders/vegeta_galick_gun_beam.gdshader");
			if (!Present(text, "[Vegeta][Vfx] beam shader missing: ", text))
			{
				return false;
			}
			Shader val = ResourceLoader.Load<Shader>(text, (string)null, (ResourceLoader.CacheMode)1);
			if (val == null)
			{
				GD.PrintErr("[Vegeta][Vfx] beam shader failed to load.");
				return false;
			}
			NoiseTexture2D val2 = Ripples(0.014f);
			ShaderMaterial val3 = new ShaderMaterial();
			val3.Shader = val;
			Feed(val3, new string[5] { "noise_tex", "beam_color", "core_color", "progress", "intensity" }, (Variant[])(object)new Variant[5]
			{
				(Variant)((GodotObject)(object)val2),
				(Variant)(beamColor),
				(Variant)(coreColor),
				(Variant)(0f),
				(Variant)(1f)
			});
			Node2D val4 = Named("VegetaEnergyBeamFx", 24);
			container.AddChild((Node)(object)val4, false, (Node.InternalMode)0);
			Aim(val4, from, to, false);
			Image val5 = Image.CreateEmpty(256, 64, false, (Image.Format)5);
			val5.Fill(Colors.White);
			float num = Math.Max(from.DistanceTo(to), 1f);
			float num2 = (dark ? 1f : 1.1f);
			((Node)val4).AddChild((Node)(object)Strip(new Sprite2D(), (Texture2D)(object)ImageTexture.CreateFromImage(val5), 128f, (Material)(object)val3, new Vector2(num * num2 / 256f, thickness / 64f)), false, (Node.InternalMode)0);
			if (orbScale > 0f)
			{
				BeamOrb(val4, beamColor, coreColor, thickness, orbScale, grow, hold, fade);
			}
			Tween val6 = ((Node)val4).CreateTween();
			Step(val6, (GodotObject)(object)val3, (NodePath)("shader_parameter/progress"), (Variant)(1f / num2), grow, (Tween.TransitionType)7, (Tween.EaseType)1);
			val6.TweenInterval((double)hold);
			Step(val6, (GodotObject)(object)val3, (NodePath)("shader_parameter/intensity"), (Variant)(0f), fade);
			DropWhenDone(val6, (Node)(object)val4);
			return true;
		}

		public static void BeamOrb(Node2D holder, Color beamColor, Color coreColor, float thickness, float orbScale, float grow, float hold, float fade)
		{
			try
			{
				float num = 0.2392f * thickness * orbScale;
				float num2 = num * 0.22f;
				Color clear = default(Color);
				clear = new Color(beamColor.R, beamColor.G, beamColor.B, 0f);
				Sprite2D[] array = (Sprite2D[])(object)new Sprite2D[3];
				for (int i = 0; i < 3; i++)
				{
					Shell shell = OrbBall[i];
					Sprite2D val = Glows(OrbBall, i, beamColor, clear, coreColor, 0f);
					((Node2D)val).Scale = new Vector2(shell.Start, shell.Start);
					((Node2D)val).Position = new Vector2(num2, 0f);
					((CanvasItem)val).ZIndex = i - 1;
					array[i] = val;
				}
				Sprite2D[] array2 = array;
				foreach (Sprite2D val2 in array2)
				{
					((Node)holder).AddChild((Node)(object)val2, false, (Node.InternalMode)0);
				}
				Tween val3 = Together((Node)(object)holder);
				for (int k = 0; k < 3; k++)
				{
					Shell shell2 = OrbBall[k];
					Step(val3, (GodotObject)(object)array[k], (NodePath)("modulate:a"), (Variant)(shell2.Peak), (double)grow * shell2.FadeIn, (Tween.TransitionType)4, (Tween.EaseType)1);
					Step(val3, (GodotObject)(object)array[k], (NodePath)("scale"), (Variant)(ShellSize(shell2, num, 1.55f, false)), (double)grow * shell2.Swell, (Tween.TransitionType)5, (Tween.EaseType)1);
				}
				Vector2 val4 = ShellSize(OrbBall[1], num, 1.55f, false);
				Step(val3.Chain(), (GodotObject)(object)array[1], (NodePath)("scale"), (Variant)(val4 * 0.9f), (double)hold * 0.5, (Tween.TransitionType)1, (Tween.EaseType)2);
				Step(val3.Chain(), (GodotObject)(object)array[1], (NodePath)("scale"), (Variant)(val4 * 1.02f), (double)hold * 0.5, (Tween.TransitionType)1, (Tween.EaseType)2);
				for (int l = 0; l < 3; l++)
				{
					Step((l == 0) ? val3.Chain() : val3.Parallel(), (GodotObject)(object)array[l], (NodePath)("modulate:a"), (Variant)(0f), (double)fade * OrbBall[l].FadeOut, (Tween.TransitionType)1, (Tween.EaseType)0);
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Beam muzzle orb failed: " + ex);
			}
		}

		private static void Unroll(Tween t, Sprite2D strip, Vector2 full, double time, Node2D fader, double fadeTime, double delay, Node2D holder)
		{
			Step(t, (GodotObject)(object)strip, (NodePath)("scale"), (Variant)(full), time, (Tween.TransitionType)10, (Tween.EaseType)1);
			Step(t, (GodotObject)(object)fader, (NodePath)("modulate:a"), (Variant)(0f), fadeTime).SetDelay(delay);
			DropWhenDone(t, (Node)(object)holder);
		}

		public static void TexturedGalick(Node2D anchor, Vector2 from, Vector2 to, Texture2D tex)
		{
			Node2D val = Named("GalickGunBeamTexFx", 24);
			((Node)anchor).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			AimLocal(val, from, to);
			int num = Math.Max(tex.GetWidth(), 1);
			float num2 = from.DistanceTo(to);
			Sprite2D val2 = Strip(new Sprite2D(), tex, (float)num * 0.5f, null, new Vector2(Math.Max(num2 * 0.2f, 32f) / (float)num, 0.18f));
			((Node)val).AddChild((Node)(object)val2, false, (Node.InternalMode)0);
			Unroll(Together((Node)(object)val), val2, new Vector2(num2 / (float)num, 0.378f), 0.22, (Node2D)(object)val2, 0.48, 0.12, val);
		}

		private static Sprite2D Bead(Node2D parent, float alpha, float x, Vector2 size)
		{
			Sprite2D val = VegetaFxKit.BlueGlowSprite(alpha, 0f);
			((Node2D)val).Position = new Vector2(x, 0f);
			((Node2D)val).Scale = size;
			((Node)parent).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			return val;
		}

		private static GradientTexture2D Sideways(Gradient g, int w, int h)
		{
			GradientTexture2D val = new GradientTexture2D();
			val.Width = w;
			val.Height = h;
			val.Fill = (GradientTexture2D.FillEnum)0;
			val.FillFrom = new Vector2(0f, 0.5f);
			val.FillTo = new Vector2(1f, 0.5f);
			val.Gradient = g;
			return val;
		}

		private static GradientTexture2D BeamFade()
		{
			Color[] array = (Color[])(object)new Color[4]
			{
				new Color(0.95f, 1f, 1f, 0f),
				new Color(0.45f, 0.92f, 1f, 0.95f),
				new Color(0.2f, 0.55f, 1f, 0.45f),
				new Color(0.08f, 0.25f, 0.9f, 0f)
			};
			Gradient val = new Gradient();
			for (int i = 0; i < array.Length; i++)
			{
				if (i < 2)
				{
					val.SetColor(i, array[i]);
				}
				else
				{
					val.AddPoint((i == 2) ? 0.65f : 1f, array[i]);
				}
			}
			return Sideways(val, 256, 96);
		}

		public static void PlainGalick(Node2D anchor, Vector2 from, Vector2 to)
		{
			Node2D val = Named("GalickGunBeamFx", 24);
			((Node)anchor).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			AimLocal(val, from, to);
			float num = from.DistanceTo(to);
			Sprite2D what = Bead(val, 0.35f, num * 0.5f, new Vector2(0.45f, 0.29920003f));
			Sprite2D what2 = Bead(val, 0.55f, num * 0.55f, new Vector2(0.22f, 0.21964f));
			GradientTexture2D tex = BeamFade();
			Sprite2D val2 = Strip(new Sprite2D(), (Texture2D)(object)tex, 128f, null, new Vector2(Math.Max(num * 0.2f, 32f) / 256f, 0.34f));
			((Node)val).AddChild((Node)(object)val2, false, (Node.InternalMode)0);
			Tween val3 = Together((Node)(object)val);
			Step(val3, (GodotObject)(object)what, (NodePath)("scale"), (Variant)(new Vector2(0.95f, 0.74969995f)), 0.22, (Tween.TransitionType)1, (Tween.EaseType)1);
			Step(val3, (GodotObject)(object)what2, (NodePath)("scale"), (Variant)(new Vector2(0.65f, 0.48960003f)), 0.2, (Tween.TransitionType)10, (Tween.EaseType)1);
			Unroll(val3, val2, new Vector2(num / 256f, 0.425f), 0.2, val, 0.42, 0.11, val);
		}

		public static void BigBangAttack(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D model, Color? tint)
		{
			try
			{
				Node2D anchor = (Node2D)(object)((visualsRoot is Node2D) ? visualsRoot : null);
				if (anchor == null || model == null)
				{
					return;
				}
				Creature val2 = VegetaFxKit.MainTarget(player, cardPlay);
				if (cardPlay.Target != null)
				{
					VegetaFormVisuals.RefreshFacingToTarget(player.Creature, cardPlay.Target);
				}
				float num = Facing(model);
				Vector2 mid = ((Node2D)model).GlobalPosition + new Vector2(70f * num, -70f);
				Vector2 val4 = PastTheFoes(player, model, val2, mid, num, 880f);
				Vector2 world;
				Vector2 burstAt = (Vector2)((val2 != null && VegetaFxKit.ChestOf(val2, out world)) ? new Vector2(world.X, mid.Y) : val4);
				if (val2 != null) { val4 = burstAt; }
				Vector2 val3;
				if (!VegetaFrames.TryOrigin(model, player.Creature, out val3))
				{
					val3 = mid;
				}
				Node2D holder = Named("VegetaBigBangAttackFx", 26);
				VegetaBigBangScale.TagHolder(holder, tint);
				((Node)anchor).AddChild((Node)(object)holder, false, (Node.InternalMode)0);
				Aim(holder, val3, val4, true);
				VegetaBigBangOrb.Ride(holder, tint);
				NCombatRoom here = NCombatRoom.Instance;
				NCreature ground = ((here == null) ? null : here.GetCreatureNode((val2 != null) ? val2 : player.Creature));
				VegetaKiHits.BigBang((Node)(object)anchor, val3, val4, (ground != null) ? ground.GlobalPosition.Y : (val4.Y + 150f), VegetaBigBangScale.BigBangScale(0.625f, tint), 0.5f, tint);
				Tween val8 = ((Node)holder).CreateTween();
				val8.SetParallel(false);
				Step(val8, (GodotObject)(object)holder, (NodePath)("global_position"), (Variant)(val4), 0.5, (Tween.TransitionType)4, (Tween.EaseType)0);
				val8.TweenCallback(Callable.From((Action)delegate
				{
					Jolt();
				}));
				val8.TweenInterval(VegetaBigBangOrb.Blast + 0.03f);   // the blast burns out by itself
				Release(val8, (Node)(object)holder);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Big Bang Attack effect failed: " + ex);
			}
		}

		public static void FinalExplosionBurst(Player player, Node visualsRoot, Sprite2D model)
		{
			try
			{
				Node2D val = (Node2D)(object)((visualsRoot is Node2D) ? visualsRoot : null);
				if (val == null || model == null)
				{
					return;
				}
				Node2D holder = Named("VegetaFinalExplosionFx", 30);
				((Node)val).AddChild((Node)(object)holder, false, (Node.InternalMode)0);
				Rect2 rect = model.GetRect();
				Vector2 at = ((Node2D)model).ToGlobal(rect.GetCenter());
				Vector2 feet = ((Node2D)model).ToGlobal(new Vector2(rect.GetCenter().X, rect.End.Y));
				holder.GlobalPosition = at;
				holder.GlobalScale = Vector2.One;
				Sprite2D ring = VegetaKiMoves.Ring(holder, VegetaKiMoves.Fire);
				const int count = 16;
				Sprite2D[] rush = new Sprite2D[count];
				for (int i = 0; i < count; i++)
				{
					rush[i] = VegetaKiMoves.Tail(holder, VegetaKiMoves.Gold);
				}
				Sprite2D ball = VegetaKiMoves.Ball(holder, VegetaKiMoves.Gold), blast = VegetaKiMoves.Ball(holder, VegetaKiMoves.Sun);
				VegetaKiMoves.Sparks sparks = new VegetaKiMoves.Sparks(holder, VegetaKiMoves.Fire, 34, 520f, 1250f, 500f, 0.55f, 2, 9f);
				bool gone = false;
				const float length = 0.9f, bang = 0.26f;
				Tween tw = ((Node)holder).CreateTween();
				tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float t)
				{
					for (int i = 0; i < count; i++)
					{
						float late = Mathf.PosMod(i * 0.618f, 1f), p = VegetaKiMoves.Win(t, 0.1f * late, 0.1f * late + 0.15f), an = i * 0.3927f + late, r = 230f * (1f - p * p);
						Vector2 way = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
						VegetaKiMoves.SetTail(rush[i], at + way * (r + 130f), at + way * r, 7f, t, 14f, (p > 0f && p < 1f) ? 1f : 0f, true);
					}
					if (t < bang)
					{
						VegetaKiMoves.SetBall(ball, at, 62f * VegetaKiMoves.Out(VegetaKiMoves.Win(t, 0.02f, 0.2f)) * (1f - 0.35f * VegetaKiMoves.Win(t, 0.2f, 0.26f)), t, 0f, 0.96f);
						return;
					}
					if (!gone)
					{
						gone = true;
						VegetaKiMoves.Hide(ball);
						Jolt();
					}
					float u = t - bang, k = VegetaKiMoves.Out(u / 0.42f);
					VegetaKiMoves.SetRing(ring, feet, new Vector2(150f + 600f * k, 45f + 190f * k), t, 1f - VegetaKiMoves.Win(u, 0.12f, 0.46f), 1.2f);
					VegetaKiMoves.SetBall(blast, at, 60f + 190f * VegetaKiMoves.Out(u / 0.26f), t, Mathf.Max(0f, (u - 0.24f) / 0.36f) * 1.5f, 1f - VegetaKiMoves.Win(u, 0.5f, 0.62f));
					sparks.Set(at, u);
				}), (Variant)(0f), (Variant)(length), (double)length);
				Release(tw, (Node)(object)holder);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Final Explosion failed: " + ex);
			}
		}

		static VegetaKiArt()
		{
			FistRecipe = new Strike
			{
				FlashK = 0.8f,
				FlashLife = 0.18f,
				FlashStretch = 1f,
				RingK = 1.18f,
				RingSquash = 0.62f,
				RingLife = 0.17f,
				Sparks = 6,
				SparkK = 0.62f,
				SparkSpread = 62f,
				SparkMin = 96f,
				SparkMax = 168f,
				SparkLife = 0.2f,
				Motes = 30,
				MoteSpread = 80f,
				MoteMin = 140f,
				MoteMax = 420f,
				MoteLife = 0.36f,
				MoteFall = 260f
			};
			PalmRecipe = new Strike
			{
				FlashK = 0.92f,
				FlashLife = 0.24f,
				FlashStretch = 1.45f,
				RingK = 1.55f,
				RingSquash = 0.66f,
				RingLife = 0.2f,
				Sparks = 7,
				SparkK = 0.55f,
				SparkSpread = 26f,
				SparkMin = 140f,
				SparkMax = 250f,
				SparkLife = 0.26f,
				Motes = 40,
				MoteSpread = 30f,
				MoteMin = 240f,
				MoteMax = 620f,
				MoteLife = 0.42f,
				MoteFall = 90f
			};
			SlashRecipe = new Strike
			{
				FlashK = 0.58f,
				FlashLife = 0.16f,
				FlashStretch = 1f,
				Sparks = 5,
				SparkK = 0.5f,
				SparkSpread = 28f,
				SparkMin = 110f,
				SparkMax = 190f,
				SparkLife = 0.2f,
				Motes = 24,
				MoteSpread = 34f,
				MoteMin = 200f,
				MoteMax = 500f,
				MoteLife = 0.32f,
				MoteFall = 220f
			};
			ShotBall = new Shell[3]
			{
				new Shell
				{
					Px = 128,
					Boost = 0f,
					Falloff = 1.6f,
					Wide = 1.55f,
					Tall = 1.4f,
					Alpha = 0.85f
				},
				new Shell
				{
					Px = 112,
					Boost = 0.34f,
					Falloff = 1.4f,
					Wide = 1.1f,
					Tall = 1f,
					Alpha = 1f,
					FlyWide = 1.45f,
					FlyTall = 0.82f
				},
				new Shell
				{
					Px = 96,
					Boost = 0.5f,
					Falloff = 2f,
					Wide = 0.62f,
					Tall = 0.58f,
					Alpha = 1f,
					FlyWide = 0.88f,
					FlyTall = 0.46f
				}
			};
			OrbBall = new Shell[3]
			{
				new Shell
				{
					Px = 160,
					Boost = 0f,
					Falloff = 1.55f,
					Wide = 1.3f,
					Tall = 1.18f,
					Start = 0.2f,
					Peak = 0.85f,
					FadeIn = 0.45,
					Swell = 0.7,
					FadeOut = 1.0
				},
				new Shell
				{
					Px = 144,
					Boost = 0.3f,
					Falloff = 1.32f,
					Wide = 1f,
					Tall = 1f,
					Start = 0.15f,
					Peak = 1f,
					FadeIn = 0.4,
					Swell = 0.65,
					FadeOut = 1.0
				},
				new Shell
				{
					Px = 128,
					Boost = 0.45f,
					Falloff = 1.86f,
					Wide = 0.58f,
					Tall = 0.58f,
					Start = 0.1f,
					Peak = 0.95f,
					FadeIn = 0.35,
					Swell = 0.6,
					FadeOut = 0.8
				}
			};
			NormalBlast = new BlastLook
			{
				HitName = "VegetaKiBlastFx",
				HitWhite = 0.68f,
				HitK = 1f,
				HitSparks = 3,
				HitSparkMax = 240f,
				HitDots = 16,
				HitDotMax = 320f,
				HitRing = false,
				ShotName = "VegetaKiBlastShot",
				ShotWhite = 0.62f,
				ShotGrow = 1f,
				ShotTrail = 44
			};
			EchoBlast = new BlastLook
			{
				HitName = "VegetaKiBlastEchoFx",
				HitWhite = 0.88f,
				HitK = 1.3f,
				HitSparks = 5,
				HitSparkMax = 330f,
				HitDots = 24,
				HitDotMax = 420f,
				HitRing = true,
				ShotName = "VegetaKiBlastEchoShot",
				ShotWhite = 0.8f,
				ShotGrow = 1.32f,
				ShotTrail = 64
			};
			KiOrange = new Color(1f, 0.62f, 0.16f, 1f);
		}
	}
}
