using System;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches
{
	public static class VegetaPodIntro
	{
		public sealed class Session
		{

			private static readonly Color Green;

			private static readonly Color White;

			private static readonly StringName ThresholdName;

			public readonly TaskCompletionSource<bool> Done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

			private bool _finished;

			private bool _skipping;

			private float _t;

			public float Clock { get { return _t; } }

			public bool Skipping { get { return _skipping; } }

			public bool Finished { get { return _finished; } }

			private float _skipA;

			private ulong _startMs;

			private float _w = 1920f;

			private float _h = 1080f;

			private Vector2 _shift;

			private CanvasLayer _layer;

			private Control _root;

			private Control _space;

			private Node2D _stars;

			private Node2D _trail;

			private Node2D _fur;

			private Sprite2D _glowG;

			private Sprite2D _glowW;

			private Sprite2D _pod;

			private ColorRect _wipe;

			private ColorRect _black;

			private ShaderMaterial _wipeMat;

			private Tween _tween;

			private Tween _skipTween;

			private Vector2[] _sPos;

			private float[] _sR;

			private float[] _sB;

			private float[] _sSpd;

			private float[] _sPh;

			private float[] _sHz;

			private Color[] _sCol;

			private float[] _fAng;

			private float[] _fLen;

			private float[] _fW;

			private float[] _fA;

			private float[] _fHz;

			private float[] _fPh;

			private float[] _eS;

			private float[] _eSide;

			private float[] _eLen;

			private float[] _eW;

			private float[] _eA;

			private float[] _eHz;

			private float[] _ePh;

			private bool[] _eWhite;

			public void Build(Node parent)
			{
				Texture2D val = ResourceLoader.Load<Texture2D>("res://Vegeta/Images/Transitions/pod_cutout.png", "", (ResourceLoader.CacheMode)1);
				if (val == null)
				{
					throw new Exception("missing res://Vegeta/Images/Transitions/pod_cutout.png");
				}
				Texture2D val2 = ResourceLoader.Load<Texture2D>("res://Vegeta/Images/Transitions/pod_space_bg.png", "", (ResourceLoader.CacheMode)1);
				ShaderMaterial val3 = ResourceLoader.Load<ShaderMaterial>("res://Vegeta/Materials/Transitions/vegeta_transition_mat.tres", "", (ResourceLoader.CacheMode)1);
				if (val3 == null || val3.Shader == null)
				{
					throw new Exception("missing res://Vegeta/Materials/Transitions/vegeta_transition_mat.tres");
				}
				_wipeMat = new ShaderMaterial();
				_wipeMat.Shader = val3.Shader;
				CopyParam(val3, "transitionTex");
				CopyParam(val3, "edgeWidth");
				CopyParam(val3, "baseColor");
				CopyParam(val3, "edgeColor");
				CopyParam(val3, "coreColor");
				_wipeMat.SetShaderParameter(ThresholdName, (Variant)(1f));
				_layer = new CanvasLayer();
				((Node)_layer).Name = (StringName)("VegetaPodIntro");
				_layer.Layer = 100;
				((Node)_layer).ProcessMode = (Node.ProcessModeEnum)3;
				_root = new Control();
				((Node)_root).Name = (StringName)("Root");
				_root.MouseFilter = (Control.MouseFilterEnum)0;
				_root.FocusMode = (Control.FocusModeEnum)2;
				((Node)_layer).AddChild((Node)(object)_root, false, (Node.InternalMode)0);
				parent.AddChild((Node)(object)_layer, false, (Node.InternalMode)0);
				_root.SetAnchorsAndOffsetsPreset((Control.LayoutPreset)15, (Control.LayoutPresetMode)0, 0);
				Rect2 viewportRect = ((CanvasItem)_root).GetViewportRect();
				Vector2 size = viewportRect.Size;
				if (size.X > 16f && size.Y > 16f)
				{
					_w = size.X;
					_h = size.Y;
				}
				_shift = new Vector2(_w - 1920f, (_h - 1080f) * 0.5f);
				if (val2 != null)
				{
					TextureRect val4 = new TextureRect();
					val4.Texture = val2;
					val4.ExpandMode = (TextureRect.ExpandModeEnum)1;
					val4.StretchMode = (TextureRect.StretchModeEnum)0;
					((CanvasItem)val4).TextureFilter = (CanvasItem.TextureFilterEnum)2;
					_space = (Control)(object)val4;
				}
				else
				{
					ColorRect val5 = new ColorRect();
					val5.Color = new Color(0.019f, 0.027f, 0.062f, 1f);
					_space = (Control)(object)val5;
				}
				((Node)_space).Name = (StringName)("Space");
				_space.MouseFilter = (Control.MouseFilterEnum)2;
				_space.Position = new Vector2(-320f, -60f);
				_space.Size = new Vector2(_w + 640f, _h + 120f);
				((Node)_root).AddChild((Node)(object)_space, false, (Node.InternalMode)0);
				MakeRandom();
				_stars = new Node2D();
				((Node)_stars).Name = (StringName)("Stars");
				((CanvasItem)_stars).Draw += DrawStars;
				((Node)_root).AddChild((Node)(object)_stars, false, (Node.InternalMode)0);
				CanvasItemMaterial val6 = new CanvasItemMaterial();
				val6.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
				_trail = new Node2D();
				((Node)_trail).Name = (StringName)("Trail");
				((CanvasItem)_trail).Material = (Material)(object)val6;
				((CanvasItem)_trail).Draw += DrawTrail;
				((Node)_root).AddChild((Node)(object)_trail, false, (Node.InternalMode)0);
				ImageTexture texture = Soft();
				_glowG = new Sprite2D();
				((Node)_glowG).Name = (StringName)("GlowGreen");
				_glowG.Texture = (Texture2D)(object)texture;
				((CanvasItem)_glowG).Material = (Material)(object)val6;
				((CanvasItem)_glowG).Modulate = new Color(Green.R, Green.G, Green.B, 0.65f);
				((Node2D)_glowG).Scale = Vector2.One * 3.9847498f;
				((Node)_root).AddChild((Node)(object)_glowG, false, (Node.InternalMode)0);
				_glowW = new Sprite2D();
				((Node)_glowW).Name = (StringName)("GlowWhite");
				_glowW.Texture = (Texture2D)(object)texture;
				((CanvasItem)_glowW).Material = (Material)(object)val6;
				((CanvasItem)_glowW).Modulate = new Color(White.R, White.G, White.B, 1f);
				((Node2D)_glowW).Scale = Vector2.One * 3.320625f;
				((Node)_root).AddChild((Node)(object)_glowW, false, (Node.InternalMode)0);
				_fur = new Node2D();
				((Node)_fur).Name = (StringName)("Fur");
				((CanvasItem)_fur).Material = (Material)(object)val6;
				((CanvasItem)_fur).Draw += DrawFur;
				((Node)_root).AddChild((Node)(object)_fur, false, (Node.InternalMode)0);
				_pod = new Sprite2D();
				((Node)_pod).Name = (StringName)("Pod");
				_pod.Texture = val;
				((CanvasItem)_pod).TextureFilter = (CanvasItem.TextureFilterEnum)2;
				_pod.Offset = new Vector2((float)val.GetWidth() / 2f - 123.98f, (float)val.GetHeight() / 2f - 123.75f);
				((Node)_root).AddChild((Node)(object)_pod, false, (Node.InternalMode)0);
				_wipe = new ColorRect();
				((Node)_wipe).Name = (StringName)("Wipe");
				((Control)_wipe).MouseFilter = (Control.MouseFilterEnum)2;
				_wipe.Color = new Color(0f, 0f, 0f, 1f);
				((CanvasItem)_wipe).Material = (Material)(object)_wipeMat;
				((Control)_wipe).Position = new Vector2(-320f, -60f);
				((Control)_wipe).Size = new Vector2(_w + 640f, _h + 120f);
				((Node)_root).AddChild((Node)(object)_wipe, false, (Node.InternalMode)0);
				_black = new ColorRect();
				((Node)_black).Name = (StringName)("Black");
				((Control)_black).MouseFilter = (Control.MouseFilterEnum)2;
				_black.Color = new Color(0f, 0f, 0f, 1f);
				((CanvasItem)_black).Modulate = new Color(1f, 1f, 1f, 0f);
				((Control)_black).Position = new Vector2(-40f, -40f);
				((Control)_black).Size = new Vector2(_w + 80f, _h + 80f);
				((Node)_root).AddChild((Node)(object)_black, false, (Node.InternalMode)0);
				_root.GuiInput += new Control.GuiInputEventHandler(OnGuiInput);
				((Node)_layer).TreeExiting += Finish;
				Apply(0f);
				_root.GrabFocus();
				_tween = ((Node)_layer).CreateTween();
				_tween.TweenMethod(Callable.From<float>((Action<float>)Apply), (Variant)(0f), (Variant)(3.5f), 3.5);
				_tween.Finished += Finish;
				parent.GetTree().CreateTimer(8.0, true, false, true).Timeout += OnWatchdog;
				_startMs = Time.GetTicksMsec();
				GD.Print("[Vegeta] pod intro: playing (" + _w + "x" + _h + ")");
			}

			private void CopyParam(ShaderMaterial src, string name)
			{
				_wipeMat.SetShaderParameter((StringName)(name), src.GetShaderParameter((StringName)(name)));
			}

			private void MakeRandom()
			{
				RandomNumberGenerator val = new RandomNumberGenerator();
				val.Seed = 7797uL;
				int num = 360;
				_sPos = (Vector2[])(object)new Vector2[num];
				_sR = new float[num];
				_sB = new float[num];
				_sSpd = new float[num];
				_sPh = new float[num];
				_sHz = new float[num];
				_sCol = (Color[])(object)new Color[num];
				int num2 = 0;
				Color val2 = default(Color);
				for (int i = 0; i < 3; i++)
				{
					int num3;
					float num4;
					float num5;
					float num6;
					float num7;
					float num8;
					switch (i)
					{
					case 0:
						num3 = 220;
						num4 = 0.6f;
						num5 = 1f;
						num6 = 0.22f;
						num7 = 0.55f;
						num8 = 6f;
						break;
					case 1:
						num3 = 110;
						num4 = 0.9f;
						num5 = 1.4f;
						num6 = 0.45f;
						num7 = 0.85f;
						num8 = 14f;
						break;
					default:
						num3 = 30;
						num4 = 1.3f;
						num5 = 2.1f;
						num6 = 0.7f;
						num7 = 1f;
						num8 = 28f;
						break;
					}
					int num9 = 0;
					while (num9 < num3)
					{
						float num10 = val.Randf();
						val2 = new Color(1f, 1f, 1f, 1f);
						if (num10 < 0.18f)
						{
							val2 = new Color(0.75f, 0.85f, 1f, 1f);
						}
						else if (num10 < 0.28f)
						{
							val2 = new Color(1f, 0.92f, 0.78f, 1f);
						}
						float num11 = val.Randf() * _w;
						float num12 = val.Randf() * _h;
						_sPos[num2] = new Vector2(num11, num12);
						_sR[num2] = val.RandfRange(num4, num5) * 2f;
						_sB[num2] = val.RandfRange(num6, num7);
						_sCol[num2] = val2;
						_sSpd[num2] = num8 * 2f;
						_sPh[num2] = val.Randf() * ((float)Math.PI * 2f);
						_sHz[num2] = val.RandfRange(0.4f, 1.6f);
						num9++;
						num2++;
					}
				}
				_fAng = new float[48];
				_fLen = new float[48];
				_fW = new float[48];
				_fA = new float[48];
				_fHz = new float[48];
				_fPh = new float[48];
				for (int j = 0; j < 48; j++)
				{
					_fAng[j] = val.RandfRange(-150f, 150f);
					_fLen[j] = val.RandfRange(0.6f, 1.9f);
					_fW[j] = val.RandfRange(3f, 7f) * 2f;
					_fA[j] = val.RandfRange(0.55f, 0.85f);
					_fHz[j] = val.RandfRange(5f, 9f);
					_fPh[j] = val.Randf() * ((float)Math.PI * 2f);
				}
				_eS = new float[104];
				_eSide = new float[104];
				_eLen = new float[104];
				_eW = new float[104];
				_eA = new float[104];
				_eHz = new float[104];
				_ePh = new float[104];
				_eWhite = new bool[104];
				for (int k = 0; k < 104; k++)
				{
					_eS[k] = val.RandfRange(0.02f, 0.85f);
					_eSide[k] = ((k % 2 == 0) ? (-1f) : 1f);
					_eLen[k] = val.RandfRange(0.6f, 1.6f);
					_eW[k] = val.RandfRange(2.5f, 6f) * 2f;
					_eA[k] = val.RandfRange(0.55f, 0.8f);
					_eHz[k] = val.RandfRange(4f, 8f);
					_ePh[k] = val.Randf() * ((float)Math.PI * 2f);
					_eWhite[k] = k >= 84;
				}
			}

			private Vector2 PathAt(float tau)
			{
				return new Vector2(2160f + -760f * tau, 940f + -116f * tau + -36f * tau * tau) + _shift;
			}

			private static Vector2 Heading(float tau)
			{
				Vector2 val = new Vector2(-760f, -116f + -72f * tau);
				return val.Normalized();
			}

			private static float TrailHw(float s)
			{
				return 176.08801f * Mathf.Pow(1f - s, 0.8f);
			}

			private static Vector2 TrailNrm(float tau, float s)
			{
				Vector2 val = Heading(tau - s * 1f);
				return new Vector2(-val.Y, val.X);
			}

			private void Apply(float t)
			{
				if (_finished)
				{
					return;
				}
				try
				{
					_t = t;
					float num = t + 1.2f;
					float num2;
					if (!(t < 0.8f))
					{
						num2 = ((!(t < 2.7f)) ? Mathf.Min(1f, (t - 2.7f) / 0.8f) : 0f);
					}
					else
					{
						float num3 = t / 0.8f;
						num2 = 1f - num3 * num3 * num3;
					}
					_wipeMat.SetShaderParameter(ThresholdName, (Variant)(num2));
					float num4 = 0f;
					if (t >= 2.7f)
					{
						float num5 = Mathf.Min(1f, (t - 2.7f) / 0.8f);
						num4 = num5 * num5;
					}
					((CanvasItem)_black).Modulate = new Color(1f, 1f, 1f, Mathf.Max(num4, _skipA));
					float num6 = num - 0.75f;
					Vector2 val = Heading(num6);
					Vector2 val2 = default(Vector2);
					val2 = new Vector2(-val.Y, val.X);
					Vector2 val3 = PathAt(num6) + val2 * (6f * Mathf.Sin(10.053097f * num));
					((Node2D)_pod).Position = val3;
					((Node2D)_pod).Rotation = Mathf.DegToRad(3.5f * Mathf.Sin(7.539823f * num + 0.7f) + -4f * num6 / 3f);
					float num7 = 1f + 0.05f * Mathf.Sin((float)Math.PI * 16f * num);
					Vector2 val4 = -val * 14.5728f;
					((Node2D)_glowG).Position = val3 + val4;
					((Node2D)_glowW).Position = val3 + val4;
					((CanvasItem)_glowG).Modulate = new Color(Green.R, Green.G, Green.B, 0.65f * num7);
					((CanvasItem)_glowW).Modulate = new Color(White.R, White.G, White.B, Mathf.Min(1f, num7));
					_space.Position = new Vector2(-320f + 5.928f * num, -60f + 0.90599996f * num);
					((CanvasItem)_stars).QueueRedraw();
					((CanvasItem)_trail).QueueRedraw();
					((CanvasItem)_fur).QueueRedraw();
					if (!_root.HasFocus())
					{
						_root.GrabFocus();
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] pod intro stopped: " + ex.Message);
					Finish();
				}
			}

			private void DrawStars()
			{
				if (_finished)
				{
					return;
				}
				float num = _t + 1.2f;
				Color val3 = default(Color);
				for (int i = 0; i < _sPos.Length; i++)
				{
					Vector2 val = _sPos[i] + new Vector2(0.988f, 0.151f) * (_sSpd[i] * num);
					val = new Vector2(Mathf.PosMod(val.X, _w + 16f) - 8f, Mathf.PosMod(val.Y, _h + 16f) - 8f);
					float num2 = _sB[i] * (0.85f + 0.15f * Mathf.Sin((float)Math.PI * 2f * _sHz[i] * num + _sPh[i]));
					Color val2 = _sCol[i];
					((CanvasItem)_stars).DrawCircle(val, _sR[i], new Color(val2.R, val2.G, val2.B, num2), true, -1f, true);
					if (_sR[i] > 3.6f && _sB[i] > 0.85f)
					{
						val3 = new Color(val2.R, val2.G, val2.B, num2 * 0.35f);
						((CanvasItem)_stars).DrawLine(val - new Vector2(10f, 0f), val + new Vector2(10f, 0f), val3, 2f, true);
						((CanvasItem)_stars).DrawLine(val - new Vector2(0f, 10f), val + new Vector2(0f, 10f), val3, 2f, true);
					}
				}
			}

			private static float Offs(int k)
			{
				switch (k)
				{
				case 0:
					return -1f;
				case 1:
					return -0.65f;
				case 2:
					return 0f;
				case 3:
					return 0.65f;
				default:
					return 1f;
				}
			}

			private static Color TrailCol(float s, int k)
			{
				float num = Mathf.Pow(1f - s, 0.8f);
				switch (k)
				{
				case 0:
				case 4:
					return new Color(Green.R, Green.G, Green.B, 0f);
				case 2:
				{
					Color white2 = White;
					Color val2 = white2.Lerp(Green, Mathf.Pow(s, 1.3f));
					return new Color(val2.R, val2.G, val2.B, num);
				}
				default:
				{
					Color white = White;
					Color val = white.Lerp(Green, 0.45f + 0.55f * s);
					return new Color(val.R, val.G, val.B, num * 0.85f);
				}
				}
			}

			private void DrawTrail()
			{
				if (_finished)
				{
					return;
				}
				float num = _t + 1.2f;
				float num2 = num - 0.75f;
				for (int i = 0; i < 40; i++)
				{
					float num3 = (float)i / 40f;
					float num4 = (float)(i + 1) / 40f;
					Vector2 val = PathAt(num2 - num3 * 1f);
					Vector2 val2 = PathAt(num2 - num4 * 1f);
					Vector2 val3 = TrailNrm(num2, num3);
					Vector2 val4 = TrailNrm(num2, num4);
					float num5 = TrailHw(num3) * (1f + 0.06f * Mathf.Sin((float)Math.PI * 14f * num + num3 * 19f));
					float num6 = TrailHw(num4) * (1f + 0.06f * Mathf.Sin((float)Math.PI * 14f * num + num4 * 19f));
					for (int j = 0; j < 4; j++)
					{
						Vector2[] array = (Vector2[])(object)new Vector2[4]
						{
							val + val3 * (num5 * Offs(j)),
							val + val3 * (num5 * Offs(j + 1)),
							val2 + val4 * (num6 * Offs(j + 1)),
							val2 + val4 * (num6 * Offs(j))
						};
						Color[] array2 = (Color[])(object)new Color[4]
						{
							TrailCol(num3, j),
							TrailCol(num3, j + 1),
							TrailCol(num4, j + 1),
							TrailCol(num4, j)
						};
						((CanvasItem)_trail).DrawPolygon(array, array2, (Vector2[])null, (Texture2D)null);
					}
				}
			}

			private static void Streak(Node2D node, Vector2 root, Vector2 d, Vector2 back, float length, float width, Color col)
			{
				Vector2 val = default(Vector2);
				val = new Vector2(-d.Y, d.X);
				Vector2[] array = (Vector2[])(object)new Vector2[7];
				Vector2[] array2 = (Vector2[])(object)new Vector2[7];
				Color[] array3 = (Color[])(object)new Color[7];
				for (int i = 0; i <= 6; i++)
				{
					float num = (float)i / 6f;
					Vector2 val2 = root + d * (length * num) + back * (length * 0.25f * num * num);
					float num2 = width * 0.5f * (1f - num) * Mathf.Min(1f, 0.3f + num * 4f);
					array[i] = val2 + val * num2;
					array2[i] = val2 - val * num2;
					array3[i] = new Color(col.R, col.G, col.B, col.A * (1f - num) * Mathf.Min(1f, 0.4f + num * 3f));
				}
				for (int j = 0; j < 6; j++)
				{
					((CanvasItem)node).DrawPolygon((Vector2[])(object)new Vector2[4]
					{
						array[j],
						array[j + 1],
						array2[j + 1],
						array2[j]
					}, (Color[])(object)new Color[4]
					{
						array3[j],
						array3[j + 1],
						array3[j + 1],
						array3[j]
					}, (Vector2[])null, (Texture2D)null);
				}
			}

			private void DrawFur()
			{
				if (!_finished)
				{
					float num = _t + 1.2f;
					float num2 = num - 0.75f;
					Vector2 position = ((Node2D)_pod).Position;
					Vector2 val = -Heading(num2);
					for (int i = 0; i < _fAng.Length; i++)
					{
						Vector2 val2 = val.Rotated(Mathf.DegToRad(_fAng[i]));
						Vector2 root = position + val2 * 115.368004f;
						Vector2 val3 = val2 * 0.9f + val * 0.8f;
						Vector2 d = val3.Normalized();
						float num3 = 0.75f + 0.25f * Mathf.Sin((float)Math.PI * 2f * _fHz[i] * num + _fPh[i]);
						Streak(_fur, root, d, val, 121.44f * _fLen[i] * num3, _fW[i], new Color(Green.R, Green.G, Green.B, _fA[i]));
					}
					for (int j = 0; j < _eS.Length; j++)
					{
						float num4 = _eS[j];
						float num5 = _eSide[j];
						Vector2 val4 = PathAt(num2 - num4 * 1f);
						Vector2 val5 = TrailNrm(num2, num4);
						Vector2 val6 = -Heading(num2 - num4 * 1f);
						bool flag = _eWhite[j];
						Vector2 root2 = val4 + val5 * (num5 * TrailHw(num4) * (flag ? 0.25f : 0.85f));
						Vector2 val7 = val6 + val5 * (num5 * (flag ? 0.1f : 0.28f));
						Vector2 d2 = val7.Normalized();
						float num6 = 0.7f + 0.3f * Mathf.Sin((float)Math.PI * 2f * _eHz[j] * num + _ePh[j]);
						Color col = (flag ? new Color(White.R, White.G, White.B, 0.25f) : new Color(Green.R, Green.G, Green.B, _eA[j] * (1f - num4)));
						Streak(_fur, root2, d2, val6, 121.44f * _eLen[j] * (1f - num4 * 0.6f) * num6, _eW[j], col);
					}
				}
			}

			private void OnGuiInput(InputEvent e)
			{
				if (!_finished && _root != null)
				{
					_root.AcceptEvent();
					bool flag = false;
					InputEventMouseButton val = (InputEventMouseButton)(object)((e is InputEventMouseButton) ? e : null);
					if (val != null && val.Pressed && (long)val.ButtonIndex != 4 && (long)val.ButtonIndex != 5 && (long)val.ButtonIndex != 6 && (long)val.ButtonIndex != 7)
					{
						flag = true;
					}
					InputEventKey val2 = (InputEventKey)(object)((e is InputEventKey) ? e : null);
					if (val2 != null && val2.Pressed && !val2.Echo)
					{
						flag = true;
					}
					InputEventJoypadButton val3 = (InputEventJoypadButton)(object)((e is InputEventJoypadButton) ? e : null);
					if (val3 != null && val3.Pressed)
					{
						flag = true;
					}
					InputEventScreenTouch val4 = (InputEventScreenTouch)(object)((e is InputEventScreenTouch) ? e : null);
					if (val4 != null && val4.Pressed)
					{
						flag = true;
					}
					if (flag)
					{
						Skip();
					}
				}
			}

			private void Skip()
			{
				if (_skipping || _finished)
				{
					return;
				}
				_skipping = true;
				try
				{
					float a = ((CanvasItem)_black).Modulate.A;
					_skipTween = ((Node)_layer).CreateTween();
					_skipTween.TweenMethod(Callable.From<float>((Action<float>)SetSkipBlack), (Variant)(a), (Variant)(1f), 0.25).SetEase((Tween.EaseType)0).SetTrans((Tween.TransitionType)4);
					_skipTween.Finished += Finish;
					GD.Print("[Vegeta] pod intro: skipped at " + _t.ToString("0.00") + " s");
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] pod intro skip: " + ex.Message);
					Finish();
				}
			}

			private void SetSkipBlack(float a)
			{
				if (!_finished)
				{
					_skipA = a;
					((CanvasItem)_black).Modulate = new Color(1f, 1f, 1f, Mathf.Max(((CanvasItem)_black).Modulate.A, a));
				}
			}

			private void OnWatchdog()
			{
				if (!_finished)
				{
					GD.PrintErr("[Vegeta] pod intro: watchdog closed it after " + 8f + " s");
					Finish();
				}
			}

			public void Finish()
			{
				if (_finished)
				{
					return;
				}
				_finished = true;
				try
				{
					if (_tween != null && _tween.IsValid())
					{
						_tween.Kill();
					}
					if (_skipTween != null && _skipTween.IsValid())
					{
						_skipTween.Kill();
					}
					if (_layer != null && GodotObject.IsInstanceValid((GodotObject)(object)_layer) && !((GodotObject)_layer).IsQueuedForDeletion())
					{
						((Node)_layer).QueueFree();
					}
					if (_startMs != 0)
					{
						GD.Print("[Vegeta] pod intro: done after " + ((float)(Time.GetTicksMsec() - _startMs) / 1000f).ToString("0.00") + " s");
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] pod intro cleanup: " + ex.Message);
				}
				Done.TrySetResult(true);
			}

			static Session()
			{
				Green = new Color(0.3f, 1f, 0.7f, 1f);
				White = new Color(1f, 0.93f, 0.96f, 1f);
				ThresholdName = new StringName("threshold");
			}
		}

		private static bool s_armed;

		private static ulong s_armedAtMs;

		private static ImageTexture s_soft;

		public static void Arm()
		{
			s_armed = true;
			s_armedAtMs = Time.GetTicksMsec();
		}

		public static Task Wrap(Task original, NTransition transition, string transitionPath)
		{
			if (!s_armed)
			{
				return original;
			}
			s_armed = false;
			if (original == null || transition == null || transitionPath != "res://Vegeta/Materials/Transitions/vegeta_transition_mat.tres")
			{
				return original;
			}
			if (Time.GetTicksMsec() - s_armedAtMs > 5000)
			{
				return original;
			}
			FastModeType fastMode = SaveManager.Instance.PrefsSave.FastMode;
			if ((int)fastMode == 2 || (int)fastMode == 3)
			{
				GD.Print(string.Concat("[Vegeta] pod intro: not played (game speed ", fastMode, ")"));
				return original;
			}
			return AfterCover(original, transition);
		}

		private static async Task AfterCover(Task original, NTransition transition)
		{
			await original;
			Task play;
			try
			{
				object obj;
				if (!GodotObject.IsInstanceValid((GodotObject)(object)transition))
				{
					obj = null;
				}
				else
				{
					Material material = ((CanvasItem)transition).Material;
					obj = ((material is ShaderMaterial) ? material : null);
				}
				ShaderMaterial val = (ShaderMaterial)obj;
				if (val == null || ((Resource)val).ResourcePath != "res://Vegeta/Materials/Transitions/vegeta_transition_mat.tres" || !((CanvasItem)transition).Visible)
				{
					GD.Print("[Vegeta] pod intro: not played (the wipe did not run)");
					return;
				}
				play = Play((Node)(object)transition);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] pod intro skipped: " + ex.Message);
				play = null;
			}
			if (play != null)
			{
				await play;
			}
		}

		public static Task Play(Node host)
		{
			Session session = new Session();
			try
			{
				Node val = (Node)(object)NGame.Instance;
				if (val == null && host != null)
				{
					val = host.GetParent();
				}
				if (val == null)
				{
					throw new Exception("no NGame");
				}
				session.Build(val);
				VegetaPoseEventAndVfxFixes.PodSfx(session, val);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] pod intro skipped: " + ex.Message);
				session.Finish();
			}
			return session.Done.Task;
		}

		private static ImageTexture Soft()
		{
			if (s_soft != null)
			{
				return s_soft;
			}
			Image val = Image.CreateEmpty(128, 128, false, (Image.Format)5);
			for (int i = 0; i < 128; i++)
			{
				for (int j = 0; j < 128; j++)
				{
					float num = (float)j + 0.5f - 64f;
					float num2 = (float)i + 0.5f - 64f;
					float num3 = Mathf.Sqrt(num * num + num2 * num2) / 64f;
					float num4 = Mathf.Pow(Mathf.Clamp((1f - num3) / 0.55f, 0f, 1f), 1.5f);
					val.SetPixel(j, i, new Color(1f, 1f, 1f, num4));
				}
			}
			s_soft = ImageTexture.CreateFromImage(val);
			return s_soft;
		}
	}
}
