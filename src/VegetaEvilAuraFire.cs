using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    // The Evil Saiyan's fire (Black Star Dragon Balls), the shader half of VegetaEvilAura.
    internal static partial class VegetaEvilAura
    {
        // evil: 0 none .. 1 all seven balls. c: his own aura at p; s_: how far up the outline; d0: how far outside it; sty 0 regular, 1 as in the show, 3 wisps; mine: his form's own colour.
        // needs t, pt, out_e, pa and body_far from the aura it stands in
        internal const string Code = @"uniform float evil = 0.0;
float ev_h1(float i,float k){return fract(sin(i*127.1+k*311.7)*43758.5453);}
uniform sampler2D ev_nz : filter_linear, repeat_enable;
float ev_noise(vec2 p){vec2 i=floor(p),f=p-i;f=f*f*f*(f*(f*6.-15.)+10.);return texture(ev_nz,(i+f+.5)/256.).r;}
float ev_fbm(vec2 p){float a=.5,s=0.;for(int i=0;i<4;i++){s+=a*ev_noise(p);p=vec2(1.62*p.x+1.18*p.y,-1.18*p.x+1.62*p.y)+17.3;a*=.5;}return s/.9375;}
float ev_fbs(vec2 p){float a=.55,s=0.;for(int i=0;i<3;i++){s+=a*ev_noise(p);p=p*vec2(2.05,1.9)+vec2(7.7,3.1);a*=.45;}return s/.909;}
vec4 ev_over(vec4 c,vec3 x,float a){a=clamp(a,0.,1.);return vec4(x*a,a)+c*(1.-a);}
vec4 ev_glow(vec4 c,vec3 x){x=clamp(x,0.,1.);float k=(x.r+x.g+x.b)/3.;return vec4(x*(1.-c.rgb)+c.rgb,k+c.a*(1.-k));}
float ev_S(float a,float b,float x){return smoothstep(a,b,x);}
const vec3 EV_BLK=vec3(.050,.0,.016);const vec3 EV_RED=vec3(.78,.02,.05);const vec3 EV_HOT=vec3(1.,.26,.13);
vec2 ev_rise(vec2 p,float sp,float w,float s_,float d0){vec2 q=vec2(p.x+(9.*sin(p.y/64.+t*2.3+p.x/85.)+4.*sin(p.y/31.+t*3.7)),p.y+t*sp+max(d0,0.)*.5*(1.-ev_S(.70,.90,s_)));return q+(vec2(ev_noise(q/vec2(58.,90.)),ev_noise(q/vec2(58.,90.)+19.))-.5)*w;}
vec3 ev_fire(vec2 p,vec2 q){
 float n=ev_fbm(q/vec2(33.,94.)+3.),n2=ev_fbs(q/vec2(15.,88.)+61.),v=1.-abs(2.*ev_fbm(q/vec2(29.,112.)+90.)-1.),k=n*.6+n2*.4;
 vec3 x=mix(EV_BLK,EV_RED*.62,ev_S(.40,.60,k));x=mix(x,EV_RED,ev_S(.56,.72,n2)*.80);x=mix(x,EV_HOT,ev_S(.86,.985,v)*ev_S(.38,.56,n)*.90);return x+EV_RED*exp(-max(body_far(p),0.)/15.)*.55;}
vec4 ev_deepen(vec4 c,vec2 p,float ar,float s_,float d0){
 vec3 own=c.rgb/max(c.a,.001),f;float lum=dot(own,vec3(.35,.45,.20));vec2 q=ev_rise(p,175.,46.,s_,d0);f=ev_fire(p,q);float st=ev_fbs(q/vec2(13.,96.)+7.)*.62+ev_fbm(q/vec2(24.,82.)+31.)*.38,th=mix(.660,.335,pow(evil,.75));
 float m=ev_S(th-.045,th+.075,st)*mix(.78,1.,evil),dk=ev_S(th+.13,th+.30,st);vec3 deep=own*mix(vec3(1),own*own*vec3(.80,.62,.72)+.10,.18+.55*evil);
 vec3 bl=mix(vec3(.92,.05,.06)*(.45+.65*lum),f,mix(.25,.75,evil));bl=mix(bl,EV_BLK,dk*.55);bl=mix(bl,EV_HOT,exp(-abs(st-th-.015)/.016)*.55);
 vec3 x=mix(deep,bl,m*(1.-exp(-max(body_far(p),0.)/7.)*.7));float fill=(1.-c.a)*ar*(mix(.10,.35,evil)+mix(.35,.60,evil)*m);return vec4(x*c.a+f*fill,c.a+fill);}
float ev_smax(float a,float b,float k){float h=clamp(.5+.5*(a-b)/k,0.,1.);return mix(b,a,h)+k*h*(1.-h);}
uniform vec3 ev_ta[50]; uniform vec3 ev_tb[50]; uniform vec4 ev_ln;
float ev_tongues(vec2 p,int from,int to,float amp){float g=-90.;for(int i=from;i<to;i++){vec3 a=ev_ta[i],b=ev_tb[i];float up=a.y-p.y,u=min(1.11*b.x+abs(b.y)+amp-abs(p.x-a.x),0.)*.9;u=min(u,up<0.?b.x+up*.8:a.z-up);if(u<g-6.)continue;
  float h=up/a.z,hh=clamp(h,0.,1.),cx=a.x+b.y*hh*hh+sin(hh*3.8+b.z)*amp,w=b.x*(1.-hh)*(1.+1.9*hh);float v=h<0.?w-length(vec2(p.x-cx,up*.8)):(w-abs(p.x-cx))*.90-max(h-1.,0.)*a.z;g=ev_smax(g,v,6.);}
 return g;}
float ev_zig(vec2 a,vec2 b,vec2 p,float k,float th){vec2 d=b-a;float L=length(d);d/=L;vec2 q=vec2(dot(p-a,d),dot(p-a,vec2(-d.y,d.x)));float u=clamp(q.x/L,0.,1.),off=max(-q.x,q.x-L);float x=min(u*7.,6.999),i=floor(x);
 float z0=i<.5?0.:(ev_h1(i,k)-.5)*(mod(i,2.)*2.-1.)*2.,z1=i>5.5?0.:(ev_h1(i+1.,k)-.5)*(mod(i+1.,2.)*2.-1.)*2.,s=(z1-z0)*L*.10/(L/7.);float ac=abs(q.y-mix(z0,z1,x-i)*L*.10)/sqrt(1.+s*s);return length(vec2(ac,max(off,0.)))-th*(1.-u)*ev_S(-.02,.10,u);}
uniform vec4 ev_ba[8]; uniform vec3 ev_bb[8];
float ev_bolts(vec2 p){float d=1e3;for(int i=0;i<8;i++){vec4 a=ev_ba[i];vec3 b=ev_bb[i];if(b.x<=0.)continue;vec2 lo=min(a.xy,a.zw)-52.,hi=max(a.xy,a.zw)+52.;if(p.x<lo.x||p.y<lo.y||p.x>hi.x||p.y>hi.y)continue;d=min(d,ev_zig(a.xy,a.zw,p,b.y,b.x));}return d;}
vec4 ev_blaze(vec4 c,vec2 p,int sty,vec3 mine){
 float k=pow(evil,1.15),H=pt[29].y,bf=max(body_far(p),0.);vec2 f=vec2(p.x,p.y+t*200.),q=p+(vec2(ev_noise(f/vec2(30.,52.)),ev_noise(f/vec2(30.,52.)+31.))-.5)*vec2(26.,26.)+(vec2(ev_noise(f/vec2(11.,19.)+7.),0.)-.5)*vec2(8.,0.);
 float ln=ev_ln.x;
 float sway=(ev_noise(f/vec2(70.,120.)+3.)-.5)*2.,core=-1e3,low=max(p.y-6.,0.)*.55;for(int i=0;i<7;i++){float u=float(i)/6.,hh=u*ln*.62;core=ev_smax(core,-max(body_far(p+vec2(sway*hh*.34,hh)),0.)-hh*(.12+.15*u*u),6.);}float t1=ev_tongues(q,0,20,ev_ln.y);if(t1<-85.&&core<-190.){vec4 z0=c*(1.-.80*ev_S(.35,1.,evil));float b0=ev_bolts(p);if(b0>60.)return z0;z0=ev_glow(z0,vec3(1.,.06,.10)*exp(-max(b0,0.)/6.)*.80);z0=ev_over(z0,vec3(.98,.13,.13),ev_S(1.3,-.2,b0-.8));return ev_over(z0,vec3(1.,.90,.84),ev_S(.7,-.5,b0+.5));}
 float n1=ev_fbm(f/vec2(27.,70.))-.5;core+=(n1*1.6)*mix(16.,40.,k)*(1.+.5*ev_S(-H*.8,-H*1.6,p.y));float cl=-bf+(n1*1.6)*mix(12.,24.,k);
 float g1=ev_smax(t1,core+mix(8.,sty==3?38.:50.,k),12.)-low;
 float g2=ev_smax(ev_tongues(q+vec2(n1*14.,0.),20,37,ev_ln.y*.72),cl+mix(4.,30.,k),10.)-low;
 float g3=ev_smax(ev_tongues(q,37,50,ev_ln.y*.46),cl*.8+mix(2.,8.,k),7.)-low;
 vec4 v=vec4(0);if(g1>-80.){g2=min(g2,g1-5.);g3=min(g3,g2-4.);
 float a1=ev_S(-1.,1.2,g1),a2=ev_S(-1.,1.4,g2),a3=ev_S(-1.,1.6,g3),nb=exp(-bf/11.),st=ev_fbs(vec2(q.x/15.,(q.y+t*220.)/105.)+7.);
 vec3 dk=vec3(.13,.0,.024),mi=vec3(.50,.008,.035),ho=vec3(.95,.11,.055),rim=vec3(1.,.17,.08),wh=vec3(1.,.70,.42);
 vec3 own=c.rgb/max(c.a,.001);float keep=(1.-ev_S(.35,1.,evil))*ev_S(.1,.6,c.a);
 vec3 x1=mix(dk*.55,mix(dk,mi,.75),ev_S(.34,.68,st)),x2=mix(mi*.62,ho*.90,ev_S(.40,.72,st)),x3=mix(ho,wh,ev_S(.50,.76,st)*.45);x3=mix(x3,mine,clamp(exp(-bf/17.)*1.15+ev_S(.56,.66,st)*.35,0.,1.)*.92);
 v=ev_glow(v,rim*exp(-max(-g1,0.)/mix(6.,12.,k))*(1.-a1)*mix(.30,.50,k));v=ev_over(v,x1,a1*mix(.72,.93,k));v=ev_over(v,rim,exp(-abs(g1-1.5)/1.2)*a1*.85);
 v=ev_over(v,x2,a2*.95);v=ev_over(v,mix(rim,wh,.20),exp(-abs(g2-1.3)/1.0)*a2*.55);v=ev_over(v,mine,a1*pow(ev_S(.57,.80,st),1.3)*(1.-a3)*exp(-abs(g2+4.)/16.)*ev_S(-H*1.35,-H*.9,p.y)*.80);v=ev_over(v,x3,a3*(.92));v=ev_over(v,mix(mine,vec3(1),.70),exp(-bf/3.2)*.85);
 v=ev_over(v,own,keep*ev_S(.50,.38,st)*.90*a1);}
 float show_=ev_S(0.,.30,evil);vec4 z=c*(1.-.80*ev_S(.35,1.,evil));z=z*(1.-v.a*show_)+v*show_;float bd=ev_bolts(p);z=ev_glow(z,vec3(1.,.06,.10)*exp(-max(bd,0.)/6.)*.80);z=ev_over(z,vec3(.98,.13,.13),ev_S(1.3,-.2,bd-.8));return ev_over(z,vec3(1.,.90,.84),ev_S(.7,-.5,bd+.5));}
uniform vec4 ev_own;
bool ev_out(vec2 p){return evil>.01&&(p.x<ev_own.x||p.y<ev_own.y||p.x>ev_own.z||p.y>ev_own.w);}
vec4 ev_mixed(vec4 c,vec2 p,float s_,float d0,int sty,vec3 mine){if(evil<.01)return c;
 float ar=ev_S(.0,.45,c.a);if(sty!=3)ar=max(ar,ev_S(5.,-7.,d0-pa.x)*(1.-ev_S(.35,.8,evil)));vec4 a=ar>0.?ev_deepen(c,p,ar,s_,d0):c,b=ev_blaze(a,p,sty,mine);return mix(a,b,ev_S(.10,.62,evil));}
";
    }
}
