// Sunux: a smug little sun that sits at the edge and sprays bullets.
const vec3 BODY=vec3(1.,.55,.1);const vec3 BODY2=vec3(1.,.72,.2);const vec3 EMIS=vec3(1.,.75,.3);
const vec3 EC=vec3(.27,.14,.58);
vec2 rays(vec3 p){float l=length(p.xy);float an=atan(p.y,p.x);float seg=PI/4.;
  float a1=mod(an+seg*.5,seg)-seg*.5;vec3 s=vec3(l*cos(a1),l*sin(a1),p.z);
  float d=sdRC(s,vec3(.92,0.,0.),vec3(1.42,0.,0.),.16,.035);
  float a2=mod(an,seg)-seg*.5;vec3 u=vec3(l*cos(a2),l*sin(a2),p.z);
  float e=sdRC(u,vec3(.88,0.,-.05),vec3(1.14,0.,-.05),.1,.03);
  return vec2(d,e);}
vec2 mapC(vec3 p){vec3 a=vec3(abs(p.x),p.yz);
  vec2 r=vec2(sdSph(p,.72),1.);
  vec2 s=rays(p);if(s.x<r.x)r=vec2(s.x,7.);if(s.y<r.x)r=vec2(s.y,7.);
  float e=sdSph(a-EC,.17);if(e<r.x)r=vec2(e,2.);
  float l=min(lid(a,EC,.17,vec3(.1,1.,.3),.05),lid(a,EC,.17,vec3(0.,-1.,.3),.7));if(l<r.x)r=vec2(l,1.);
  vec3 q=p-vec3(.04,-.2,.69);q.y-=.5*q.x+1.2*q.x*q.x;float mo=sdCap(q,vec3(-.16,0.,-.02),vec3(.2,0.,-.03),.035);if(mo<r.x)r=vec2(mo,3.);
  return r;}
void matC(vec3 q,float m,inout Mat M){vec3 a=vec3(abs(q.x),q.yz);
  if(m<1.5){M.alb=mix(M.alb,vec3(1.,.3,.1),smoothstep(.2,.05,length(a-vec3(.46,-.1,.55)))*.7);
    M.alb=mix(M.alb,vec3(1.,.8,.3),smoothstep(.3,.8,q.z)*.5);
    M.emis=BODY*.42*(.5+.5*q.z);M.spec=.6;M.gloss=50.;M.sss=1.;M.wrap=.7;}
  else if(m<2.5){vec3 lk=normalize(vec3(-.35,-.3,1.));M.alb=mix(vec3(1.,.97,.88),vec3(.2,.07,.02),pup(a,EC,lk,.5));M.emis=vec3(.2,.17,.1)*(1.-pup(a,EC,lk,.5));}
  else if(m>6.5&&m<7.5){float t=smoothstep(.85,1.4,length(q.xy));M.alb=mix(vec3(1.,.5,.1),vec3(1.,.85,.35),t);M.emis=M.alb*.4;M.sss=1.;M.spec=.6;}
  else if(m>2.5&&m<3.5){M.alb=vec3(.3,.1,.03);M.spec=.2;}
}
