using System;
using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaGodKiAura
    {
        internal const int Kinds = 5;   // 0 God, 1 Blue, 2 Blue Evolved, 3 Ultra Ego, 4 the Destroyer

        internal static float[] Only(int kind) { float[] w = new float[Kinds]; w[kind] = 1f; return w; }

        // null: none of them
        internal static float[] Mixed(float[] a, float[] b, float u)
        {
            if (a == null && b == null) { return null; }
            float[] w = new float[Kinds];
            for (int i = 0; i < Kinds; i++) { w[i] = Mathf.Lerp(a == null ? 0f : a[i], b == null ? 0f : b[i], u); }
            return w;
        }

        internal static float Share(float[] w)
        {
            float all = 0f;
            if (w != null) { foreach (float v in w) { all += v; } }
            return Mathf.Clamp(all, 0f, 1f);
        }

        // the auras of the four, behind him; one is made when it is first needed
        internal sealed class Layers
        {
            private readonly Node _parent;
            private readonly Sprite2D _before;   // they lie right after this one
            private readonly Sprite2D[] _made = new Sprite2D[Kinds];
            private readonly ShaderMaterial[] _paint = new ShaderMaterial[Kinds];

            internal Layers(Node parent, Sprite2D after) { _parent = parent; _before = after; }

            internal void Hide() { foreach (Sprite2D s in _made) { if (s != null && GodotObject.IsInstanceValid(s)) { s.Visible = false; } } }

            internal void Frame(Sprite2D him, VegetaKiAura.Fit f, float unit, float k, float flare, float t, float alpha, float[] w, VegetaAuraMates mates, float evil = 0f)
            {
                for (int i = 0; i < Kinds; i++)
                {
                    float a = w == null ? 0f : w[i] * alpha * Mathf.Min(1f, k);
                    if (_made[i] == null)
                    {
                        if (a <= 0.004f) { continue; }
                        _paint[i] = new ShaderMaterial(); _paint[i].Shader = Code(i);
                        _made[i] = VegetaChargeOrb.Make("GodKiAura" + i, _paint[i]); _made[i].ZIndex = 0;
                        _parent.AddChild(_made[i], false, Node.InternalMode.Disabled);
                        if (GodotObject.IsInstanceValid(_before)) { _parent.MoveChild(_made[i], _before.GetIndex(false) + 1); }
                    }
                    if (!GodotObject.IsInstanceValid(_made[i])) { continue; }
                    _made[i].Visible = a > 0.004f;
                    if (a <= 0.004f) { continue; }
                    ShaderMaterial m = _paint[i];
                    _made[i].GlobalTransform = VegetaKiAura.Place(him.GlobalTransform, unit, f, Dress(m, f, unit, k, flare, t, a, him, i, evil));
                    mates.Send(m, evil);
                }
            }
        }

        // which of the four a picture's ending stands for (VegetaKiBuffs.PowerDown); -1: none
        internal static int KindOf(string form)
        {
            return form == "_super_saiyan_god" ? 0 : form == "_super_saiyan_blue" ? 1 : form == "_super_saiyan_blue_evolved" ? 2 : form == "_ultra_ego" ? 3 : form == "_ultra_ego_destroyer" ? 4 : -1;
        }

        // everything a look needs; gives back the square it fills
        internal static Rect2 Dress(ShaderMaterial m, VegetaKiAura.Fit f, float unit, float k, float flare, float t, float fade, Sprite2D him, int kind, float evil = 0f)
        {
            Rect2 r = Room(VegetaKiAura.Send(m, f, k, flare, 1f, t, fade, VegetaKiAura.Blue, him, unit, false), k, flare, kind);
            Rect2 own = r; r = VegetaEvilAura.Room(r, evil); VegetaEvilAura.Feed(m, t, evil, kind >= 3 ? 3 : 1, VegetaKiAuraPoses.Outline[24] * f.Wide, VegetaKiAuraPoses.Outline[59] * f.High, VegetaKiAura.Grow(k, flare), own);
            m.SetShaderParameter("view", new Vector4(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y)); m.SetShaderParameter("ki", k); m.SetShaderParameter("fm", kind);
            Texture2D map = Map(him.Texture, kind);
            if (map != null) { m.SetShaderParameter("far", map); }
            return r;
        }

        // these reach higher than the regular aura's square
        private static Rect2 Room(Rect2 r, float k, float flare, int kind)
        {
            float up = (30f + 11f * k) * (1f + 0.25f * flare), side = 0.35f * up;
            if (kind >= 3) { up *= 1.5f; } else if (kind == 0) { up *= 1.25f; }
            return new Rect2(r.Position.X - side, r.Position.Y - up, r.Size.X + 2f * side, r.Size.Y + up);
        }

        // ------------------------------------------------------------ how far every spot is from his body: one small map per picture, all in one file
        private const int Side = 96, Row = 16;
        private const string File = "res://Vegeta/Images/Vfx/god_ki_dist.webp";
        private static readonly string[] Stand = { "vegeta_combat_model_super_saiyan_god", "vegeta_combat_model_super_saiyan_blue", "vegeta_combat_model_super_saiyan_blue_evolved", "vegeta_combat_model_ultra_ego", "vegeta_combat_model_ultra_ego_destroyer" };
        private static readonly Dictionary<string, Texture2D> s_maps = new Dictionary<string, Texture2D>();
        private static Dictionary<string, int> s_spots;
        private static Image s_all;
        private static bool s_none;

        // a picture without a map (a scouter pose): that of the form's standing picture
        private static Texture2D Map(Texture2D shown, int kind)
        {
            string path = shown == null ? null : shown.ResourcePath, name = string.IsNullOrEmpty(path) ? "" : path.Substring(path.LastIndexOf('/') + 1).Replace(".png", "");
            Texture2D map;
            if (s_maps.TryGetValue(name, out map)) { return map; }
            if (s_spots == null)
            {
                s_spots = new Dictionary<string, int>();
                string[] all = Names.Split(';');
                for (int i = 0; i < all.Length; i++) { s_spots[all[i].Replace("~", "vegeta_combat_model")] = i; }
            }
            int at;
            if (!s_spots.TryGetValue(name, out at)) { return name == Stand[kind] ? null : Map(Stand[kind], kind); }
            return Cut(name, at);
        }

        private static Texture2D Map(string name, int kind)
        {
            Texture2D map; int at;
            if (s_maps.TryGetValue(name, out map)) { return map; }
            return s_spots.TryGetValue(name, out at) ? Cut(name, at) : null;
        }

        private static Texture2D Cut(string name, int at)
        {
            if (s_none) { return null; }
            if (s_all == null)
            {
                Image img = new Image();
                byte[] raw = FileAccess.GetFileAsBytes(File);
                if (raw == null || raw.Length == 0 || img.LoadWebpFromBuffer(raw) != Error.Ok) { s_none = true; GD.PrintErr("[Vegeta][Vfx] god ki: no distance maps"); return null; }
                img.Convert(Image.Format.L8);
                s_all = img;
            }
            return s_maps[name] = ImageTexture.CreateFromImage(s_all.GetRegion(new Rect2I(at % Row * Side, at / Row * Side, Side, Side)));
        }

        // ------------------------------------------------------------ the looks
        private static readonly Shader[] s_code = new Shader[2];

        private static Shader Code(int kind)
        {
            int n = kind >= 3 ? 1 : 0;
            if (s_code[n] == null || !GodotObject.IsInstanceValid(s_code[n])) { s_code[n] = new Shader(); s_code[n].Code = Text(kind); }
            return s_code[n];
        }

        internal static string Text(int kind) { return kind >= 3 ? Wisps : Show; }

        private const string Show = @"shader_type canvas_item; render_mode unshaded, blend_premul_alpha;
uniform float t; uniform float fade; uniform vec4 view; uniform vec3 pt[30]; uniform float out_e; uniform vec4 pa; uniform vec4 pic; uniform sampler2D body : filter_linear, repeat_disable; uniform float ki; uniform int fm;
uniform sampler2D far : filter_linear, repeat_disable;
" + VegetaAuraMates.Code + @"float body_far(vec2 p){vec2 u=(p-pic.xy)/pic.zw,c=clamp(u,vec2(-.74),vec2(.74));return texture(far,c/1.5+.5).r*240.-16.+length((u-c)*pic.zw);}
float h2(vec2 p){uvec2 hc_at=uvec2(ivec2(floor(p*10.+.5)));uint hc_n=hc_at.x*374761393u+hc_at.y*668265263u;hc_n=(hc_n^(hc_n>>13u))*1274126177u;hc_n=hc_n^(hc_n>>16u);return float(hc_n&16777215u)/16777216.0;}
float noise(vec2 p){vec2 i=floor(p),f=p-i;f=f*f*f*(f*(f*6.-15.)+10.);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){float a=.5,s=0.;for(int i=0;i<4;i++){s+=a*noise(p);p=vec2(1.62*p.x+1.18*p.y,-1.18*p.x+1.62*p.y)+17.3;a*=.5;}return s/.9375;}
float fbs(vec2 p){float a=.55,s=0.;for(int i=0;i<3;i++){s+=a*noise(p);p=p*vec2(2.05,1.9)+vec2(7.7,3.1);a*=.45;}return s/.909;}
float him(vec2 q){vec2 u=(q-pic.xy)/pic.zw+.5;return texture(body,clamp(u,0.,1.)).a*step(abs(u.x-.5),.5)*step(abs(u.y-.5),.5);}
vec4 over(vec4 c,vec3 x,float a){a=clamp(a,0.,1.);return vec4(x*a,a)+c*(1.-a);}
vec4 glow(vec4 c,vec3 x){x=clamp(x,0.,1.);float k=(x.r+x.g+x.b)/3.;return vec4(x*(1.-c.rgb)+c.rgb,k+c.a*(1.-k));}
float S(float a,float b,float x){return smoothstep(a,b,x);}
vec2 halo(vec2 p){float w1=0.,w2=0.;for(int i=0;i<12;i++){float f=float(i)*.5236;vec2 e=vec2(cos(f),sin(f)),b=vec2(cos(f+.26),sin(f+.26));w1+=him(p+e*8.)*.34+him(p+b*17.)*.36+him(p+e*30.)*.30;w2+=him(p+b*2.)*.5+him(p+e*4.6)*.5;}return vec2(w1,w2)/12.;}
float glint(vec2 p,float G,float v,float r,float few,float k){vec2 g=vec2(p.x,p.y+t*v)/G+k*3.7;vec2 c=floor(g);float a=0.;
 for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){vec2 i=c+vec2(float(x),float(y));float h=h2(i+k*11.);if(h>few)continue;vec2 o=(g-i-vec2(.2+.6*h2(i+5.1+k),.2+.6*h2(i+9.7+k)))*G;float tw=pow(.5+.5*sin(t*(5.+6.*h2(i+2.))+h*90.),1.5);float R=r*(.45+.75*h2(i+3.3))*(.35+.65*tw);o=abs(o);
  float st=sqrt(o.x/R)+sqrt(o.y/(R*1.25));a=max(a,(1.-S(.78,1.06,st))+.55*exp(-dot(o,o)/(R*R*.22))*tw);}return clamp(a,0.,1.);}
