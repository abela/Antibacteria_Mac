// Loctopus: a pink jelly chaser. Cute and a bit cross.
const vec3 BODY=vec3(.95,.28,.5);const vec3 BODY2=vec3(1.,.72,.78);const vec3 EMIS=vec3(1.);
const vec3 EC=vec3(.29,.22,.66);
float bodyD(vec3 p){
  float w=sin(6.2832*PH);float d=sdEll(p-vec3(0.,.25+.05*w,0.),vec3(.84+.03*w,.74-.04*w,.8+.03*w));
  d+=.012*sin(6.*p.x)*sin(5.*p.y)*sin(6.*p.z);
  for(int i=0;i<6;i++){float fi=float(i);float a=fi*PI/3.+PI/6.;vec2 c=vec2(cos(a),sin(a));
    vec3 r0=vec3(c.x*.48,-.2,c.y*.48);float k=sin(6.2832*PH+fi*1.05);vec3 r1=vec3(c.x*(.78+.06*k),-.78+.1*sin(fi*2.1)-.05*k,c.y*(.78+.06*k));vec3 r2=vec3(c.x*(1.1+.14*k),-.66+.16*sin(fi*1.7+1.)+.2*k,c.y*(1.1+.14*k));
    float t=smin(sdRC(p,r0,r1,.2,.125),sdRC(p,r1,r2,.125,.06),.08);d=smin(d,t,.14);}
  return d;}
vec2 mapC(vec3 p){vec3 a=vec3(abs(p.x),p.yz);
  vec2 r=vec2(1e5,0.);U(r,bodyD(p),1.);p.y-=.05*sin(6.2832*PH);a=vec3(abs(p.x),p.yz);
  float e=sdSph(a-EC,.15);U(r,e,3.);
  float b=sdCap(a,vec3(.15,.44,.8),vec3(.42,.53,.7),.04);U(r,b,3.);
  vec3 q=p-vec3(0.,.02,.78);q.y-=1.6*q.x*q.x;float mo=sdCap(q,vec3(-.09,0.,0.),vec3(.09,0.,0.),.03);U(r,mo,3.);
  return r;}
void matC(vec3 q,float m,inout Mat M){vec3 a=vec3(abs(q.x),q.yz);
  if(m<1.5){M.sss=.95;M.spec=.6;M.gloss=60.;M.wrap=.6;
    M.alb=mix(M.alb,BODY2,smoothstep(-.1,-.85,q.y)*.7);
    M.alb=mix(M.alb,vec3(1.,.25,.4),smoothstep(.17,.03,length(a-vec3(.5,.05,.62)))*.6);
    M.alb=mix(M.alb,vec3(1.,.6,.72),smoothstep(.6,.8,noise(q*5.+3.))*.35*smoothstep(.3,.8,q.y));}
  else if(m>2.5&&m<3.5){M.spec=1.4;M.gloss=90.;M.alb=vec3(.1,.03,.1);if(length(a-EC)<.16)shine(a,EC,vec3(0.,0.,1.),M);}
}
