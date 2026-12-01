// BigRedNoise: the giant blob that births the swarm. Smug, toothy, glowing eyes.
const vec3 BODY=vec3(.5,.07,.34);const vec3 BODY2=vec3(.95,.25,.3);const vec3 EMIS=vec3(1.,.82,.25);
const vec3 LOOK=normalize(vec3(0.,-.5,1.));
const vec3 EL=vec3(-.37,.24,.76);const vec3 ER=vec3(.37,.24,.76);
vec3 mq(vec3 p){vec3 q=p-vec3(0.,-.2,.84);q.y-=.85*q.x*q.x;q.z+=.55*q.x*q.x;return q;}
float mouthD(vec3 p){vec3 q=mq(p);return sdCap(q,vec3(-.46,0.,0.),vec3(.46,0.,0.),.15);}
float bodyD(vec3 p){
  float d=sdEll(p,vec3(1.,.95,.97));
  d+=.02*sin(7.*p.x)*sin(6.*p.y+1.)*sin(7.*p.z+2.)-.012*smoothstep(.5,.8,noise(p*11.));
  d=smin(d,sdSph(p-vec3(-.8,.52,.3),.21),.12);d=smin(d,sdSph(p-vec3(.84,.44,.25),.18),.12);
  d=smin(d,sdSph(p-vec3(-.48,.84,.28),.17),.12);d=smin(d,sdSph(p-vec3(.36,.92,.2),.23),.12);
  d=smin(d,sdSph(p-vec3(-.05,1.,.25),.14),.1);d=smin(d,sdSph(p-vec3(-1.,-.1,.25),.17),.12);
  d=smin(d,sdSph(p-vec3(.98,-.2,.3),.2),.12);d=smin(d,sdSph(p-vec3(-.74,-.62,.35),.16),.12);
  d=smin(d,sdSph(p-vec3(.68,-.7,.3),.15),.12);d=smin(d,sdSph(p-vec3(.7,.75,-.1),.2),.12);
  d=smin(d,sdSph(p-vec3(-.9,.2,-.3),.22),.12);
  return smax(d,-mouthD(p),.04);}
float teethD(vec3 p){vec3 q=mq(p);
  float xi=clamp(floor(q.x/.13+.5),-3.,3.)*.13;vec3 t=q-vec3(xi,0.,0.);
  float up=sdRC(t,vec3(0.,.16,.03),vec3(0.,-.03,.05),.062,.014);
  float xj=(clamp(floor(q.x/.13),-3.,2.)+.5)*.13;vec3 u=q-vec3(xj,0.,0.);
  float lo=sdRC(u,vec3(0.,-.17,.02),vec3(0.,.0,.04),.058,.014);
  return min(up,lo);}
vec2 mapC(vec3 p){
  vec2 r=vec2(bodyD(p),1.);
  float e=min(sdSph(p-EL,.25),sdSph(p-ER,.25));if(e<r.x)r=vec2(e,6.);
  float l=min(lid(p,EL,.25,vec3(.6,1.,.2),.12),lid(p,ER,.25,vec3(-.6,1.,.2),.12));
  l=min(l,min(lid(p,EL,.25,vec3(-.15,-1.,.3),.8),lid(p,ER,.25,vec3(.15,-1.,.3),.8)));if(l<r.x)r=vec2(l,1.);
  float t=teethD(p);if(t<r.x)r=vec2(t,8.);
  return r;}
void matC(vec3 q,float m,inout Mat M){
  if(m<1.5){
    if(mouthD(q)<.035){M=Mat(vec3(.16,.01,.06),.1,10.,.3,0.,vec3(1.,.25,.1)*.22,.1);return;}
    float s=smoothstep(.66,.74,noise(q*15.));M.alb=mix(M.alb,BODY2,s*.42);
    M.alb*=mix(.75,1.1,smoothstep(-.9,.8,q.y));M.spec=.45;M.gloss=30.;M.sss=.6;
  }else if(m>5.5&&m<6.5){
    vec3 c=q.x<0.?EL:ER;vec3 d=normalize(q-c);
    float sl=1.-smoothstep(.34,.44,length(vec2((d.x-LOOK.x)*2.6,(d.y-LOOK.y)*.85)));float eg=smoothstep(.2,.95,length(d.xy-LOOK.xy));
    vec3 ec=mix(EMIS,vec3(1.,.4,.08),eg);M.alb=mix(ec,vec3(.08,.02,.05),sl);M.emis=mix(ec*1.15,vec3(0.),sl);M.spec=.8;M.gloss=90.;
  }else if(m>7.5&&m<8.5){M.emis=vec3(.12,.1,.06);}
}
