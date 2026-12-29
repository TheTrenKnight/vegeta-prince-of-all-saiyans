using System;
using Godot;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Presentation
{
    // What goes with his Ki aura.
    // - Stones: 18; pair n needs 2 + 0.86 n Ki. Enough Ki: they lift off and keep rising. Ki spent: the extra ones hang a moment,
    //   drop, hop once and fade on the ground.
    // - A slight wind rises with them.
    // - Ki charge (his charge pose is up): the whirlwind; with an open mouth also the swirling ki in his aura's colours, he trembles
    //   a little and his hair flutters.
    // - The sound: three loops that are mixed by his Ki. Only the player's own aura is heard, so four auras never hum at once; its
    //   volume is set in the Vegeta Mod panel.
    // Lengths in the aura's units (VegetaKiAura), from the outline's bottom middle, y down. Not in the transformation scenes: those
    // have their own look and sound.
    internal sealed class VegetaKiExtras
    {
        private const int Count = 18;

        private struct Stone
        {
            internal int Phase, Turn, Hops;                // 0 waits, 1 rises, 2 falls, 3 lies and fades
            internal float Wait, U, Seed, Life, X0, High, Size, Spin, X, Y, Q, A, R, Hang, V, Vx, Left;
        }

        private readonly Stone[] _st = new Stone[Count];
        private readonly Vector4[] _sa = new Vector4[Count], _sb = new Vector4[Count];
        private readonly Sprite2D _back, _front;
        private readonly ShaderMaterial _b, _f;
        private bool _begun;
        private float _charge = -1f, _gone = 9f;           // seconds into the charge pose (below 0: none), seconds since it ended
        private bool _shout;
        private Sprite2D _shaken;
        private ShaderMaterial _shake;
        private VegetaAuraSound _sound;

        internal VegetaKiExtras(Node parent)
        {
            _b = Paint(); _f = Paint();
            _back = VegetaChargeOrb.Make("KiExtrasBack", _b); _back.ZIndex = 0;
            _front = VegetaChargeOrb.Make("KiExtrasFront", _f); _front.ZIndex = 1;
            _b.SetShaderParameter("side", 0f); _f.SetShaderParameter("side", 1f);
            parent.AddChild(_back, false, Node.InternalMode.Disabled); parent.AddChild(_front, false, Node.InternalMode.Disabled);
        }

        private static float H(float n, float s) { double x = Math.Sin(n * 127.1 + s * 311.7) * 43758.5453; return (float)(x - Math.Floor(x)); }
        private static float S(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }

        // <k>: the Ki his aura shows (it runs after the real one), <burst>: 0..1 while he powers up, <mine>: it is this player's own Vegeta
        internal void Frame(Sprite2D him, VegetaKiAura.Fit f, float unit, float k, float t, float step, float alpha, Vector3[] c, bool mine)
        {
            if (!GodotObject.IsInstanceValid(_back) || !GodotObject.IsInstanceValid(_front)) { return; }
            step = Mathf.Clamp(step, 0f, 0.1f);
            float wide = 148.574f * f.Wide;                // half the outline's width
            Step(step, k, wide);
            float wa = Charge(him, step), sw = _shout ? S(0.35f, 0.65f, wa) : 0f;
            bool seen = alpha > 0.01f && him.Texture != null;
            Shake(seen ? him : null, unit, sw, k, t);
            // his Ki stays after a won fight: without the first test the sound would go on over the loot and the map
            Hum(mine, MegaCrit.Sts2.Core.Combat.CombatManager.Instance != null && MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsInProgress && seen && k > 0.03f && _back.GetParent() is CanvasItem place && place.IsVisibleInTree(), k, step);
            bool any = wa > 0.01f || k > 0.03f;
            for (int i = 0; i < Count && !any; i++) { any = _st[i].Phase > 0; }
            _back.Visible = _front.Visible = seen && any;
            if (!_back.Visible) { return; }
            for (int i = 0; i < Count; i++)
            {
                Stone o = _st[i];
                bool on = o.Phase > 0;
                _sa[i] = on ? new Vector4(o.X, o.Y - o.R * 0.4f + 6f * (i % 2), o.R, o.Q) : new Vector4(0f, 0f, 1f, 0f);
                _sb[i] = new Vector4(o.Seed % 997f, on ? o.A : 0f, i % 2, 0f);
            }
            float reach = wide * 1.15f + 100f;
            Rect2 r = new Rect2(-reach, -470f, 2f * reach, 585f);
            Transform2D at = VegetaKiAura.Place(him.GlobalTransform, unit, f, r);
            foreach (ShaderMaterial m in new[] { _b, _f })
            {
                m.SetShaderParameter("view", new Vector4(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y)); m.SetShaderParameter("fade", alpha); m.SetShaderParameter("t", t);
                m.SetShaderParameter("ki", Mathf.Max(k, 1f)); m.SetShaderParameter("up", Mathf.Min(1f, k)); m.SetShaderParameter("half_w", wide); m.SetShaderParameter("wa", wa); m.SetShaderParameter("sw", sw);
                m.SetShaderParameter("c0", c[0]); m.SetShaderParameter("c1", c[1]); m.SetShaderParameter("c2", c[2]); m.SetShaderParameter("sa", _sa); m.SetShaderParameter("sb", _sb);
            }
            _back.GlobalTransform = at; _front.GlobalTransform = at;
        }

        // ------------------------------------------------------------ the stones
        private void Step(float dt, float k, float wide)
        {
            for (int i = 0; i < Count; i++)
            {
                bool up = k >= 2f + (i >> 1) * 0.86f + 0.02f;
                Stone o = _st[i];
                if (o.Phase == 0)
                {
                    if (!up) { o.Wait = H(i, 12 + o.Turn) * 0.28f; }
                    else { o.Wait -= dt; if (o.Wait <= 0f || !_begun) { Born(ref o, i, k, wide, !_begun); } }
                }
                else if (o.Phase == 1)
                {
                    o.U += dt / o.Life;
                    float u = Mathf.Min(o.U, 1f);
                    o.X = o.X0 + Mathf.Sin(u * 5f + o.Seed) * 3f; o.Y = -o.High * (1f - Mathf.Pow(1f - u, 1.7f)); o.Q = u * o.Spin;
                    o.A = S(0f, 0.05f, u) * (1f - S(0.82f, 1f, u)); o.R = o.Size * (1f - 0.45f * S(0.75f, 1f, u));
                    if (!up)
                    {
                        o.Phase = 2; o.Hang = 0.04f + 0.24f * H(o.Seed, 13f); o.V = -o.High * 1.7f * Mathf.Pow(1f - u, 0.7f) / o.Life;
                        o.Vx = (o.X0 < 0f ? -1f : 1f) * 18f * H(o.Seed, 14f); o.Hops = 0; o.Left = 1f;
                    }
                    else if (o.U >= 1f) { Born(ref o, i, k, wide, false); }
                }
                else if (o.Phase == 2)
                {
                    o.Hang -= dt;
                    if (o.Hang > 0f) { o.V *= Mathf.Exp(-9f * dt); } else { o.V += 1250f * dt; }
                    o.Y += o.V * dt; o.X += o.Vx * dt; o.Q += o.Spin * dt * (o.Hops > 0 ? 1.6f : 0.7f);
                    if (o.Y >= -2f && o.V > 0f)
                    {
                        o.Y = -2f;
                        if (o.Hops < 1 && o.V > 140f) { o.Hops++; o.V *= -0.26f; o.Vx *= 1.6f; } else { o.V = 0f; o.Vx = 0f; o.Phase = 3; }
                    }
                }
                else
                {
                    o.Left -= dt / 0.55f; o.A = Mathf.Min(o.A, Mathf.Max(0f, o.Left));
                    if (o.Left <= 0f) { o.Phase = 0; o.Wait = 0f; }
                }
                _st[i] = o;
            }
            _begun = true;
        }

        private static void Born(ref Stone o, int i, float k, float wide, bool first)
        {
            float s = i + ++o.Turn * 17, big = S(2f, 10f, k);
            o.Seed = s; o.Life = Mathf.Lerp(3.4f, 2.1f, big) * (0.8f + 0.5f * H(i, 1f));
            o.X0 = (H(s, 3f) < 0.5f ? -1f : 1f) * Mathf.Lerp(i % 2 == 1 ? 70f : 20f, wide + 46f, H(s, 4f)); o.High = Mathf.Lerp(50f, 330f, big) * (0.45f + 0.55f * H(s, 5f));
            o.Size = Mathf.Lerp(4f, 7.5f, big) + Mathf.Lerp(2.5f, 10.5f, big) * H(s, 7f); o.Spin = Mathf.Lerp(-5f, 5f, H(s, 9f)); o.U = first ? H(i, 2f) * 0.8f : 0f; o.Phase = 1;
            o.X = o.X0; o.Y = 0f; o.A = 0f; o.R = o.Size; o.Q = 0f;
        }

        // ------------------------------------------------------------ the Ki charge: read off the picture he shows, so it fits every card and form that has the pose
        private float Charge(Sprite2D him, float step)
        {
            string path = him.Texture == null ? "" : him.Texture.ResourcePath ?? "", name = path.Substring(path.LastIndexOf('/') + 1);
            bool pose = name.EndsWith("_charge_pose.png", StringComparison.Ordinal) && !name.Contains("_galick_"), lead = name.Contains("_charge_0_") || name.Contains("_charge_1") || name.Contains("_charge_2_clench");
            bool vegito = name.Contains("_frame_vegito") && (name.Contains("_charge_2") || name.Contains("_charge_3"));
            if (pose || lead || vegito)
            {
                if (_charge < 0f || _gone > 0f) { _charge = _gone > 0.25f ? 0f : _charge; }
                _charge += step; _gone = 0f; _shout = Shouts(name);
            }
            else { _gone += step; }
            return _charge < 0f ? 0f : S(0.02f, 0.16f, _charge) * (1f - S(0f, 0.5f, _gone));
        }

        // the charge pictures with an open mouth: Super Saiyan 3, Super Saiyan 4, Great Ape, the Destroyer; Vegito, Super Saiyan Vegito, Vegito Blue
        private static bool Shouts(string name)
        {
            if (name.Contains("vegito")) { return !name.Contains("vegito_ssj4"); }
            if (name.Contains("gogeta")) { return false; }
            return name.Contains("super_saiyan_3_") || name.Contains("_ssj3_") || name.Contains("super_saiyan_4_") || name.Contains("_ssj4_") || name.Contains("great_ape_") || name.Contains("_ape_")
                || name.Contains("ultra_ego_destroyer_") || name.Contains("_ued_");
        }

        // he trembles and his hair flutters: a look on the picture he shows, only where no other effect has put one
        private void Shake(Sprite2D him, float unit, float much, float k, float t)
        {
            if (much <= 0.01f)
            {
                if (him != null && _shake != null && ReferenceEquals(him.Material, _shake)) { him.Material = null; }   // also when another effect has put it back
                him = null;
            }
            if (_shaken != null && !ReferenceEquals(_shaken, him))
            {
                if (GodotObject.IsInstanceValid(_shaken) && ReferenceEquals(_shaken.Material, _shake)) { _shaken.Material = null; }
                _shaken = null;
            }
            if (him == null) { return; }
            if (_shake == null) { _shake = new ShaderMaterial(); _shake.Shader = Code(ref s_shake, ShakeCode); }
            if (him.Material == null) { him.Material = _shake; _shaken = him; }
            if (!ReferenceEquals(_shaken, him)) { return; }
            float big = S(1f, 10f, k);
            Vector2 size = him.GetRect().Size * unit;
            _shake.SetShaderParameter("size", size); _shake.SetShaderParameter("t", t); _shake.SetShaderParameter("tremble", (0.25f + 0.75f * big) * 0.8f * much); _shake.SetShaderParameter("hair", (0.5f + 0.7f * big) * much);
        }

        private void Hum(bool mine, bool on, float k, float step)
        {
            if (_sound == null) { if (!mine || !on) { return; } _sound = new VegetaAuraSound(_back.GetParent()); }
            _sound.Frame(mine && on, k, step);
        }

        // ------------------------------------------------------------ the looks
        private static Shader s_code, s_shake;

        private static ShaderMaterial Paint() { ShaderMaterial m = new ShaderMaterial(); m.Shader = Code(ref s_code, Effects); return m; }

        private static Shader Code(ref Shader made, string text)
        {
            if (made == null || !GodotObject.IsInstanceValid(made)) { made = new Shader(); made.Code = text; }
            return made;
        }

        internal const string ShakeCode = @"shader_type canvas_item;
uniform vec2 size; uniform float t; uniform float tremble; uniform float hair; varying vec4 tint;
void vertex() { tint = COLOR; }
void fragment() { vec2 u = UV; vec2 p = (u - 0.5) * size; float top = 1.0 - smoothstep(-0.02, 0.30, u.y);
 float x = sin(t * 61.0) * tremble + top * top * (sin(t * 13.0 + p.y * 0.055) * 2.4 + sin(t * 21.0 + p.y * 0.10 + p.x * 0.04) * 1.2) * hair;
 u.x += x / size.x; COLOR = tint * texture(TEXTURE, clamp(u, vec2(0.0), vec2(1.0))) * step(abs(u.x - 0.5), 0.5); }
";

        internal const string Effects = @"shader_type canvas_item; render_mode unshaded, blend_premul_alpha;
uniform float t; uniform float ki; uniform float half_w; uniform vec3 c0; uniform vec3 c1; uniform vec3 c2;
uniform vec4 sa[18]; uniform vec4 sb[18];
float S(float a,float b,float x){return smoothstep(a,b,x);}
float h1(float i,float k){return fract(sin(i*127.1+k*311.7)*43758.5453);}
float h2(vec2 p){uvec2 hc_at=uvec2(ivec2(floor(p*10.+.5)));uint hc_n=hc_at.x*374761393u+hc_at.y*668265263u;hc_n=(hc_n^(hc_n>>13u))*1274126177u;hc_n=hc_n^(hc_n>>16u);return float(hc_n&16777215u)/16777216.0;}
float noise(vec2 p){vec2 i=floor(p),f=p-i;f=f*f*f*(f*(f*6.-15.)+10.);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y);}
vec4 over(vec4 c,vec3 x,float a){a=clamp(a,0.,1.);return vec4(x*a,a)+c*(1.-a);}
vec4 glow(vec4 c,vec3 x){x=clamp(x,0.,1.);float k=(x.r+x.g+x.b)/3.;return vec4(x*(1.-c.rgb)+c.rgb,k+c.a*(1.-k));}
vec4 put(vec4 c,vec4 q){return q+c*(1.-q.a);}
vec4 rise(vec4 c,vec2 p,float side){float K=S(2.,10.,ki);for(int i=0;i<8;i++){float f=float(i)*2.+side,r=mix(.7,1.25,K)*(.7+.6*h1(f,51.)),u0=t*r+h1(f,52.),n=floor(u0),u=u0-n,s=f+n*7.;float x=(h1(s,53.)*2.-1.)*(half_w+55.),y=20.-u*mix(230.,390.,K),L=mix(34.,95.,h1(s,54.))*(.6+.5*K);float g=(p.y-y)/L;if(abs(g)>1.)continue;
  float w=mix(.9,2.1,K)*(.6+.6*h1(s,55.))*pow(1.-abs(g),.8),d=abs(p.x-x-sin(p.y/60.+s)*3.);c=over(c,vec3(.96,.98,1.),clamp(w-d+.5,0.,1.)*sin(3.1416*u)*mix(.22,.46,K));}return c;}
vec4 stone(vec2 d,vec2 at,float R,float q,float s){
  float cq=cos(q),sq=sin(q);vec2 l=vec2(d.x*cq+d.y*sq,(d.y*cq-d.x*sq)/.76);float n=5.+floor(h1(s,6.)*3.),w=6.28318/n,a=atan(l.y,l.x),b=(floor(a/w)+.5)*w,rr=length(l),e=R*cos(w*.5)-rr*cos(a-b);if(e<-.5)return vec4(0.);
  vec2 v=R*.20*vec2(cos(h1(s,61.)*6.283),sin(h1(s,61.)*6.283)),m=l-v*(1.-clamp(rr/R,0.,1.)),mf=l-v;float a2=atan(m.y,m.x),b2=(floor(a2/w)+.5)*w,a3=atan(mf.y,mf.x),b3=(floor(a3/w)+.5)*w,f=.54*R*cos(w*.5)-length(mf)*cos(a3-b3);
  vec2 N=vec2(cos(b2),sin(b2)*.76);N=normalize(vec2(N.x*cq-N.y*sq,N.x*sq+N.y*cq));vec2 A=normalize(vec2(0.,-150.)-at);
  float sky=dot(N,normalize(vec2(-.45,-.9))),k=f>0.?.62:clamp(.44+.50*sky+.10*(h1(s+floor(a2/w),62.)-.5),0.,1.);
  vec3 dk=vec3(52.,45.,49.),md=mix(vec3(112.,101.,94.),vec3(130.,115.,100.),h1(s,8.)),lt=vec3(196.,182.,162.);
  vec3 c=(k<.5?mix(dk,md,floor(k*2.*3.+.5)/3.):mix(md,lt,floor((k*2.-1.)*3.+.5)/3.))/255.;
  c*=1.+.07*(floor(noise(l*.30+s*3.)*3.)-1.)*S(8.,12.,R);
  if(f<=0.)c=mix(c,c1*.92+.08*c2,.55*S(-.15,.75,dot(N,A)));else c=mix(c,c1,.08);
  c=mix(c,min(lt/255.*1.12,vec3(1.)),.75*S(1.,.2,abs(f))*S(0.,.5,sky)*S(4.,7.,R));
  float g=floor(h1(s,70.)*n)*w;vec2 z=vec2(cos(g),sin(g)),y=l-v*.6;float u=dot(y,z)/R,o=dot(y,vec2(-z.y,z.x))/R+((noise(vec2(u*3.4+s*1.7,0.))-.5)*.52+(noise(vec2(u*8.+s*2.3,0.))-.5)*.16)*S(0.,.22,u),W=.05*pow(clamp(1.-u/.62,0.,1.),.7);
  c=mix(c,dk/255.*.8,(1.-S(-.35,.45,abs(o)*R-W*R))*step(-.03,u)*step(u,.62)*.55*S(8.,11.,R));
  float rim=(1.-S(1.,2.2,e))*S(-.1,.6,dot(N,A));c=mix(mix(vec3(26.,21.,27.)/255.,mix(c1,c2,.45),rim),c,clamp(e-(1.15+.35*rim),0.,1.));
  float al=clamp(e+.5,0.,1.);return vec4(c*al,al);}
vec4 rocks(vec4 c,vec2 p,float side){for(int i=0;i<18;i++){if(sb[i].y<=0.||(sb[i].z>.5)!=(side>.5))continue;vec2 d=p-sa[i].xy;float R=sa[i].z;if(dot(d,d)>R*R*2.2)continue;
  vec4 z=vec4(0.);for(int k=0;k<4;k++)z+=stone(d+(vec2(float(k&1),float(k>>1))-.5)*.42,sa[i].xy,R,sa[i].w,sb[i].x);c=put(c,z*.25*sb[i].y);}return c;}
vec4 whirl(vec4 c,vec2 p,float side){float K=S(1.,10.,ki);for(int i=0;i<4;i++){float f=float(i),r=mix(.42,.66,K),u0=t*r+f*.25,n=floor(u0),u=u0-n,s=f+n*13.,th=h1(s,81.)*6.283+t*mix(4.2,6.4,K),y0=-mix(4.,360.,pow(u,.9)),life=S(0.,.15,u)*(1.-S(.72,1.,u)),W=mix(13.,27.,K)*(.75+.5*h1(s,82.))*life;if(side>.5){W*=S(-190.,-130.,y0);}if(W<.4||abs(p.y-y0-20.)>150.)continue;
  float best=-1e3,bg=0.,bd=0.;vec2 pv=vec2(0.);for(int j=0;j<=20;j++){float g=float(j)/20.,a=th-g*3.5,yy=y0+g*46.,rr=(half_w*.72+22.)*(1.+.55*clamp(-yy/330.,0.,1.));vec2 q=vec2(rr*sin(a),yy+cos(a)*rr*.22);if(j>0){float dp=cos(a+.0875);if((dp>=0.)==(side>.5)){vec2 e=q-pv,w=p-pv;float h=clamp(dot(w,e)/max(dot(e,e),1e-4),0.,1.),gg=g-(1.-h)/20.,wd=W*pow(1.-gg,.55)*pow(S(0.,.42,gg),.8)*(.70+.30*dp)*(.80+.35*noise(vec2(gg*13.+s,s)));vec2 dl=w-e*h;float v=wd-length(dl);if(v>best){best=v;bg=gg;bd=dl.y/max(wd,1.);}}}pv=q;}
  best+=(noise(vec2(bg*22.+s,bd*2.))-.5)*3.*S(.05,.4,bg);if(best<-10.)continue;c=glow(c,c1*exp(-max(-best,0.)/4.)*.25*life);vec3 k=mix(mix(vec3(1.),c2,.6),mix(vec3(.80,.83,.88),c1,.62),S(-.05,.12,bd+.25*sin(bg*20.+s)));c=over(c,k,clamp(best+.5,0.,1.)*mix(.70,.93,K));}return c;}
vec4 arcs(vec4 c,vec2 p,float side){float K=S(1.,10.,ki);for(int i=0;i<7;i++){float f=float(i),u0=t*.5*mix(.75,1.15,K)+f*.381966,n=floor(u0),u=u0-n,s=f+n*13.,th=h1(s,1.)*6.283+t*mix(5.,8.,K),y0=-mix(6.,mix(230.,370.,h1(s,2.)),pow(u,.85)),R=(half_w*.92+26.+22.*h1(s,3.))*(1.08-.38*u),life=S(0.,.14,u)*(1.-S(.74,1.,u)),W=mix(3.,6.8,K)*(.7+.5*h1(s,4.))*life,best=1e3,wb=0.;
  if(side>.5){float cl=S(-215.,-170.,y0);life*=cl;W*=cl;if(cl<=0.)continue;}if(abs(p.y-y0)>R*.3+70.)continue;vec2 pv=vec2(0.);for(int j=0;j<=16;j++){float g=float(j)/16.,a=th-g*2.1,rr=R*(1.+.10*g);vec2 q=vec2(rr*sin(a),y0+cos(a)*rr*.24+g*34.);if(j>0){float dp=cos(a+.0656);if((dp>=0.)==(side>.5)){vec2 e=q-pv,w=p-pv;float h=clamp(dot(w,e)/max(dot(e,e),1e-4),0.,1.),d=length(w-e*h),gg=g-(1.-h)/16.,wd=W*pow(1.-gg,.75)*S(0.,.10,gg)*(.72+.28*dp);if(d-wd<best-wb){best=d;wb=wd;}}}pv=q;}
  float v=wb-best;if(v<-14.)continue;c=glow(c,c0*exp(-max(-v,0.)/5.)*.42*life);c=over(c,mix(c1,c2,S(.6,2.6,v)),clamp(v+.5,0.,1.)*mix(.72,.95,K));}return c;}
uniform vec4 view; uniform float fade; uniform float up; uniform float wa; uniform float sw; uniform float side;
vec4 mixin(vec4 c, vec4 z, float a) { return z * a + c * (1.0 - z.a * a); }
void fragment() {
 vec2 p = view.xy + UV * view.zw; vec4 c = vec4(0.0);
 if (side < 0.5) { if (wa > 0.01) c = mixin(c, whirl(vec4(0.0), p, 0.0), wa); if (sw > 0.01) c = mixin(c, arcs(vec4(0.0), p, 0.0), sw); }
 if (up > 0.01) c = mixin(c, rise(vec4(0.0), p, side), up);
 c = rocks(c, p, side);
 if (side > 0.5) { if (wa > 0.01) c = mixin(c, whirl(vec4(0.0), p, 1.0), wa); if (sw > 0.01) c = mixin(c, arcs(vec4(0.0), p, 1.0), sw); }
 COLOR = c * fade;
}
";
    }

    // The sound of his aura: three loops of 8 seconds that always run together while it is there; only how loud each one is changes with his Ki (handover, "A Ki stream").
    internal sealed class VegetaAuraSound
    {
        private const string Folder = "sfx/ki/vegeta_aura_";
        private readonly AudioStreamPlayer[] _loops = new AudioStreamPlayer[3];
        private float _open, _away;                        // 0..1: how far it is faded in; seconds since the aura was last there
        private readonly bool _ready;

        internal VegetaAuraSound(Node parent)
        {
            for (int i = 0; i < 3; i++)
            {
                AudioStream clip = VegetaMod.VegetaCode.Patches.VegetaBasics.LoadSound(Folder + (i + 1) + ".wav");
                AudioStreamOggVorbis ogg = clip as AudioStreamOggVorbis; AudioStreamWav wav = clip as AudioStreamWav;
                if (ogg != null) { ogg.Loop = true; }
                else if (wav != null) { wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward; wav.LoopBegin = 0; wav.LoopEnd = (int)Math.Round(wav.GetLength() * wav.MixRate); }
                else { GD.PrintErr("[Vegeta] aura sound: loop " + (i + 1) + " did not load"); return; }
                _loops[i] = new AudioStreamPlayer { Name = "VegetaAuraSound" + (i + 1), Stream = clip, Bus = VegetaSoundVolume.AuraBus(), VolumeDb = -80f };
            }
            foreach (AudioStreamPlayer p in _loops) { parent.AddChild(p, false, Node.InternalMode.Disabled); }
            _ready = true;
        }

        private static float Part(float a, float b, float k) { return Mathf.Clamp((k - a) / (b - a), 0f, 1f) * Mathf.Pi * 0.5f; }
        private static float Up(float a, float b, float k) { return Mathf.Sin(Part(a, b, k)); }
        private static float Down(float a, float b, float k) { return Mathf.Cos(Part(a, b, k)); }

        internal static float Loud(int loop, float k)
        {
            return loop == 0 ? Mathf.Max(0.55f, Down(4f, 8f, k)) : loop == 1 ? Up(1.5f, 5f, k) * Mathf.Max(0.6f, Down(7f, 10f, k)) : Up(5f, 10f, k);
        }

        // a move that hides him for a moment doesn't cut it: it waits half a second before it fades
        internal void Frame(bool on, float k, float step)
        {
            if (!_ready) { return; }
            _away = on ? 0f : _away + step;
            _open = Mathf.MoveToward(_open, on || _away < 0.5f && _open > 0f && k > 0.03f ? 1f : 0f, step / 0.3f);
            bool play = _open > 0f && VegetaSoundVolume.Heard(VegetaSoundKind.Aura);
            float shown = Mathf.Clamp(k, 1f, 10f), db = -20f + 11f * (shown - 1f) / 9f;
            for (int i = 0; i < 3; i++)
            {
                AudioStreamPlayer p = _loops[i];
                if (!GodotObject.IsInstanceValid(p) || !p.IsInsideTree()) { continue; }
                if (!play) { if (p.Playing) { p.Stop(); } continue; }
                p.VolumeDb = db + Mathf.LinearToDb(Mathf.Max(0.0001f, Loud(i, shown) * _open)); p.PitchScale = 0.97f + 0.07f * (shown - 1f) / 9f;
                if (!p.Playing) { p.Play(); }
            }
        }
    }
}