float full(){return S(.5,6.5,ki);}
vec2 outline(vec2 p){float s_=0.;vec2 q=vec2(abs(p.x),-p.y);float d2=1e9,al=0.,ins=0.;
 for(int i=0;i<29;i++){vec2 e=pt[i+1].xy-pt[i].xy,w=q-pt[i].xy;float h=clamp(dot(w,e)/max(dot(e,e),1e-4),0.,1.);vec2 b=w-e*h;float l=dot(b,b),n=exp(-sqrt(l)/9.);s_+=mix(pt[i].z,pt[i+1].z,h)*n;al+=n;d2=min(d2,l);
  ins+=step(pt[i].y,q.y)*(1.-step(pt[i+1].y,q.y))*step(q.x,pt[i].x+e.x*(q.y-pt[i].y)/max(e.y,.001));}
 s_/=max(al,1e-25);return vec2(s_,sqrt(d2)*(1.-2.*min(ins,1.))-out_e);}
vec4 show(vec2 p,float s_,float d0){float up=S(.02,.55,s_),A=pa.y,d=d0-pa.x-4.,fu=full();vec2 h=halo(p);vec4 c=vec4(0);float bf=max(body_far(p),0.),near=exp(-bf/30.);
 float ev=float(fm==2),eg=float(fm==3),sc=mix(1.,1.16,ev);vec2 f=vec2(p.x,p.y+t*170.+max(d,0.)*.55*(1.-S(.70,.90,s_))),w=vec2(noise(f/58.),noise(f/58.+19.))-.5;f+=w*mix(44.,58.,ev);
 float n1=fbm(f/vec2(62.,88.)/sc),n2=fbm((f+vec2(0.,t*70.))/vec2(23.,33.)/sc+40.);
 float g=((n1-.455)*2.4+(n2-.5)*1.15)*A*(.22+1.02*up)*mix(1.,1.15,ev)-d+mix(0.,9.,ev),in_=S(-1.1,1.1,g);
 vec2 k=vec2(p.x+w.x*50.,p.y+t*150.);float cl=fbm(k/vec2(58.,150.)+7.),st=fbs(vec2(k.x/17.+3.,k.y/175.)),ed=mix(24.,38.,ev),r=g/ed+(cl-.5)*1.5;
 vec3 rim,edge,mid,inner;
 if(fm==0){rim=vec3(1.,.92,.46);edge=vec3(.97,.14,.05);mid=vec3(1.,.45,.07);inner=vec3(1.,.76,.22);}
 else if(fm==1){rim=vec3(.95,.97,.45);edge=vec3(.0,.62,.98);mid=vec3(.10,.82,1.);inner=vec3(.66,.97,1.);}
 else if(fm==2){rim=vec3(.45,.95,1.);edge=vec3(.09,.09,.86);mid=vec3(.06,.50,1.);inner=vec3(.55,.93,1.);}
 else{rim=vec3(1.,.55,1.);edge=vec3(.33,.02,.66);mid=vec3(.68,.12,.95);inner=vec3(.93,.50,1.);}
 vec3 col=mix(edge,mid,S(.55,1.25,r));col=mix(col,inner,S(1.1,2.7,r)*mix(.80,.50,eg));col=mix(col,mid,S(.56,.36,cl)*S(1.3,2.2,r)*.60);col=mix(col,mix(inner,vec3(1),.45),S(.56,.80,st)*S(.9,1.8,r)*mix(.55,.30,eg));col=mix(col,mix(inner,vec3(1),.70),near*mix(.85,.45,eg));
 float al=in_*mix(.97,mix(mix(.86,.74,eg),.96,float(fm==0)),S(.8,3.0,r))*mix(.55,1.,fu);
 c=glow(c,mix(edge,mid,.5)*exp(-max(-g,0.)/mix(11.,18.,ev))*(1.-in_)*.66*exp(-max(d,0.)/70.));c=over(c,col,al);
 float fl=mix(1.,S(.44,.64,n2),ev);c=over(c,rim,exp(-abs(g-1.5)/mix(1.7,2.2,ev))*in_*fl*.92);
 c=glow(c,inner*h.x*mix(.70,.35,eg));c=over(c,mix(vec3(1),inner,.25),h.y*mix(.95,.80,eg));
 float m=S(-6.,16.,g);c=over(c,vec3(1),glint(p,mix(42.,46.,ev),130.,mix(5.4,4.6,ev),.55,1.)*m*.95);if(fm==2)c=over(c,vec3(.95,1.,1.),glint(p,104.,95.,15.,.62,2.)*S(-14.,10.,g));
 return c;}
