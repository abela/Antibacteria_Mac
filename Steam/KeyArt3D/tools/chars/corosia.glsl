// BlueCorosia: the common fodder. A green spiky ball with a goofy underbite.
const vec3 BODY=vec3(.4,.72,.2);const vec3 BODY2=vec3(.9,.92,.4);const vec3 EMIS=vec3(1.);
const vec3 EL=vec3(-.22,.16,.56);const vec3 ER=vec3(.24,.22,.56);
vec3 mq(vec3 p){vec3 q=p-vec3(0.,-.2,.66);q.y-=.9*q.x*q.x;return q;}
float mouthD(vec3 p){return sdCap(mq(p),vec3(-.2,0.,0.),vec3(.2,0.,0.),.075);}
vec2 spikes(vec3 p){float d=1e5,k=1e5;
  for(int i=0;i<6;i++){float a=float(i)*PI/3.+PI/6.;vec3 n=vec3(.78*cos(a),.78*sin(a),.62);
    float g=1.+.09*sin(6.2832*PH+float(i)*2.1);d=min(d,sdRC(p,n*.6,n*1.08*g,.13,.055));k=min(k,sdSph(p-n*1.13*g,.1));}
  for(int i=0;i<6;i++){float a=float(i)*PI/3.;vec3 n=vec3(cos(a),sin(a),-.05);
    float g=1.+.09*sin(6.2832*PH+float(i)*1.3+2.);d=min(d,sdRC(p,n*.6,n*1.14*g,.14,.055));k=min(k,sdSph(p-n*1.19*g,.105));}
  for(int i=0;i<3;i++){float a=float(i)*PI*2./3.+.5;vec3 n=vec3(.7*cos(a),.7*sin(a),-.7);
    d=min(d,sdRC(p,n*.6,n*1.1,.13,.055));k=min(k,sdSph(p-n*1.15,.1));}
  return vec2(d,k);}
vec2 mapC(vec3 p){
  float w=sin(6.2832*PH);p.y/=(1.+.07*w);p.xz*=(1.+.035*w);
  vec2 s=spikes(p);
  float d=smin(sdSph(p,.72),s.x,.1);d=smax(d,-mouthD(p),.03);
  vec2 r=vec2(1e5,0.);U(r,d,1.);U(r,s.y,7.);
  float e=min(sdSph(p-EL,.2),sdSph(p-ER,.145));U(r,e,2.);
  float l=min(lid(p,EL,.2,vec3(.2,1.,.3),.55),lid(p,ER,.145,vec3(-.5,1.,.3),.35));U(r,l,1.25);
  vec3 q=mq(p);float t=min(sdEll(q-vec3(-.09,-.05,.03),vec3(.045,.07,.04)),sdEll(q-vec3(.1,-.05,.03),vec3(.045,.07,.04)));U(r,t,8.);
  return r;}
void matC(vec3 q,float m,inout Mat M){
  if(m<1.5){if(mouthD(q)<.025){M=Mat(vec3(.16,.08,.05),.1,10.,.3,0.,vec3(0.),.1);return;}
    M.alb=mix(M.alb,vec3(.22,.5,.16),smoothstep(.55,.75,noise(q*7.))*.6);M.alb=mix(M.alb,BODY2,smoothstep(.75,1.1,length(q))*.5);M.spec=.45;M.sss=.7;}
  else if(m<2.5){vec3 lk=normalize(vec3(.1,-.1,1.));vec3 l2=normalize(vec3(-.25,-.1,1.));M.alb=mix(M.alb,vec3(.05,.06,.04),max(pup(q,EL,lk,.42),pup(q,ER,l2,.5)));if(q.x<0.)shine(q,EL,lk,M);else shine(q,ER,l2,M);}
}
