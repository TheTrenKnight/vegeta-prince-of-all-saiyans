using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaAura
	{
		public sealed class Look
		{
			public Color Main;

			public Color Edge;

			public Color Bolt;

			public bool Lightning;
		}

		public sealed class Bolt
		{
			public Line2D Glow;

			public Line2D Core;

			public Line2D BranchGlow;

			public Line2D BranchCore;
		}

		public sealed class Aura
		{
			public Node2D Node;

			public Sprite2D Model;

			public Creature Who;

			public ShaderMaterial Back;

			public ShaderMaterial Front;

			public Bolt[] Bolts;

			public Look From;

			public Look To;

			public int ToForm;

			public float Clock;

			public float Length;

			public float BlendClock;

			public float BoltClock;

			public float NextBolt;

			public float BoltLife;

			public float Level;

			public float Activity;

			public float BurstFrom;

			public float FadeFrom;

			public float FadeClock;

			public int BoltRound;

			public int BoltsLit;

			public bool Recheck;

			public bool Bursting;

			public bool Fading;

			public float DriverLast;
		}

		private const string NodeName = "VegetaChargeAuraVfx";

		private const string ShaderFile = "res://Vegeta/Shaders/vegeta_charge_aura.gdshader";

		private const string MaskFile = "res://Vegeta/Images/Vfx/vegeta_aura_neutral_mask.png";

		private static readonly Vector2 Nudge;

		private static readonly Vector2 MaskScale;

		private static readonly Color BoltBlue;

		private static readonly Dictionary<ulong, object> Live;

		// the game resets the fight: the old fight's sprites are let go
		public static void ForgetSprites() { Live.Clear(); }

		public static VegetaAuraForm CurrentForm(Creature c)
		{
			return VegetaLookCraft.CurrentForm(c);
		}

		private static bool Lasts(VegetaAuraForm form)
		{
			if (form >= VegetaAuraForm.Majin)
			{
				return form <= VegetaAuraForm.UltraEgoDestroyer;
			}
			return false;
		}

		private static float RestLevel(Aura a)
		{
			if (a.Who == null || !Lasts(CurrentForm(a.Who)))
			{
				return 0.72f;
			}
			return 1.25f;
		}

		private static Look MakeLook(string main, string edge, Color bolt, bool lightning)
		{
			Look look = new Look();
			look.Main = new Color(main);
			look.Edge = new Color(edge);
			look.Bolt = bolt;
			look.Lightning = lightning;
			return look;
		}

		private static Look LookFor(VegetaAuraForm form, Creature c)
		{
			switch ((int)form)
			{
			case 1:
			case 2:
			case 4:
				return MakeLook("ffd700", "ff9500", BoltBlue, false);
			case 3:
				return MakeLook("ffd700", "ff9500", BoltBlue, true);
			case 5:
				return MakeLook("ff3a2a", "ff1a5a", Colors.White, false);
			case 6:
				if (c != null && VegetaSuperSaiyanBlueEvolvedPower.IsEvolved(c))
				{
					return MakeLook("5a6dff", "2e2fe0", Colors.White, false);
				}
				return MakeLook("40f2ff", "00a6ff", Colors.White, false);
			case 7:
				return MakeLook("fff200", "ffc400", BoltBlue, false);
			case 8:
				return MakeLook("d58cff", "a040ff", Colors.White, false);
			case 9:
				return MakeLook("b44dff", "7a12d6", Colors.White, false);
			default:
				return MakeLook("ffffff", "c7d1dc", Colors.White, false);
			}
		}

		public static void CardPlayed(Sprite2D model, Creature c, string cardId)
		{
			VegetaTurnEndFix.AuraCardPlayed(model, c, cardId);
		}

		public static void Play(Sprite2D model, Creature c, string cardId)
		{
			VegetaLookCraft.Play(model, c, cardId);
		}

		public static void FormChanged(Sprite2D model, Creature c)
		{
			try
			{
				if (!Usable(model, c))
				{
					return;
				}
				Node parent = ((Node)model).GetParent();
				if (parent == null)
				{
					return;
				}
				VegetaAuraForm form = CurrentForm(c);
				Aura aura = Find(parent);
				if (aura == null && Lasts(form))
				{
					aura = Create(parent, model, c);
					if (aura == null)
					{
						return;
					}
					Keep(aura, form);
				}
				if (aura != null)
				{
					aura.Recheck = true;
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaAura");
			}
		}

		public static void Stop(Sprite2D model)
		{
			try
			{
				if (model != null && GodotObject.IsInstanceValid((GodotObject)(object)model))
				{
					Node parent = ((Node)model).GetParent();
					Aura aura = ((parent != null) ? Find(parent) : null);
					if (aura != null)
					{
						Remove(aura);
					}
				}
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaAura");
			}
		}

		public static bool Usable(Sprite2D model, Creature c)
		{
			if (model != null && GodotObject.IsInstanceValid((GodotObject)(object)model) && c != null)
			{
				return !c.IsDead;
			}
			return false;
		}

		public static Aura Find(Node holder)
		{
			Prune();
			Node2D nodeOrNull = holder.GetNodeOrNull<Node2D>((NodePath)("VegetaChargeAuraVfx"));
			if (nodeOrNull == null)
			{
				return null;
			}
			object value;
			if (Live.TryGetValue(((GodotObject)nodeOrNull).GetInstanceId(), out value))
			{
				return (Aura)value;
			}
			((Node)nodeOrNull).Name = (StringName)("VegetaChargeAuraVfxOld");
			((Node)nodeOrNull).QueueFree();
			return null;
		}

		private static void Prune()
		{
			List<ulong> list = null;
			foreach (KeyValuePair<ulong, object> item in Live)
			{
				if (!GodotObject.IsInstanceValid((GodotObject)(object)((Aura)item.Value).Node))
				{
					if (list == null)
					{
						list = new List<ulong>();
					}
					list.Add(item.Key);
				}
			}
			if (list == null)
			{
				return;
			}
			foreach (ulong item2 in list)
			{
				Live.Remove(item2);
			}
		}

		private static void Remove(Aura a)
		{
			if (GodotObject.IsInstanceValid((GodotObject)(object)a.Node))
			{
				Live.Remove(((GodotObject)a.Node).GetInstanceId());
				((Node)a.Node).QueueFree();
			}
		}

		public static Aura Create(Node holder, Sprite2D model, Creature c)
		{
			if (!ResourceLoader.Exists("res://Vegeta/Shaders/vegeta_charge_aura.gdshader", "") || !ResourceLoader.Exists("res://Vegeta/Images/Vfx/vegeta_aura_neutral_mask.png", ""))
			{
				return null;
			}
			Shader val = ResourceLoader.Load<Shader>("res://Vegeta/Shaders/vegeta_charge_aura.gdshader", (string)null, (ResourceLoader.CacheMode)1);
			Texture2D val2 = ResourceLoader.Load<Texture2D>("res://Vegeta/Images/Vfx/vegeta_aura_neutral_mask.png", (string)null, (ResourceLoader.CacheMode)1);
			if (val == null || val2 == null)
			{
				return null;
			}
			Aura aura = new Aura();
			aura.Node = new Node2D();
			((Node)aura.Node).Name = (StringName)("VegetaChargeAuraVfx");
			aura.Model = model;
			aura.Who = c;
			aura.Back = Layer(val, false, 0.58f, 0f);
			aura.Front = Layer(val, true, 0.38f, 5.37f);
			aura.From = LookFor(VegetaAuraForm.Base, c);
			aura.To = aura.From;
			holder.AddChild((Node)(object)aura.Node, false, (Node.InternalMode)0);
			((Node)aura.Node).AddChild((Node)(object)MaskSprite("BackAura", 0, val2, aura.Back), false, (Node.InternalMode)0);
			((Node)aura.Node).AddChild((Node)(object)MaskSprite("FrontAura", 1, val2, aura.Front), false, (Node.InternalMode)0);
			MakeBolts(aura);
			holder.MoveChild((Node)(object)aura.Node, ((Node)model).GetIndex(false));
			Live[((GodotObject)aura.Node).GetInstanceId()] = aura;
			ulong id = ((GodotObject)aura.Node).GetInstanceId();
			Tween val3 = ((Node)aura.Node).CreateTween();
			val3.SetLoops(0);
			val3.TweenMethod(Callable.From<float>((Action<float>)delegate(float t)
			{
				Drive(id, t);
			}), (Variant)(0f), (Variant)(3600f), 3600.0);
			return aura;
		}

		private static ShaderMaterial Layer(Shader shader, bool front, float opacity, float phase)
		{
			ShaderMaterial val = new ShaderMaterial();
			val.Shader = shader;
			val.SetShaderParameter((StringName)("opacity"), (Variant)(opacity));
			val.SetShaderParameter((StringName)("flow_speed"), (Variant)(1f));
			val.SetShaderParameter((StringName)("front_layer"), (Variant)(front ? 1f : 0f));
			val.SetShaderParameter((StringName)("phase_offset"), (Variant)(phase));
			val.SetShaderParameter((StringName)("intensity"), (Variant)(0f));
			return val;
		}

		private static Sprite2D MaskSprite(string name, int z, Texture2D mask, ShaderMaterial material)
		{
			Sprite2D val = new Sprite2D();
			((Node)val).Name = (StringName)(name);
			((CanvasItem)val).ZIndex = z;
			val.Texture = mask;
			((Node2D)val).Scale = MaskScale;
			((CanvasItem)val).Material = (Material)(object)material;
			return val;
		}

		private static void MakeBolts(Aura a)
		{
			CanvasItemMaterial val = new CanvasItemMaterial();
			val.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
			a.Bolts = new Bolt[3];
			for (int i = 0; i < 3; i++)
			{
				Bolt bolt = new Bolt();
				string text = "Ss2Lightning" + (i + 1);
				bolt.Glow = BoltLine(text + "MainGlow", 10f, val);
				bolt.Core = BoltLine(text + "MainCore", 2.4f, val);
				bolt.BranchGlow = BoltLine(text + "BranchGlow", 7.2000003f, val);
				bolt.BranchCore = BoltLine(text + "BranchCore", 1.7280002f, val);
				((Node)a.Node).AddChild((Node)(object)bolt.Glow, false, (Node.InternalMode)0);
				((Node)a.Node).AddChild((Node)(object)bolt.Core, false, (Node.InternalMode)0);
				((Node)a.Node).AddChild((Node)(object)bolt.BranchGlow, false, (Node.InternalMode)0);
				((Node)a.Node).AddChild((Node)(object)bolt.BranchCore, false, (Node.InternalMode)0);
				a.Bolts[i] = bolt;
			}
		}

		private static Line2D BoltLine(string name, float width, CanvasItemMaterial add)
		{
			Line2D val = new Line2D();
			((Node)val).Name = (StringName)(name);
			((CanvasItem)val).ZIndex = 2;
			val.Width = width;
			val.JointMode = (Line2D.LineJointMode)2;
			val.BeginCapMode = (Line2D.LineCapMode)2;
			val.EndCapMode = (Line2D.LineCapMode)2;
			val.Antialiased = true;
			((CanvasItem)val).Visible = false;
			((CanvasItem)val).Material = (Material)(object)add;
			return val;
		}

		public static void Flare(Aura a, bool transform, VegetaAuraForm target, bool waitForForm)
		{
			a.BurstFrom = a.Level;
			a.Bursting = true;
			a.Fading = false;
			a.FadeClock = 0f;
			a.Clock = 0f;
			a.Length = (waitForForm ? 2.4f : (transform ? 1.48f : 1.16f));
			a.BlendClock = 0.46f;
			a.BoltClock = 0.82f;
			a.NextBolt = 0f;
			a.Recheck = false;
			VegetaAuraForm vegetaAuraForm = CurrentForm(a.Who);
			a.From = LookFor(vegetaAuraForm, a.Who);
			a.To = a.From;
			a.ToForm = (int)vegetaAuraForm;
			if (!waitForForm && target != vegetaAuraForm)
			{
				BlendTo(a, target);
			}
			((CanvasItem)a.Node).Visible = true;
			ApplyColours(a);
			ApplyLevel(a);
		}

		private static void Keep(Aura a, VegetaAuraForm form)
		{
			a.From = LookFor(form, a.Who);
			a.To = a.From;
			a.ToForm = (int)form;
			a.BlendClock = 0.46f;
			a.BoltClock = 0.82f;
			a.NextBolt = 0f;
			a.Bursting = false;
			a.Fading = false;
			a.Level = RestLevel(a);
			((CanvasItem)a.Node).Visible = true;
			ApplyColours(a);
			ApplyLevel(a);
		}

		private static void BlendTo(Aura a, VegetaAuraForm form)
		{
			if (form != (VegetaAuraForm)a.ToForm)
			{
				a.From = Blended(a);
				a.To = LookFor(form, a.Who);
				a.ToForm = (int)form;
				a.BlendClock = 0f;
				if (a.To.Lightning)
				{
					a.BoltClock = 0.82f;
					a.NextBolt = 0f;
				}
			}
		}

		private static void FadeAway(Aura a)
		{
			if (!a.Fading)
			{
				a.Fading = true;
				a.FadeClock = 0f;
				a.FadeFrom = a.Level;
			}
		}

		private static void Drive(ulong id, float t)
		{
			object value;
			if (!Live.TryGetValue(id, out value))
			{
				return;
			}
			Aura aura = (Aura)value;
			float step = ((t >= aura.DriverLast) ? (t - aura.DriverLast) : t);
			aura.DriverLast = t;
			try
			{
				Frame(aura, step);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] aura frame failed: " + ex.Message);
				Remove(aura);
			}
		}

		private static void Frame(Aura a, float step)
		{
			if (!Usable(a.Model, a.Who))
			{
				Remove(a);
				return;
			}
			if (a.Recheck)
			{
				a.Recheck = false;
				VegetaAuraForm form = CurrentForm(a.Who);
				BlendTo(a, form);
				if (!a.Bursting)
				{
					if (Lasts(form))
					{
						a.Fading = false;
						a.FadeClock = 0f;
					}
					else
					{
						FadeAway(a);
					}
				}
			}
			step = Math.Max(step, 0f);
			a.Clock += step;
			a.BlendClock += step;
			a.BoltClock += step;
			if (a.Fading)
			{
				a.FadeClock += step;
			}
			if (a.Bursting && a.Clock >= a.Length)
			{
				a.Bursting = false;
				a.Clock = 0f;
				VegetaAuraForm form2 = CurrentForm(a.Who);
				BlendTo(a, form2);
				if (!Lasts(form2))
				{
					Remove(a);
					return;
				}
				a.Fading = false;
				a.FadeClock = 0f;
				a.Level = RestLevel(a);
			}
			if (a.Fading && a.FadeClock >= 0.3f)
			{
				Remove(a);
				return;
			}
			Follow(a);
			ApplyColours(a);
			ApplyLevel(a);
			Lightning(a);
		}

		private static void Follow(Aura a)
		{
			float num = Math.Abs(((Node2D)a.Model).Scale.X) / 0.176f;
			if (float.IsNaN(num) || float.IsInfinity(num) || num <= 0.01f)
			{
				num = 1f;
			}
			a.Node.Position = ((Node2D)a.Model).Position + Nudge * num;
			a.Node.Scale = Vector2.One * num;
			a.Node.Rotation = ((Node2D)a.Model).Rotation;
			((CanvasItem)a.Node).ZIndex = ((CanvasItem)a.Model).ZIndex;
			((CanvasItem)a.Node).Visible = ((CanvasItem)a.Model).Visible && !a.Who.IsDead;
		}

		public static float Smooth(float x)
		{
			return x * x * (3f - 2f * x);
		}

		public static float Unit(float x)
		{
			return Math.Max(0f, Math.Min(1f, x));
		}

		public static float BlendAmount(Aura a)
		{
			return Smooth(Unit(a.BlendClock / 0.46f));
		}

		public static Look Blended(Aura a)
		{
			float num = BlendAmount(a);
			Look look = new Look();
			look.Main = a.From.Main.Lerp(a.To.Main, num);
			look.Edge = a.From.Edge.Lerp(a.To.Edge, num);
			look.Bolt = a.From.Bolt.Lerp(a.To.Bolt, num);
			look.Lightning = a.To.Lightning;
			return look;
		}

		private static void ApplyColours(Aura a)
		{
			Look look = Blended(a);
			a.Back.SetShaderParameter((StringName)("primary_color"), (Variant)(look.Main));
			a.Back.SetShaderParameter((StringName)("secondary_color"), (Variant)(look.Edge));
			a.Front.SetShaderParameter((StringName)("primary_color"), (Variant)(look.Main));
			a.Front.SetShaderParameter((StringName)("secondary_color"), (Variant)(look.Edge));
		}

		private static void ApplyLevel(Aura a)
		{
			float num = 0f;
			float num2;
			if (!a.Bursting)
			{
				num2 = ((!a.Fading) ? RestLevel(a) : Mathf.Lerp(a.FadeFrom, 0f, Smooth(Unit(a.FadeClock / 0.3f))));
			}
			else
			{
				float num3 = Smooth(Unit(a.Clock / 0.14f));
				float num4 = a.Length - a.Clock;
				float num5 = Smooth(Unit(num4 / 0.3f));
				num = Math.Min(num3, num5);
				float num6 = (Lasts(CurrentForm(a.Who)) ? RestLevel(a) : 0f);
				num2 = ((a.Clock < 0.14f) ? Mathf.Lerp(a.BurstFrom, 1f, num3) : ((!(num4 < 0.3f)) ? 1f : Mathf.Lerp(num6, 1f, num5)));
			}
			a.Level = num2;
			a.Activity = num;
			a.Back.SetShaderParameter((StringName)("intensity"), (Variant)(num2));
			a.Front.SetShaderParameter((StringName)("intensity"), (Variant)(num2));
			float num7 = Mathf.Lerp(0.65f, 1f, num);
			VegetaFinalExplosionVfx.AuraFlow(a.Back, (StringName)("flow_speed"), (Variant)(num7));
			VegetaFinalExplosionVfx.AuraFlow(a.Front, (StringName)("flow_speed"), (Variant)(num7));
		}

		public static float Noise(float v)
		{
			return MathF.Abs(MathF.Sin(v * 12.9898f) * 43758.547f) % 1f;
		}

		public static void ShowBolt(Bolt b, bool on)
		{
			((CanvasItem)b.Glow).Visible = on;
			((CanvasItem)b.Core).Visible = on;
			((CanvasItem)b.BranchGlow).Visible = on;
			((CanvasItem)b.BranchCore).Visible = on;
		}

		public static void HideBolts(Aura a)
		{
			for (int i = 0; i < a.Bolts.Length; i++)
			{
				ShowBolt(a.Bolts[i], false);
			}
		}

		private static void Lightning(Aura a)
		{
			VegetaLookCraft.Lightning(a);
		}

		public static void NewFlash(Aura a)
		{
			a.BoltClock = 0f;
			a.BoltRound++;
			float num = a.BoltRound;
			a.BoltLife = Mathf.Lerp(0.085f, 0.15f, Noise(num * 3.17f));
			a.NextBolt = Mathf.Lerp(a.Bursting ? 0.12f : 0.38f, a.Bursting ? 0.28f : 0.82f, Noise(num * 7.31f));
			float num2 = Noise(num * 5.23f);
			a.BoltsLit = (a.Bursting ? (2 + ((num2 < 0.44f) ? 1 : 0)) : (1 + ((num2 < 0.22f) ? 1 : 0)));
			for (int i = 0; i < a.Bolts.Length; i++)
			{
				if (i >= a.BoltsLit)
				{
					ShowBolt(a.Bolts[i], false);
				}
				else
				{
					Shape(a.Bolts[i], i, a.BoltRound);
				}
			}
		}

		private static void Shape(Bolt b, int index, int round)
		{
			VegetaLookCraft.Shape(b, index, round);
		}

		static VegetaAura()
		{
			Nudge = new Vector2(6f, 4f);
			MaskScale = new Vector2(1.0946746f, 0.85910654f);
			BoltBlue = new Color("5edcff");
			Live = new Dictionary<ulong, object>();
		}
	}
}