" + VegetaEvilAura.Mine + VegetaEvilAura.Code + @"void fragment(){vec2 p=view.xy+UV*view.zw;if(ev_out(p)){vec4 e=ev_mixed(vec4(0),p,1.,999.,1,ev_mine(fm));COLOR=e.a+e.r>.002?e*(fade*beside(p)):vec4(0);}else{vec2 o=outline(p);COLOR=ev_mixed(show(p,o.x,o.y),p,o.x,o.y,1,ev_mine(fm))*(fade*beside(p));}}
";

        private const string Wisps = @"shader_type canvas_item; render_mode unshaded, blend_premul_alpha;
uniform float t; uniform float fade; uniform vec4 view; uniform vec3 pt[30]; uniform float out_e; uniform vec4 pa; uniform vec4 pic; uniform sampler2D body : filter_linear, repeat_disable; uniform float ki; uniform int fm;
uniform sampler2D far : filter_linear, repeat_disable;
" + VegetaAuraMates.Code + @"float body_far(vec2 p){vec2 u=(p-pic.xy)/pic.zw,c=clamp(u,vec2(-.74),vec2(.74));return texture(far,c/1.5+.5).r*240.-16.+length((u-c)*pic.zw);}
float h2(vec2 p){uvec2 hc_at=uvec2(ivec2(floor(p*10.+.5)));uint hc_n=hc_at.x*374761393u+hc_at.y*668265263u;hc_n=(hc_n^(hc_n>>13u))*1274126177u;hc_n=hc_n^(hc_n>>16u);return float(hc_n&16777215u)/16777216.0;}
float noise(vec2 p){vec2 i=floor(p),f=p-i;f=f*f*f*(f*(f*6.-15.)+10.);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){float a=.5,s=0.;for(int i=0;i<4;i++){s+=a*noise(p);p=vec2(1.62*p.x+1.18*p.y,-1.18*p.x+1.62*p.y)+17.3;a*=.5;}return s/.9375;}
float him(vec2 q){vec2 u=(q-pic.xy)/pic.zw+.5;return texture(body,clamp(u,0.,1.)).a*step(abs(u.x-.5),.5)*step(abs(u.y-.5),.5);}
vec4 over(vec4 c,vec3 x,float a){a=clamp(a,0.,1.);return vec4(x*a,a)+c*(1.-a);}
vec4 glow(vec4 c,vec3 x){x=clamp(x,0.,1.);float k=(x.r+x.g+x.b)/3.;return vec4(x*(1.-c.rgb)+c.rgb,k+c.a*(1.-k));}
float S(float a,float b,float x){return smoothstep(a,b,x);}
vec2 halo(vec2 p){float w1=0.,w2=0.;for(int i=0;i<12;i++){float f=float(i)*.5236;vec2 e=vec2(cos(f),sin(f)),b=vec2(cos(f+.26),sin(f+.26));w1+=him(p+e*8.)*.34+him(p+b*17.)*.36+him(p+e*30.)*.30;w2+=him(p+b*2.)*.5+him(p+e*4.6)*.5;}return vec2(w1,w2)/12.;}
float glint(vec2 p,float G,float v,float r,float few,float k){vec2 g=vec2(p.x,p.y+t*v)/G+k*3.7;vec2 c=floor(g);float a=0.;
 for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){vec2 i=c+vec2(float(x),float(y));float h=h2(i+k*11.);if(h>few)continue;vec2 o=(g-i-vec2(.2+.6*h2(i+5.1+k),.2+.6*h2(i+9.7+k)))*G;float tw=pow(.5+.5*sin(t*(5.+6.*h2(i+2.))+h*90.),1.5);float R=r*(.45+.75*h2(i+3.3))*(.35+.65*tw);o=abs(o);
  float st=sqrt(o.x/R)+sqrt(o.y/(R*1.25));a=max(a,(1.-S(.78,1.06,st))+.55*exp(-dot(o,o)/(R*R*.22))*tw);}return clamp(a,0.,1.);}
