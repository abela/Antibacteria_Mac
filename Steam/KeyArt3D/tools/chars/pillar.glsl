// CaterPillar: a long, harmless-looking chain of segments.
const vec3 BODY=vec3(.62,.86,.26);const vec3 BODY2=vec3(.3,.58,.2);const vec3 EMIS=vec3(1.);
const vec3 HD=vec3(1.3,.25,.5);const vec3 EL=HD+vec3(-.2,.14,.44);const vec3 ER=HD+vec3(.2,.14,.44);
vec3 segP(float i){return HD+vec3(-.72*i,.2*sin(i*1.25)-.03*i,-.22*i+.12*sin(i*.9));}
float segR(float i){return .5-.028*i;}
vec2 chainD(vec3 p){float d=sdSph(p-HD,.56);float f=1e5;
  for(int i=1;i<7;i++){float fi=float(i);vec3 c=segP(fi);float r=segR(fi);
    d=smin(d,sdSph(p-c,r),.07);
    f=min(f,min(sdEll(p-(c+vec3(0.,-r-.02,.24)),vec3(.11,.09,.13)),sdEll(p-(c+vec3(0.,-r-.02,-.24)),vec3(.11,.09,.13))));}
  return vec2(d,f);}
vec2 mapC(vec3 p){
  vec2 c=chainD(p);
  vec3 q=p-(HD+vec3(0.,-.16,.5));q.y-=1.4*q.x*q.x;float mo=sdCap(q,vec3(-.16,0.,0.),vec3(.16,0.,0.),.05);
  vec2 r=vec2(smax(c.x,-mo,.03),1.);
  if(c.y<r.x)r=vec2(c.y,7.);
  float e=min(sdSph(p-EL,.19),sdSph(p-ER,.19));if(e<r.x)r=vec2(e,2.);
  float l=min(lid(p,EL,.19,vec3(-.25,1.,.2),.5),lid(p,ER,.19,vec3(.25,1.,.2),.5));if(l<r.x)r=vec2(l,1.);
  vec3 a=vec3(abs(p.x-HD.x),p.y-HD.y,p.z-HD.z);
  float an=sdCap(a,vec3(.2,.45,.1),vec3(.34,.86,.24),.04);if(an<r.x)r=vec2(an,7.);
  float kn=sdSph(a-vec3(.35,.9,.25),.1);if(kn<r.x)r=vec2(kn,5.);
  return r;}
void matC(vec3 q,float m,inout Mat M){
  if(m<1.5){vec3 h=q-(HD+vec3(0.,-.16,.5));if(length(h)<.3&&q.z>HD.z+.3&&abs(h.y-1.4*h.x*h.x)<.07){M=Mat(vec3(.2,.08,.06),.1,10.,.3,0.,vec3(0.),.1);return;}
    float st=smoothstep(.25,.4,abs(fract((HD.x-q.x)/.72+.5)-.5));M.alb=mix(BODY2,M.alb,mix(1.,st,smoothstep(.0,.35,q.y-HD.y+.1)*step(q.x,HD.x-.4)));
    M.alb=mix(M.alb,vec3(.85,.95,.45),smoothstep(-.1,-.5,q.y)*.5);M.spec=.5;M.sss=.8;}
  else if(m<2.5){vec3 la=normalize(vec3(.3,-.15,1.));vec3 lb=normalize(vec3(-.3,-.15,1.));M.alb=mix(M.alb,vec3(.04,.06,.03),max(pup(q,EL,la,.45),pup(q,ER,lb,.45)));if(q.x<HD.x)shine(q,EL,la,M);else shine(q,ER,lb,M);}
}
