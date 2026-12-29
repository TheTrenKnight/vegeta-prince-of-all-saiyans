using System;
using Godot;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    // The red button on the arm of the scouter's ear piece: it scans the enemies (VegetaRescan).
    internal sealed class VegetaScanPanel
    {
        private const float Hold = 0.62f, Out = 0.30f;
        internal readonly TextureRect Look;                    // the ear piece again, only the button and its light
        private readonly TextureRect _ear;
        private readonly Control _button;
        private readonly ShaderMaterial _mat;
        private readonly Func<bool> _start;
        private float _q = 99f, _over;
        private bool _pointed;
        private Panel _tip;
        private static readonly string[] Names = { "Scan", "Escanear", "Сканировать", "スキャン", "扫描" };
        private static readonly string[] Does =
        {
            "Shows every enemy's power level.", "Muestra el nivel de poder de cada enemigo.", "Показывает уровень силы каждого врага.", "すべての敵の戦闘力を表示する。", "显示所有敌人的战斗力。"
        };

        internal bool Lit { get { return _q < Hold + Out; } }

        internal VegetaScanPanel(Control root, TextureRect ear, float k, Func<bool> pressed, Action hover)
        {
            _ear = ear;
            _start = pressed;
            _mat = new ShaderMaterial { Shader = new Shader { Code = ButtonCode } };
            Look = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(170f, 170f) * k, Material = _mat
            };
            root.AddChild(Look);
            _button = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None, Position = new Vector2(110f, 45f) * k, Size = new Vector2(44f, 78f) * k };
            _button.MouseEntered += () => { _pointed = true; hover(); };
            _button.MouseExited += () => { _pointed = false; };
            _button.GuiInput += input =>
            {
                InputEventMouseButton click = input as InputEventMouseButton;
                if (click == null || click.ButtonIndex != MouseButton.Left || !click.Pressed) { return; }
                _button.AcceptEvent();
                Press();
            };
            root.AddChild(_button);
            _root = root; _under = 176f * k;
        }

        private readonly Control _root;
        private readonly float _under;

        // under the ear piece, clear of its small button; made when it is first pointed at
        private void Tip(bool on)
        {
            if (_tip == null && on)
            {
                Label name = VegetaFormBar.Words(VegetaFormBar.Own(Names), 20, HorizontalAlignment.Left), does = VegetaFormBar.Words(VegetaFormBar.Own(Does), 17, HorizontalAlignment.Left);
                name.AddThemeColorOverride("font_color", new Color(0.910f, 0.722f, 0.290f));
                name.Position = new Vector2(12f, 7f); does.Position = new Vector2(12f, 33f);
                StyleBoxFlat box = new StyleBoxFlat { BgColor = new Color(0.071f, 0.114f, 0.145f, 0.96f), BorderColor = new Color(0.42f, 0.55f, 0.62f) };
                box.SetBorderWidthAll(2); box.SetCornerRadiusAll(5);
                _tip = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(0f, _under), Visible = false };
                _tip.AddThemeStyleboxOverride("panel", box);
                _tip.AddChild(name); _tip.AddChild(does);
                _root.AddChild(_tip);
                _tip.Size = new Vector2(Math.Max(name.GetMinimumSize().X, does.GetMinimumSize().X) + 24f, does.Position.Y + does.GetMinimumSize().Y + 8f);
            }
            if (_tip != null) { _tip.Visible = on; _tip.Modulate = new Color(1f, 1f, 1f, _over); }
        }

        // the mouse, or the right stick held up (VegetaFormBar.Stick)
        internal void Press()
        {
            try { if (_start()) { _q = 0f; } }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaScanPanel.Press"); }
        }

        private static float S(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }

        internal void Step(float dt, bool there, float solid, bool words)
        {
            _button.MouseFilter = there ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
            if (!there) { _pointed = false; }
            _over = Mathf.MoveToward(_over, _pointed ? 1f : 0f, dt * 8f);
            if (Lit) { _q += dt; }
            Tip(_over > 0f && !Lit && words);      // not under the open list
            Look.Modulate = new Color(1f, 1f, 1f, 1f / Mathf.Max(0.05f, solid));      // the whole scouter is see-through by <solid>, its light is not
            Look.Texture = _ear.Texture;
            bool now = Lit || _over > 0f;
            Look.Visible = now || _was;            // at rest it is the scouter's own picture
            if (!now && !_was) { return; }
            _was = now;
            _mat.SetShaderParameter("push", S(-0.02f, 0.06f, _q) * (1f - S(0.14f, 0.30f, _q)));
            _mat.SetShaderParameter("over", _over);
            _mat.SetShaderParameter("lit", S(0f, 0.05f, _q) * (1f - S(Hold, Hold + Out, _q)) * (0.8f + 0.2f * Mathf.Exp(-_q / 0.12f)));
        }

        private bool _was;

        // in the pixels of the ear picture (340 x 340); the button is a leaning four-sided plate, the same on every picture of the scouter
        internal const string ButtonCode = @"shader_type canvas_item;
uniform float push = 0.0; uniform float over = 0.0; uniform float lit = 0.0;
const vec2 RIM[4] = { vec2(230.5, 116.5), vec2(285.5, 108.5), vec2(285.5, 221.5), vec2(230.5, 213.5) };
const vec2 MID = vec2(258.0, 165.0);
float inside(vec2 p) {
	float d = 1e9; bool within = true;
	for (int i = 0; i < 4; i++) {
		vec2 a = RIM[i], e = RIM[(i + 1) % 4] - a, w = p - a, q = w - e * clamp(dot(w, e) / dot(e, e), 0.0, 1.0);
		d = min(d, dot(q, q)); within = within && e.x * w.y - e.y * w.x >= 0.0;
	}
	return (within ? 1.0 : -1.0) * sqrt(d);
}
void fragment() {
	vec2 p = UV * 340.0;
	float aa = max(0.8, 170.0 * fwidth(UV.x)), deep = inside(p), hole = smoothstep(-aa, aa, deep), light = lit * (1.0 - 0.85 * push);
	vec4 ear = texture(TEXTURE, UV);
	vec3 c = ear.rgb * (1.0 + 0.18 * over);
	vec2 m = (p - MID) / vec2(26.0, 48.0);
	c = mix(c, vec3(1.0, 0.30, 0.26), 0.30 * over);
	c = mix(c, vec3(1.0, 0.16, 0.13), 0.80 * light) + vec3(1.0, 0.86, 0.74) * exp(-dot(m, m)) * 0.42 * light;
	c = clamp(c, 0.0, 1.0) * (1.0 - 0.42 * push) * (1.0 - 0.45 * push * exp(-max(inside(p - vec2(3.0, 9.0)), 0.0) / 9.0));      // held down: darker, in the soft shadow of its frame; it never moves, so no gap
	float far = max(-deep, 0.0) / 9.0, glow = exp(-far * far) * (0.55 * over + 0.95 * light) * (0.25 + 0.75 * smoothstep(3.0, 8.0, -deep));
	vec3 around = 1.0 - (1.0 - ear.rgb) * (1.0 - glow * vec3(0.90, 0.225, 0.18));
	around = mix(around, vec3(1.0, 0.27, 0.22), glow * 0.45);
	float there = max(hole, smoothstep(0.004, 0.03, glow)) * min(1.0, 8.0 * max(over, max(push, lit)));
	COLOR = vec4(mix(around, c, hole), there * ear.a * COLOR.a);
}";
    }
}