float full(){return S(.5,6.5,ki);}
vec2 outline(vec2 p){float s_=0.;vec2 q=vec2(abs(p.x),-p.y);float d2=1e9,al=0.,ins=0.;
 for(int i=0;i<29;i++){vec2 e=pt[i+1].xy-pt[i].xy,w=q-pt[i].xy;float h=clamp(dot(w,e)/max(dot(e,e),1e-4),0.,1.);vec2 b=w-e*h;float l=dot(b,b),n=exp(-sqrt(l)/9.);s_+=mix(pt[i].z,pt[i+1].z,h)*n;al+=n;d2=min(d2,l);
  ins+=step(pt[i].y,q.y)*(1.-step(pt[i+1].y,q.y))*step(q.x,pt[i].x+e.x*(q.y-pt[i].y)/max(e.y,.001));}
 s_/=max(al,1e-25);return vec2(s_,sqrt(d2)*(1.-2.*min(ins,1.))-out_e);}
vec4 wisps(vec2 p,float s_,float d0){vec4 c=vec4(0);float A=pa.y,k=.45+A/84.,fu=full(),eg=float(fm>=3),ht=(fm==0?235.:fm==1?185.:fm==2?215.:215.)*k,sp=fm==0?245.:fm==1?215.:fm==2?240.:175.;
 vec2 f=vec2(p.x,p.y+t*sp);float b1=noise(f/vec2(62.,105.))-.5,b2=noise(f/vec2(30.,58.)+30.)-.5,D=1e3;
 for(int i=0;i<12;i++){float u=float(i)/11.,hh=u*ht;float v=body_far(p+vec2((b1*1.5+b2*.7)*(4.+hh*.62),hh))+hh*(.17+.10*u);D=-log(exp(-D/9.)+exp(-v/9.))*9.;}
 D+=15.;
 vec2 wq=vec2(noise(f/54.),noise(f/54.+19.))-.5,fw=f+wq*62.;float n=fbm(fw/vec2(40.,74.)),n2=fbm((fw+vec2(0.,t*60.))/vec2(17.,30.)+40.);
 float hi=S(120.,-190.,p.y),amp=(fm==1?34.:fm==0?40.:fm==2?44.:40.)*k*(.55+.75*hi),g=((n-.44)*2.5+(n2-.5)*.9)*amp-D+mix(21.,15.,eg)*k;
 float crest=1.-abs(2.*noise(fw/vec2(58.,88.)+vec2(70.,3.))-1.),band=S(2.,26.,D)*S(118.*k,30.,D)*S(30.,-40.,p.y+20.),wi=(crest-mix(.86,.78,eg))*mix(100.,120.,eg)*band-(1.-band)*30.+(n2-.5)*9.;
 g=max(g,wi);float in_=S(-1.1,1.1,g);
 vec3 rim,edge,mid,inner;
 if(fm==0){rim=vec3(1.,.90,.42);edge=vec3(.96,.16,.05);mid=vec3(1.,.46,.07);inner=vec3(1.,.90,.50);}
 else if(fm==1){rim=vec3(.80,1.,1.);edge=vec3(.0,.52,.98);mid=vec3(.10,.80,1.);inner=vec3(.80,1.,1.);}
 else if(fm==2){rim=vec3(.50,.94,1.);edge=vec3(.10,.08,.86);mid=vec3(.12,.44,1.);inner=vec3(.74,.96,1.);}
 else{rim=vec3(1.,.66,1.);edge=vec3(.40,.03,.74);mid=vec3(.86,.20,.94);inner=vec3(1.,.74,1.);}
 if(fm==4){rim=vec3(.90,.52,1.);edge=vec3(.24,.01,.50);mid=vec3(.52,.10,.86);inner=vec3(.84,.50,1.);}
 float r=g/(13.*k)+(n-.5)*1.2,nb=exp(-max(body_far(p),0.)/13.);vec3 col=mix(edge,mid,S(.25,1.05,r));col=mix(col,inner,max(S(1.1,2.5,r)*.8,nb*.9));
 c=glow(c,edge*exp(-max(-g,0.)/12.)*(1.-in_)*.60*S(150.,40.,D));c=over(c,col,in_*.96*mix(.65,1.,fu));c=over(c,rim,exp(-abs(g-1.4)/1.6)*in_*.92);
 vec2 h=halo(p);c=glow(c,mid*h.x*.45);c=over(c,mix(inner,vec3(1),.4),h.y*.95);
 if(fm<3)c=over(c,vec3(1),glint(p,fm==2?92.:48.,150.,fm==2?14.:6.,.5,1.)*S(90.,30.,D)*.95);
 return c;}
