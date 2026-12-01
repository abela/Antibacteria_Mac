// RedNoise: small angry purple gumdrop with a ring of gold beads.
const vec3 BODY=vec3(.58,.24,.74);const vec3 BODY2=vec3(.8,.3,.6);const vec3 EMIS=vec3(1.,.8,.3);
const vec3 LOOK=normalize(vec3(0.,-.1,1.));
const vec3 EC=vec3(.27,.14,.6);
vec3 mq(vec3 p){vec3 q=p-vec3(0.,-.27,.72);q.y+=1.3*q.x*q.x;return q;}
float mouthD(vec3 p){return sdCap(mq(p),vec3(-.15,0.,0.),vec3(.15,0.,0.),.055);}
float bodyD(vec3 p){float w=sin(6.2832*PH);vec3 f=vec3(abs(p.x),p.yz);p.y-=.1*max(w,0.);p.y/=(1.+.06*w);vec3 a=vec3(abs(p.x),p.yz);
  float d=sdEll(p-vec3(0.,-.06,0.),vec3(.8,.76,.78));
  d=smin(d,sdSph(p-vec3(0.,.5,0.),.42),.3);
  vec3 hd=vec3(.98,.3+.2*w,.34);d=smin(d,sdCap(a,vec3(.66,-.05,.2),hd,.1),.12);d=smin(d,sdSph(a-hd-vec3(.04,.06,.02),.15),.06);
  d=smin(d,sdEll(f-vec3(.3,-.82+.05*max(w,0.),.16),vec3(.2,.1,.25)),.14);
  return smax(d,-mouthD(p),.03);}
float beadsD(vec3 p){vec3 t=p;t.xy*=rot(.3);t.yz*=rot(.45);t.xz*=rot(PH*PI/7.);
  float an=atan(t.z,t.x);float seg=PI/7.;an=mod(an+seg*.5,seg)-seg*.5;float l=length(t.xz);
  return length(vec3(l*cos(an)-1.3,t.y,l*sin(an)))-.09;}
vec2 mapC(vec3 p){vec3 a=vec3(abs(p.x),p.yz);
  vec2 r=vec2(1e5,0.);U(r,bodyD(p),1.);float w=sin(6.2832*PH);vec3 p0=p;p.y-=.1*max(w,0.);p.y/=(1.+.06*w);a=vec3(abs(p.x),p.yz);
  float e=sdSph(a-EC,.22);U(r,e,2.);
  float l=lid(a,EC,.22,vec3(-.7,1.,.25),.02);U(r,l,1.25);
  U(r,sdRC(p,vec3(.08,-.31,.74),vec3(.085,-.2,.77),.04,.012),8.);
  U(r,beadsD(p0),5.);
  return r;}
void matC(vec3 q,float m,inout Mat M){vec3 a=vec3(abs(q.x),q.yz);
  if(m<1.5){if(mouthD(q)<.025){M=Mat(vec3(.2,.03,.1),.1,10.,.3,0.,vec3(0.),.1);return;}
    M.alb=mix(M.alb,BODY2,smoothstep(.1,-.8,q.y)*.5);M.spec=.5;M.gloss=45.;M.sss=.7;}
  else if(m<2.5){vec3 lk=normalize(vec3(-.12,-.05,1.));M.alb=mix(M.alb,vec3(.05,.03,.08),pup(a,EC,lk,.5));shine(a,EC,lk,M);}
}
