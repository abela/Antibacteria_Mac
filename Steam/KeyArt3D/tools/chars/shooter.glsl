// ShootingCorosia: blue, round, unimpressed. Fires from its mouth.
const vec3 BODY=vec3(.2,.42,.95);const vec3 BODY2=vec3(.98,.5,.66);const vec3 EMIS=vec3(1.,.8,.3);
const vec3 EC=vec3(.3,.3,.66);const vec3 MC=vec3(0.,-.2,.82);
float bodyD(vec3 p){vec3 a=vec3(abs(p.x),p.yz);
  float d=sdEll(p,vec3(.88,.84,.86));
  d=smin(d,sdCap(a,vec3(.74,-.2,.22),vec3(1.02,-.48,.4),.12),.13);d=smin(d,sdSph(a-vec3(1.05,-.54,.44),.165),.07);
  d=smin(d,sdEll(a-vec3(.34,-.9,.18),vec3(.22,.11,.27)),.1);
  d=smin(d,sdSph(p-vec3(0.,.86,0.),.16),.12);d=smin(d,sdSph(a-vec3(.5,.74,-.1),.13),.1);
  return smax(d,-sdSph(p-MC,.19),.03);}
float lipsD(vec3 p){vec3 e=p-(MC+vec3(0.,0.,.06));e.yz*=rot(-.15);return length(vec2(length(e.xy)-.21,e.z))-.085;}
vec2 mapC(vec3 p){vec3 a=vec3(abs(p.x),p.yz);
  vec2 r=vec2(bodyD(p),1.);
  float e=sdSph(a-EC,.235);if(e<r.x)r=vec2(e,2.);
  float l=min(lid(a,EC,.235,vec3(-.12,1.,.2),.0),lid(a,EC,.235,vec3(0.,-1.,.3),.75));if(l<r.x)r=vec2(l,1.);
  float b=sdCap(a,vec3(.1,.52,.78),vec3(.5,.56,.62),.045);if(b<r.x)r=vec2(b,3.);
  float li=lipsD(p);if(li<r.x)r=vec2(li,7.);
  return r;}
void matC(vec3 q,float m,inout Mat M){vec3 a=vec3(abs(q.x),q.yz);
  if(m<1.5){if(length(q-MC)<.22){float g=smoothstep(.2,.0,length(q.xy-MC.xy));M=Mat(vec3(.08,.03,.12),.1,10.,.3,0.,EMIS*g*g*.45,.1);return;}
    M.alb=mix(M.alb,vec3(.45,.68,1.),smoothstep(-.2,-.9,q.y)*.5);M.alb=mix(M.alb,vec3(.1,.25,.7),smoothstep(.6,.75,noise(q*6.))*.4);M.spec=.55;M.gloss=50.;}
  else if(m<2.5){vec3 lk=normalize(vec3(-.3,-.25,1.));M.alb=mix(M.alb,vec3(.03,.04,.1),pup(a,EC,lk,.4));shine(a,EC,lk,M);}
  else if(m>6.5&&m<7.5){M.spec=.8;M.gloss=60.;M.sss=.8;}
}
