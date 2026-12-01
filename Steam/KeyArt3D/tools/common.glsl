#define PI 3.14159265
mat2 rot(float a){float c=cos(a),s=sin(a);return mat2(c,-s,s,c);}
float smin(float a,float b,float k){float h=clamp(.5+.5*(b-a)/k,0.,1.);return mix(b,a,h)-k*h*(1.-h);}
float smax(float a,float b,float k){return -smin(-a,-b,k);}
float sdSph(vec3 p,float r){return length(p)-r;}
float sdEll(vec3 p,vec3 r){float k0=length(p/r),k1=length(p/(r*r));return k0*(k0-1.)/max(k1,1e-4);}
float sdCap(vec3 p,vec3 a,vec3 b,float r){vec3 pa=p-a,ba=b-a;float h=clamp(dot(pa,ba)/dot(ba,ba),0.,1.);return length(pa-ba*h)-r;}
float sdRC(vec3 p,vec3 a,vec3 b,float r1,float r2){
  vec3 ba=b-a;float l2=dot(ba,ba);float rr=r1-r2;float a2=l2-rr*rr;float il2=1./l2;
  vec3 pa=p-a;float y=dot(pa,ba);float z=y-l2;vec3 xv=pa*l2-ba*y;float x2=dot(xv,xv);float y2=y*y*l2;float z2=z*z*l2;
  float k=sign(rr)*rr*rr*x2;
  if(sign(z)*a2*z2>k) return sqrt(x2+z2)*il2-r2;
  if(sign(y)*a2*y2<k) return sqrt(x2+y2)*il2-r1;
  return (sqrt(x2*a2*il2)+y*rr)*il2-r1;
}
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float hash3(vec3 p){return fract(sin(dot(p,vec3(127.1,311.7,74.7)))*43758.5453);}
float noise(vec3 x){vec3 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);
  return mix(mix(mix(hash3(i),hash3(i+vec3(1,0,0)),f.x),mix(hash3(i+vec3(0,1,0)),hash3(i+vec3(1,1,0)),f.x),f.y),
             mix(mix(hash3(i+vec3(0,0,1)),hash3(i+vec3(1,0,1)),f.x),mix(hash3(i+vec3(0,1,1)),hash3(i+vec3(1,1,1)),f.x),f.y),f.z);}
struct Mat{vec3 alb;float spec;float gloss;float wrap;float sss;vec3 emis;float rim;};
// 1 inside a round pupil of angular size s around the look direction
float pup(vec3 q,vec3 c,vec3 look,float s){float a=acos(clamp(dot(normalize(q-c),look),-1.,1.));return 1.-smoothstep(s-.03,s+.03,a);}
// eyelid: a cap of body over an eye; n = which way the lid sits, h = how far it comes down (smaller = more closed)
float lid(vec3 q,vec3 c,float r,vec3 n,float h){return max(sdSph(q-c,r*1.09),h*r-dot(q-c,normalize(n)));}
// painted catchlight on an eye
void shine(vec3 q,vec3 c,vec3 look,inout Mat M){float g=pup(q,c,normalize(look+vec3(-.24,.28,0.)),.15);M.alb=mix(M.alb,vec3(1.),g);M.emis+=vec3(.5)*g;}
vec3 gRdO;
// Baking: SET 0 = whole model, 1 = big parts only, 2 = fine details only (lids, eyes, brows, teeth...)
#ifndef SET
#define SET 0
#endif
#ifndef FINE
#define FINE(m) ((m)>1.1&&((m)<4.5||(m)>5.5))
#endif
bool keepM(float m){
#if SET==1
  return !FINE(m);
#elif SET==2
  return FINE(m);
#else
  return true;
#endif
}
void U(inout vec2 r,float d,float m){if(keepM(m)&&d<r.x)r=vec2(d,m);}
