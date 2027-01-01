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
			public Vector3[] Ki;   // deep, main, white-hot (VegetaKiAura)

			public float[] God;   // how much of each god ki aura he wears (VegetaGodKiAura); null: the regular one

			public Color Bolt;

			public bool Lightning;

			public bool Strong;   // Super Saiyan 3: more, longer and thicker bolts than Super Saiyan 2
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

			internal VegetaKiAura.Figure Ki;   // the aura itself, as strong as he has Ki

			public Bolt[] Bolts;

			public Sprite2D FormBolts;   // VegetaFormLightning
			internal readonly VegetaMod.VegetaCode.Presentation.VegetaAuraOver Over = new VegetaMod.VegetaCode.Presentation.VegetaAuraOver();

			public Look From;

			public Look To;

			public int ToForm;
			public bool ToEvolved;   // Blue and Blue Evolved are one form here, with two auras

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

			public bool Rising;

			public bool Fading;

			public float DriverLast;

			public VegetaDestroyerWisps.State Wisps;   // the Destroyer's purple wisps
			public VegetaEgoFx.State Ego;   // Ultra Ego's bolts and glow
		}

		private const string NodeName = "VegetaChargeAuraVfx";

		private static readonly Vector2 Nudge;

		private static readonly Color BoltBlue;

		private static readonly Dictionary<ulong, object> Live;

		// the game resets the fight: the old fight's sprites are let go
		public static void ForgetSprites() { Live.Clear(); VegetaKiAura.Forget(); }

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

		private static Look MakeLook(Vector3[] ki, Color bolt, bool lightning)
		{
			Look look = new Look();
			look.Ki = ki;
			look.Bolt = bolt;
			look.Lightning = lightning;
			return look;
		}

		private static Look GodLook(Vector3[] ki, int kind)
		{
			Look look = MakeLook(ki, Colors.White, false);
			look.God = VegetaGodKiAura.Only(kind);
			return look;
		}

		private static Look LookFor(VegetaAuraForm form, Creature c)
		{
			switch ((int)form)
			{
			case 2:
				return MakeLook(VegetaKiAura.Gold, BoltBlue, false);
			case 1:   // Majin is a Super Saiyan 2
			case 3:
				return MakeLook(VegetaKiAura.Gold, BoltBlue, true);
			case 4:
				Look third = MakeLook(VegetaKiAura.Gold, BoltBlue, true);
				third.Strong = true;
				return third;
			case 5:
				return GodLook(VegetaKiAura.God, 0);
			case 6:
				if (c != null && VegetaMod.VegetaCode.Patches.VegetaAfterFight.LooksEvolved(c))
				{
					return GodLook(VegetaKiAura.Evolved, 2);
				}
				return GodLook(VegetaKiAura.Blue, 1);
			case 7:
				return MakeLook(VegetaKiAura.Fourth, BoltBlue, false);
			case 8:
				return GodLook(VegetaKiAura.Ego, 3);
			case 9:
				return GodLook(VegetaKiAura.Destroyer, 4);
			default:
				return MakeLook(VegetaKiAura.White, Colors.White, false);
			}
		}

		public static void CardDone(Creature c)
		{
			foreach (object live in Live.Values) { Aura aura = live as Aura; if (aura != null && aura.Who == c) { aura.Rising = false; } }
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
				if (aura == null)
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
			VegetaEgoFx.Drop(a);
			VegetaDestroyerWisps.Drop(a);
			if (GodotObject.IsInstanceValid((GodotObject)(object)a.Node))
			{
				Live.Remove(((GodotObject)a.Node).GetInstanceId());
				((Node)a.Node).QueueFree();
			}
		}

		public static Aura Create(Node holder, Sprite2D model, Creature c)
		{
			Aura aura = new Aura();
			aura.Node = new Node2D();
			((Node)aura.Node).Name = (StringName)("VegetaChargeAuraVfx");
			aura.Model = model;
			aura.Who = c;
			aura.From = LookFor(VegetaAuraForm.Base, c);
			aura.To = aura.From;
			holder.AddChild((Node)(object)aura.Node, false, (Node.InternalMode)0);
			aura.Ki = new VegetaKiAura.Figure((Node)(object)aura.Node) { Who = c, Dark = c };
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

		private static void MakeBolts(Aura a)
		{
			CanvasItemMaterial val = new CanvasItemMaterial();
			val.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
			a.Bolts = new Bolt[4];   // Super Saiyan 2 lights up to three, Super Saiyan 3 up to four
			for (int i = 0; i < a.Bolts.Length; i++)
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
			a.Rising = transform && target != VegetaAuraForm.Base;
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
			a.ToEvolved = VegetaMod.VegetaCode.Patches.VegetaAfterFight.LooksEvolved(a.Who);
			if (!waitForForm && target != vegetaAuraForm)
			{
				BlendTo(a, target);
			}
			((CanvasItem)a.Node).Visible = true;
			ApplyLevel(a);
		}

		private static void Keep(Aura a, VegetaAuraForm form)
		{
			a.From = LookFor(form, a.Who);
			a.To = a.From;
			a.ToForm = (int)form;
			a.ToEvolved = VegetaMod.VegetaCode.Patches.VegetaAfterFight.LooksEvolved(a.Who);
			a.BlendClock = 0.46f;
			a.BoltClock = 0.82f;
			a.NextBolt = 0f;
			a.Bursting = false;
			a.Fading = false;
			a.Level = Lasts(form) ? RestLevel(a) : 0f;
			((CanvasItem)a.Node).Visible = true;
			ApplyLevel(a);
		}

		private static void BlendTo(Aura a, VegetaAuraForm form)
		{
			bool evolved = VegetaMod.VegetaCode.Patches.VegetaAfterFight.LooksEvolved(a.Who);
			if (form != (VegetaAuraForm)a.ToForm || (evolved != a.ToEvolved && (int)form == 6))
			{
				a.ToEvolved = evolved;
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
				if (form != VegetaAuraForm.Base || !a.Bursting || !a.Rising) { BlendTo(a, form); }
				if (!a.Bursting)
				{
					if (Lasts(form))
					{
						a.Fading = false;
						a.FadeClock = 0f;
					}
					else if (a.Level > 0f)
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
			if (a.Bursting && a.Rising && a.Clock < 6f && a.Length - a.Clock < 0.3f && CurrentForm(a.Who) == VegetaAuraForm.Base) { a.Length = a.Clock + 0.3f; }
			if (a.Bursting && a.Clock >= a.Length)
			{
				a.Bursting = false;
				a.Clock = 0f;
				VegetaAuraForm form2 = CurrentForm(a.Who);
				BlendTo(a, form2);
				a.Fading = false;
				a.FadeClock = 0f;
				a.Level = Lasts(form2) ? RestLevel(a) : 0f;
				if (a.Level <= 0f)
				{
					VegetaEgoFx.Drop(a);
					VegetaDestroyerWisps.Drop(a);
				}
			}
			if (a.Fading && a.FadeClock >= 0.3f)
			{
				a.Fading = false;   // the form is over; the aura itself stays as long as he has Ki
				a.FadeClock = 0f;
				a.Level = 0f;
				VegetaEgoFx.Drop(a);
				VegetaDestroyerWisps.Drop(a);
			}
			Follow(a);
			a.Over.Frame(a.Node, a.Model, a.Who);
			ApplyLevel(a);
			Wear(a, step);
			Lightning(a);
			if (a.Level > 0f)
			{
				VegetaEgoFx.Frame(a, step);
				VegetaDestroyerWisps.Frame(a, step);
			}
			a.Over.Sweep(a.Node, a.Model);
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
			look.Ki = VegetaKiAura.Mixed(a.From.Ki, a.To.Ki, num);
			look.God = VegetaGodKiAura.Mixed(a.From.God, a.To.God, num);
			look.Bolt = a.From.Bolt.Lerp(a.To.Bolt, num);
			look.Lightning = a.To.Lightning;
			look.Strong = a.To.Strong;
			return look;
		}

		// 1 to 10 Ki: a thin, small aura to a full one; no Ki, no aura.
		private static void Wear(Aura a, float step)
		{
			bool quiet = VegetaGogetaPower.IsFused(a.Who);
			a.Ki.Bare = quiet;
			a.Ki.Mine = !quiet && MegaCrit.Sts2.Core.Context.LocalContext.IsMe(a.Who.Player);
			float seen = Unit(((CanvasItem)a.Model).Modulate.A * ((CanvasItem)a.Model).SelfModulate.A);
			Look now = Blended(a);
			a.Ki.Frame(a.Model, step, quiet ? 0f : VegetaKiAura.KiOf(a.Who), a.Activity, seen, now.Ki, now.God);
		}

		private static void ApplyLevel(Aura a)
		{
			float num = 0f;
			float num2;
			if (!a.Bursting)
			{
				num2 = ((!a.Fading) ? (a.Level > 0f || Lasts(CurrentForm(a.Who)) ? RestLevel(a) : 0f) : Mathf.Lerp(a.FadeFrom, 0f, Smooth(Unit(a.FadeClock / 0.3f))));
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
			VegetaFormLightning.Hide(a);
			HideLines(a);
		}

		public static void HideLines(Aura a)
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
			bool strong = a.To.Strong;
			if (strong)
			{
				a.BoltLife *= 1.3f;
				a.NextBolt *= 0.6f;
				a.BoltsLit++;
			}
			for (int i = 0; i < a.Bolts.Length; i++)
			{
				if (i >= a.BoltsLit)
				{
					ShowBolt(a.Bolts[i], false);
				}
				else
				{
					Thickness(a.Bolts[i], strong ? 1.35f : 1f);
					VegetaLookCraft.Shape(a.Bolts[i], i, a.BoltRound, strong ? 1.35f : 1f);
				}
			}
		}

		private static void Thickness(Bolt b, float size)
		{
			b.Glow.Width = 10f * size;
			b.Core.Width = 2.4f * size;
			b.BranchGlow.Width = 7.2000003f * size;
			b.BranchCore.Width = 1.7280002f * size;
		}

		static VegetaAura()
		{
			Nudge = new Vector2(6f, 4f);
			BoltBlue = new Color("5edcff");
			Live = new Dictionary<ulong, object>();
		}
	}
}