" + VegetaEvilAura.Mine + VegetaEvilAura.Code + @"void fragment(){vec2 p=view.xy+UV*view.zw;if(ev_out(p)){vec4 e=ev_mixed(vec4(0),p,1.,999.,3,ev_mine(fm));COLOR=e.a+e.r>.002?e*(fade*beside(p)):vec4(0);}else{vec2 o=outline(p);COLOR=ev_mixed(wisps(p,o.x,o.y),p,o.x,o.y,3,ev_mine(fm))*(fade*beside(p));}}
";

        private const string Names = "~_final_flash_raise_pose_blue;~_final_flash_raise_pose_evolved;~_final_flash_raise_pose_ue;~_final_flash_throw_pose_blue;~_final_flash_throw_pose_evolved;~_final_flash_throw_pose_ue;~_frame_blue_bb_1_push;~_frame_blue_bb_3_recover;~_frame_blue_block_1_guard;~_frame_blue_block_3_recover;~_frame_blue_charge_1_tighten;~_frame_blue_charge_3_ease;~_frame_blue_divekick_1_crouch;~_frame_blue_divekick_2_leap;~_frame_blue_dragonthrow_1_reach;~_frame_blue_dragonthrow_2_grab;~_frame_blue_dragonthrow_3_swing;~_frame_blue_dragonthrow_5_recover;~_frame_blue_ff_2_spread;~_frame_blue_ff_4_bringin;~_frame_blue_ff_6_recovery;~_frame_blue_galick_2_turn;~_frame_blue_galick_4_thrust;~_frame_blue_galick_6_recovery;~_frame_blue_hurt_2_impact;~_frame_blue_hurt_4_recover;~_frame_blue_pb_2_gather;~_frame_blue_pb_4_throw;~_frame_blue_strike_2_windup;~_frame_blue_strike_3_lunge;~_frame_blue_strike_5_recovery;~_frame_blue_taunt_1_down;~_frame_blue_taunt_2_fold;~_frame_blue_uppercut_1_crouch;~_frame_blue_uppercut_2_coil;~_frame_blue_uppercut_4_recover;~_frame_evolved_bb_1_push;~_frame_evolved_bb_3_recover;~_frame_evolved_block_1_guard;~_frame_evolved_block_3_recover;~_frame_evolved_charge_1_tighten;~_frame_evolved_charge_3_ease;~_frame_evolved_divekick_1_crouch;~_frame_evolved_divekick_2_leap;~_frame_evolved_dragonthrow_1_reach;~_frame_evolved_dragonthrow_2_grab;~_frame_evolved_dragonthrow_3_swing;~_frame_evolved_dragonthrow_5_recover;~_frame_evolved_ff_2_spread;~_frame_evolved_ff_4_bringin;~_frame_evolved_galick_2_turn;~_frame_evolved_galick_4_thrust;~_frame_evolved_galick_6_recovery;~_frame_evolved_hurt_2_impact;~_frame_evolved_hurt_4_recover;~_frame_evolved_pb_2_gather;~_frame_evolved_pb_4_throw;~_frame_evolved_settle;~_frame_evolved_strike_2_windup;~_frame_evolved_strike_3_lunge;~_frame_evolved_strike_5_recovery;~_frame_evolved_taunt_1_down;~_frame_evolved_taunt_2_fold;~_frame_evolved_uppercut_1_crouch;~_frame_evolved_uppercut_2_coil;~_frame_evolved_uppercut_4_recover;~_frame_ue_bb_1_push;~_frame_ue_bb_3_recover;~_frame_ue_block_1_guard;~_frame_ue_block_3_recover;~_frame_ue_charge_1_tighten;~_frame_ue_charge_3_ease;~_frame_ue_divekick_1_crouch;~_frame_ue_divekick_2_leap;~_frame_ue_dragonthrow_1_reach;~_frame_ue_dragonthrow_2_grab;~_frame_ue_dragonthrow_3_swing;~_frame_ue_dragonthrow_5_recover;~_frame_ue_ff_2_spread;~_frame_ue_ff_4_bringin;~_frame_ue_ff_6_recovery;~_frame_ue_galick_2_turn;~_frame_ue_galick_4_thrust;~_frame_ue_galick_6_recovery;~_frame_ue_hurt_2_impact;~_frame_ue_hurt_4_recover;~_frame_ue_pb_2_gather;~_frame_ue_pb_4_throw;~_frame_ue_strike_2_windup;~_frame_ue_strike_3_lunge;~_frame_ue_strike_5_recovery;~_frame_ue_taunt_1_down;~_frame_ue_taunt_2_fold;~_frame_ue_uppercut_1_crouch;~_frame_ue_uppercut_2_coil;~_frame_ue_uppercut_4_recover;~_super_saiyan_blue;~_super_saiyan_blue_attack_pose;~_super_saiyan_blue_big_bang_pose;~_super_saiyan_blue_block_pose;~_super_saiyan_blue_charge_pose;~_super_saiyan_blue_divekick_pose;~_super_saiyan_blue_dragonthrow_pose;~_super_saiyan_blue_evolved;~_super_saiyan_blue_evolved_attack_pose;~_super_saiyan_blue_evolved_big_bang_pose;~_super_saiyan_blue_evolved_block_pose;~_super_saiyan_blue_evolved_charge_pose;~_super_saiyan_blue_evolved_divekick_pose;~_super_saiyan_blue_evolved_dragonthrow_pose;~_super_saiyan_blue_evolved_galick_gun_charge_pose;~_super_saiyan_blue_evolved_galick_gun_pose;~_super_saiyan_blue_evolved_hurt_pose;~_super_saiyan_blue_evolved_power_ball_pose;~_super_saiyan_blue_evolved_scouter_tap;~_super_saiyan_blue_evolved_support_pose;~_super_saiyan_blue_evolved_support_throw_pose;~_super_saiyan_blue_evolved_taunt_pose;~_super_saiyan_blue_evolved_uppercut_pose;~_super_saiyan_blue_galick_gun_charge_pose;~_super_saiyan_blue_galick_gun_pose;~_super_saiyan_blue_hurt_pose;~_super_saiyan_blue_power_ball_pose;~_super_saiyan_blue_scouter_tap;~_super_saiyan_blue_support_pose;~_super_saiyan_blue_support_throw_pose;~_super_saiyan_blue_taunt_pose;~_super_saiyan_blue_uppercut_pose;~_ultra_ego;~_ultra_ego_attack_pose;~_ultra_ego_big_bang_pose;~_ultra_ego_block_pose;~_ultra_ego_charge_pose;~_ultra_ego_divekick_pose;~_ultra_ego_dragonthrow_pose;~_ultra_ego_galick_gun_charge_pose;~_ultra_ego_galick_gun_pose;~_ultra_ego_hakai_pose;~_ultra_ego_hurt_pose;~_ultra_ego_power_ball_pose;~_ultra_ego_scouter_tap;~_ultra_ego_support_pose;~_ultra_ego_support_throw_pose;~_ultra_ego_taunt_pose;~_ultra_ego_uppercut_pose;~_final_flash_raise_pose_destroyer;~_final_flash_raise_pose_god;~_final_flash_throw_pose_destroyer;~_final_flash_throw_pose_god;~_frame_god_bb_1_push;~_frame_god_bb_3_recover;~_frame_god_block_1_guard;~_frame_god_block_3_recover;~_frame_god_charge_1_tighten;~_frame_god_charge_3_ease;~_frame_god_divekick_1_crouch;~_frame_god_divekick_2_leap;~_frame_god_dragonthrow_1_reach;~_frame_god_dragonthrow_2_grab;~_frame_god_dragonthrow_3_swing;~_frame_god_dragonthrow_5_recover;~_frame_god_ff_2_spread;~_frame_god_ff_4_bringin;~_frame_god_ff_6_recovery;~_frame_god_galick_2_turn;~_frame_god_galick_4_thrust;~_frame_god_galick_6_recovery;~_frame_god_hurt_2_impact;~_frame_god_hurt_4_recover;~_frame_god_pb_2_gather;~_frame_god_pb_4_throw;~_frame_god_strike_2_windup;~_frame_god_strike_3_lunge;~_frame_god_strike_5_recovery;~_frame_god_taunt_1_down;~_frame_god_taunt_2_fold;~_frame_god_uppercut_1_crouch;~_frame_god_uppercut_2_coil;~_frame_god_uppercut_4_recover;~_frame_gogeta_blue_block_1_up;~_frame_gogeta_blue_block_2_cross;~_frame_gogeta_blue_block_4_guard;~_frame_gogeta_blue_charge_1_tighten;~_frame_gogeta_blue_charge_3_ease;~_frame_gogeta_blue_hurt_1_impact;~_frame_gogeta_blue_it_focus;~_frame_gogeta_blue_it_raise;~_frame_gogeta_blue_it_salute;~_frame_gogeta_blue_keepup_chamber;~_frame_gogeta_blue_keepup_down;~_frame_gogeta_blue_keepup_fly;~_frame_gogeta_blue_keepup_jump;~_frame_gogeta_blue_keepup_land;~_frame_gogeta_blue_keepup_side;~_frame_gogeta_blue_keepup_taunt;~_frame_gogeta_blue_me_cross;~_frame_gogeta_blue_me_dash;~_frame_gogeta_blue_me_fists;~_frame_gogeta_blue_me_open;~_frame_gogeta_blue_me_reach;~_frame_gogeta_blue_rv_axe;~_frame_gogeta_blue_rv_dodge;~_frame_gogeta_blue_rv_elbow;~_frame_gogeta_blue_rv_flip;~_frame_gogeta_blue_rv_kickup;~_frame_gogeta_blue_rv_land;~_frame_gogeta_blue_rv_launch;~_frame_gogeta_blue_rv_spin1;~_frame_gogeta_blue_rv_spin2;~_frame_gogeta_blue_rv_spin3;~_frame_gogeta_blue_rv_spin4;~_frame_gogeta_blue_rv_upper1;~_frame_gogeta_blue_rv_upper2;~_frame_gogeta_blue_rv_wind;~_frame_gogeta_blue_strike_1_guard;~_frame_gogeta_blue_strike_2_windup;~_frame_gogeta_blue_strike_3_coil;~_frame_gogeta_blue_strike_5_recovery;~_frame_ued_bb_1_push;~_frame_ued_bb_3_recover;~_frame_ued_block_1_guard;~_frame_ued_block_3_recover;~_frame_ued_charge_1_tighten;~_frame_ued_charge_3_ease;~_frame_ued_divekick_1_crouch;~_frame_ued_divekick_2_leap;~_frame_ued_dragonthrow_1_reach;~_frame_ued_dragonthrow_2_grab;~_frame_ued_dragonthrow_3_swing;~_frame_ued_dragonthrow_5_recover;~_frame_ued_ff_2_spread;~_frame_ued_ff_4_bringin;~_frame_ued_ff_6_recovery;~_frame_ued_galick_2_turn;~_frame_ued_galick_4_thrust;~_frame_ued_galick_6_recovery;~_frame_ued_hurt_2_impact;~_frame_ued_hurt_4_recover;~_frame_ued_pb_2_gather;~_frame_ued_pb_4_throw;~_frame_ued_strike_2_windup;~_frame_ued_strike_3_lunge;~_frame_ued_strike_5_recovery;~_frame_ued_taunt_1_down;~_frame_ued_taunt_2_fold;~_frame_ued_uppercut_1_crouch;~_frame_ued_uppercut_2_coil;~_frame_ued_uppercut_4_recover;~_frame_vegito_blue_block_1_guard;~_frame_vegito_blue_block_3_recover;~_frame_vegito_blue_charge_1;~_frame_vegito_blue_charge_2;~_frame_vegito_blue_charge_3;~_frame_vegito_blue_gf_1;~_frame_vegito_blue_gf_2;~_frame_vegito_blue_gf_3;~_frame_vegito_blue_gf_4;~_frame_vegito_blue_gf_5;~_frame_vegito_blue_hurt_1;~_frame_vegito_blue_hurt_2;~_frame_vegito_blue_hurt_3;~_frame_vegito_blue_it_focus;~_frame_vegito_blue_it_raise;~_frame_vegito_blue_it_salute;~_frame_vegito_blue_ps_1;~_frame_vegito_blue_ps_2;~_frame_vegito_blue_ps_3;~_frame_vegito_blue_ps_4;~_frame_vegito_blue_ps_5;~_frame_vegito_blue_punch_1;~_frame_vegito_blue_punch_2;~_frame_vegito_blue_punch_3;~_frame_vegito_blue_punch_4;~_frame_vegito_blue_punch_5;~_frame_vegito_blue_sc_1;~_frame_vegito_blue_sc_2;~_frame_vegito_blue_sc_3;~_frame_vegito_blue_sc_4;~_frame_vegito_blue_sc_5;~_frame_vegito_blue_sc_6;~_frame_vegito_blue_sc_7;~_gogeta_blue;~_gogeta_blue_attack_pose;~_gogeta_blue_block_pose;~_gogeta_blue_charge_pose;~_gogeta_blue_hurt_pose;~_super_saiyan_god;~_super_saiyan_god_attack_pose;~_super_saiyan_god_big_bang_pose;~_super_saiyan_god_block_pose;~_super_saiyan_god_charge_pose;~_super_saiyan_god_divekick_pose;~_super_saiyan_god_dragonthrow_pose;~_super_saiyan_god_galick_gun_charge_pose;~_super_saiyan_god_galick_gun_pose;~_super_saiyan_god_hurt_pose;~_super_saiyan_god_power_ball_pose;~_super_saiyan_god_scouter_tap;~_super_saiyan_god_support_pose;~_super_saiyan_god_support_throw_pose;~_super_saiyan_god_taunt_pose;~_super_saiyan_god_uppercut_pose;~_ultra_ego_destroyer;~_ultra_ego_destroyer_attack_pose;~_ultra_ego_destroyer_big_bang_pose;~_ultra_ego_destroyer_block_pose;~_ultra_ego_destroyer_charge_pose;~_ultra_ego_destroyer_divekick_pose;~_ultra_ego_destroyer_dragonthrow_pose;~_ultra_ego_destroyer_galick_gun_charge_pose;~_ultra_ego_destroyer_galick_gun_pose;~_ultra_ego_destroyer_hurt_pose;~_ultra_ego_destroyer_power_ball_pose;~_ultra_ego_destroyer_scouter_tap;~_ultra_ego_destroyer_support_pose;~_ultra_ego_destroyer_support_throw_pose;~_ultra_ego_destroyer_taunt_pose;~_ultra_ego_destroyer_uppercut_pose;~_vegito_blue;~_vegito_blue_block_pose;~_frame_gogeta_blue_sb_palm";
    }
}
